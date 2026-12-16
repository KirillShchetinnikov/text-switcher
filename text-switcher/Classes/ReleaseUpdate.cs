using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace Mahou {
	internal static class ReleaseUpdate {
		internal const string Repository = "https://github.com/KirillShchetinnikov/text-switcher";
		const string LatestRelease = "https://api.github.com/repos/KirillShchetinnikov/text-switcher/releases/latest";
		const string PackageName = "TextSwitcher.zip";
		const string ExecutableName = "TextSwitcher.exe";
		const string ExecutableConfigName = ExecutableName + ".config";
		const string StagePrefix = ".text-switcher-update-";
		const string ApplyFlag = "--apply-release-update";
		const string RecoveryFlag = "--rollback-release-update";
		const string PendingSuffix = ".update-pending";
		internal const string StartupFlag = "--release-update-startup";
		const string PlanName = "update.json";
		const string ReadyName = "ready";
		const int MaxPackageSize = 64 * 1024 * 1024;
		const int MaxFileSize = 32 * 1024 * 1024;
		static readonly string[] PackageFiles = {
			ExecutableName, ExecutableConfigName, "jkl.exe", "jkl.dll", "jklx86.exe", "jklx86.dll", "LICENSE.md"
		};

		internal sealed class Release {
			internal Version Version;
			internal string DisplayVersion { get { return Version.ToString(3); } }
			internal string Title, Notes, Url, Digest;
			internal long Size;
		}

		sealed class GitHubRelease {
			public string tag_name { get; set; }
			public string name { get; set; }
			public string body { get; set; }
			public bool draft { get; set; }
			public bool prerelease { get; set; }
			public GitHubAsset[] assets { get; set; }
		}

		sealed class GitHubAsset {
			public string name { get; set; }
			public string state { get; set; }
			public string browser_download_url { get; set; }
			public string digest { get; set; }
			public long size { get; set; }
		}

		sealed class InstallPlan {
			public string ExecutableName { get; set; }
			public string ReleaseVersion { get; set; }
			public string[] Arguments { get; set; }
			public bool Russian { get; set; }
			public string InstanceMutex { get; set; }
		}

		sealed class UpdateJournal {
			public Guid Id { get; set; }
			public string[] Originals { get; set; }
			public string[] Replacements { get; set; }
			public string ProfileId { get; set; }
			public string Settings { get; set; }
		}

		static byte[] Entropy(string path) {
			return Encoding.UTF8.GetBytes("Text Switcher update " + Path.GetFullPath(path).ToUpperInvariant());
		}

		static void WriteProtected<T>(string path, T value) {
			var data = Encoding.UTF8.GetBytes(new JavaScriptSerializer { MaxJsonLength = Int32.MaxValue }.Serialize(value));
			ProfileFiles.WriteAtomic(path, ProtectedData.Protect(data, Entropy(path), DataProtectionScope.CurrentUser));
		}

		static T ReadProtected<T>(string path) {
			var data = ProtectedData.Unprotect(File.ReadAllBytes(path), Entropy(path), DataProtectionScope.CurrentUser);
			return new JavaScriptSerializer { MaxJsonLength = Int32.MaxValue }.Deserialize<T>(Encoding.UTF8.GetString(data));
		}

		static HttpWebRequest Request(string url, IWebProxy proxy) {
			var request = (HttpWebRequest)WebRequest.Create(url);
			request.UserAgent = "TextSwitcher-Updater";
			request.Timeout = 15000;
			request.ReadWriteTimeout = 15000;
			if (proxy != null)
				request.Proxy = proxy;
			return request;
		}

		internal static Release Check(Version installed, IWebProxy proxy) {
			var request = Request(LatestRelease, proxy);
			request.Accept = "application/vnd.github+json";
			request.Headers["X-GitHub-Api-Version"] = "2022-11-28";
			try {
				using (var response = request.GetResponse())
				using (var data = new StreamReader(response.GetResponseStream(), Encoding.UTF8))
					return ParseRelease(data.ReadToEnd(), installed);
			} catch (WebException e) {
				using (var response = e.Response as HttpWebResponse) {
					if (response != null && response.StatusCode == HttpStatusCode.NotFound)
						return null;
				}
				throw;
			}
		}

		// CLR assembly metadata always includes a revision, even for X.Y.Z tags.
		static Version AssemblyVersion(Version version) {
			return version.Revision < 0 ? new Version(version.Major, version.Minor, version.Build, 0) : version;
		}

		internal static Release ParseRelease(string json, Version installed) {
			var release = new JavaScriptSerializer().Deserialize<GitHubRelease>(json);
			if (release == null || release.draft || release.prerelease)
				return null;
			Version version;
			if (String.IsNullOrEmpty(release.tag_name) || !release.tag_name.StartsWith("v", StringComparison.Ordinal) ||
			    !Version.TryParse(release.tag_name.Substring(1), out version) || version.Build < 0 ||
			    release.tag_name != "v" + version)
				throw new InvalidDataException("Invalid release tag.");
			if (AssemblyVersion(version) <= AssemblyVersion(installed))
				return null;

			var asset = (release.assets ?? new GitHubAsset[0]).SingleOrDefault(item =>
				item != null && item.name == PackageName && item.state == "uploaded");
			var expectedUrl = Repository + "/releases/download/" + release.tag_name + "/" + PackageName;
			if (asset == null || asset.browser_download_url != expectedUrl || asset.size <= 0 ||
			    asset.size > MaxPackageSize || String.IsNullOrEmpty(asset.digest) ||
			    !asset.digest.StartsWith("sha256:", StringComparison.Ordinal) || asset.digest.Length != 71 ||
			    !asset.digest.Substring(7).All(Uri.IsHexDigit))
				throw new InvalidDataException("The release does not provide a valid " + PackageName + " asset.");
			return new Release {
				Version = version, Title = release.name ?? release.tag_name, Notes = release.body ?? "",
				Url = expectedUrl, Size = asset.size, Digest = asset.digest.Substring(7)
			};
		}

		internal static string Prepare(Release release, IWebProxy proxy, string executable, string[] arguments,
		                               bool russian, IProgress<UpdateProgress> progress) {
			var path = Path.Combine(Path.GetDirectoryName(executable), StagePrefix + Guid.NewGuid().ToString("N"));
			Directory.CreateDirectory(path);
			try {
				var package = Path.Combine(path, PackageName);
				using (var response = Request(release.Url, proxy).GetResponse())
				using (var source = response.GetResponseStream())
				using (var destination = File.Create(package))
					UpdateProgress.CopyDownload(source, destination, release.Size, MaxPackageSize, progress);
				progress.Report(new UpdateProgress(UpdateStep.Checksum));
				using (var input = File.OpenRead(package))
				using (var sha256 = SHA256.Create()) {
					var hash = BitConverter.ToString(sha256.ComputeHash(input)).Replace("-", "");
					if (!String.Equals(hash, release.Digest, StringComparison.OrdinalIgnoreCase))
						throw new InvalidDataException("The update checksum did not match.");
				}
				progress.Report(new UpdateProgress(UpdateStep.Extract));
				ExtractPackage(package, path, release.Version);
				progress.Report(new UpdateProgress(UpdateStep.Prepare));
				File.Delete(package);

				File.Copy(executable, Path.Combine(path, "Updater.exe"));
				if (File.Exists(executable + ".config"))
					File.Copy(executable + ".config", Path.Combine(path, "Updater.exe.config"));
				var plan = new InstallPlan {
					ExecutableName = Path.GetFileName(executable), ReleaseVersion = release.Version.ToString(),
					Arguments = arguments, Russian = russian
				};
				WriteProtected(Path.Combine(path, PlanName), plan);
				return path;
			} catch {
				Cleanup(path);
				throw;
			}
		}

		internal static void ExtractPackage(string package, string stage, Version version) {
			using (var zip = ZipFile.OpenRead(package)) {
				if (zip.Entries.Count != PackageFiles.Length ||
				    PackageFiles.Any(name => !zip.Entries.Any(entry => entry.FullName == name)))
					throw new InvalidDataException("Unexpected files in the release package.");
				foreach (var entry in zip.Entries) {
					if (entry.Length <= 0 || entry.Length > MaxFileSize)
						throw new InvalidDataException("Invalid update entry size: " + entry.Name);
					entry.ExtractToFile(Path.Combine(stage, entry.FullName));
				}
			}
			var versionInPackage = System.Reflection.AssemblyName.GetAssemblyName(Path.Combine(stage, ExecutableName)).Version;
			if (AssemblyVersion(version) != versionInPackage)
				throw new InvalidDataException("The release tag does not match the executable.");
		}

		internal static void StartInstaller(string stage, string profile, string executable) {
			// Snapshot only after the last settings save, including a possible switch to AppData.
			var plan = ReadProtected<InstallPlan>(Path.Combine(stage, PlanName));
			plan.InstanceMutex = MMain.GGPU_Mutex;
			NormalizeProfileArgument(plan.Arguments);
			WriteProtected(Path.Combine(stage, PlanName), plan);
			profile = Path.GetFullPath(profile);
			var journal = new UpdateJournal {
				Id = Guid.ParseExact(Path.GetFileName(stage).Substring(StagePrefix.Length), "N"),
				ProfileId = ProfileFiles.Hash(profile.ToUpperInvariant()),
				Settings = Convert.ToBase64String(File.ReadAllBytes(profile))
			};
			ResolveProfile(journal, Path.GetDirectoryName(executable), plan.Arguments);
			WriteProtected(Path.Combine(stage, "profile"), journal);
			using (var current = Process.GetCurrentProcess())
			using (var installer = Start(Path.Combine(stage, "Updater.exe"), new[] { ApplyFlag, current.Id.ToString() })) {
			}
		}

		internal static bool RunInstaller(string[] args) {
			if (args.Length != 0 && args[0] == RecoveryFlag) {
				RunRecovery(args);
				return true;
			}
			if (args.Length == 0 || args[0] != ApplyFlag)
				return false;
			var stage = Path.GetFullPath(AppDomain.CurrentDomain.BaseDirectory).TrimEnd(Path.DirectorySeparatorChar);
			int parentId;
			if (args.Length != 2 || !Int32.TryParse(args[1], out parentId) || !IsStageDirectory(stage))
				return true;

			InstallPlan plan = null;
			string executable = null;
			var quiet = false;
			Mutex gate = null;
			try {
				plan = ReadProtected<InstallPlan>(Path.Combine(stage, PlanName));
				if (String.IsNullOrEmpty(plan.ExecutableName) || plan.ExecutableName != Path.GetFileName(plan.ExecutableName) ||
				    !String.Equals(Path.GetExtension(plan.ExecutableName), ".exe", StringComparison.OrdinalIgnoreCase) ||
				    PackageFiles.Skip(2).Contains(plan.ExecutableName, StringComparer.OrdinalIgnoreCase))
					throw new InvalidDataException("Invalid application path.");
				executable = Path.Combine(Path.GetDirectoryName(stage), plan.ExecutableName);
				if (!EnterUpdate(executable, out gate)) return true;
				ShowInstallProgress(plan, progress => {
					WaitForExit(parentId);
					using (var instance = new Mutex(false, plan.InstanceMutex)) {
						try {
							if (!instance.WaitOne(0))
								throw new IOException(plan.Russian ? "Закройте другой экземпляр Text Switcher." :
									"Close the other instance of Text Switcher.");
						}
						catch (AbandonedMutexException) { }
						instance.ReleaseMutex();
					}
					quiet = true;
					var expectedVersion = AssemblyVersion(Version.Parse(plan.ReleaseVersion));
					if (System.Reflection.AssemblyName.GetAssemblyName(Path.Combine(stage, ExecutableName)).Version != expectedVersion)
						throw new InvalidDataException("The staged executable version changed.");
					Install(stage, executable, plan.Arguments ?? new string[0], progress);
					quiet = false;
				});
			} catch (Exception e) {
				bool canRestart = quiet && !(e is RollbackException) && File.Exists(executable);
				if (canRestart) {
					try {
						using (var restored = Restart(executable, stage, plan.Arguments ?? new string[0], false)) {
						}
					} catch { canRestart = false; }
				}
				bool russian = plan != null && plan.Russian;
				var message = russian ? "Не удалось установить обновление." : "The update could not be installed.";
				if (canRestart)
					message += russian ? " Предыдущая версия запущена." : " The previous version has been restarted.";
				MessageBox.Show(message + "\r\n\r\n" + e.Message, "Text Switcher",
				                MessageBoxButtons.OK, MessageBoxIcon.Error);
			} finally {
				if (gate != null) gate.Dispose();
			}
			return true;
		}

		enum InstallStep { Backup, Replace, Restart, Restore }

		// The helper has its own UI thread and never loads the main settings or keyboard hooks.
		static void ShowInstallProgress(InstallPlan plan, Action<IProgress<InstallStep>> install) {
			Application.EnableVisualStyles();
			bool ru = plan.Russian;
			using (var window = new Form {
				Text = "Text Switcher " + Version.Parse(plan.ReleaseVersion).ToString(3),
				StartPosition = FormStartPosition.CenterScreen, FormBorderStyle = FormBorderStyle.FixedDialog,
				ControlBox = false, AutoScaleMode = AutoScaleMode.Font, Font = System.Drawing.SystemFonts.MessageBoxFont,
				ClientSize = new System.Drawing.Size(390, 96), Padding = new Padding(18)
			}) {
				var status = new Label { Dock = DockStyle.Fill,
					Text = ru ? "Ждём завершения Text Switcher…" : "Waiting for Text Switcher to close…" };
				var bar = new ProgressBar { Dock = DockStyle.Bottom, Height = 12, Style = ProgressBarStyle.Marquee };
				window.Controls.Add(status);
				window.Controls.Add(bar);
				Exception failure = null;
				bool finished = false;
				window.FormClosing += (_, e) => {
					if (!finished && e.CloseReason == CloseReason.UserClosing) e.Cancel = true;
				};
				window.Shown += async (_, __) => {
					var progress = new Progress<InstallStep>(step => {
						switch (step) {
							case InstallStep.Backup: status.Text = ru ? "Сохраняем предыдущую версию…" : "Backing up the previous version…"; break;
							case InstallStep.Replace: status.Text = ru ? "Устанавливаем обновление…" : "Installing the update…"; break;
							case InstallStep.Restart: status.Text = ru ? "Проверяем запуск новой версии…" : "Checking that the new version starts…"; break;
							case InstallStep.Restore: status.Text = ru ? "Восстанавливаем предыдущую версию…" : "Restoring the previous version…"; break;
						}
					});
					try {
						await Task.Run(() => install(progress));
						bar.Style = ProgressBarStyle.Continuous;
						bar.Value = bar.Maximum;
						status.Text = ru ? "Обновление установлено." : "Update installed.";
						await Task.Delay(1200);
					} catch (Exception error) { failure = error; }
					finally {
						finished = true;
						window.Close();
					}
				};
				window.ShowDialog();
				if (failure != null) System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
			}
		}

		// Presence of the handle, including while waiting for the old process, serializes helpers.
		static string GateName(string executable) {
			return "Global\\TextSwitcher.Update." + ProfileFiles.Hash(executable.ToUpperInvariant());
		}

		static bool EnterUpdate(string executable, out Mutex gate) {
			bool created;
			gate = new Mutex(false, GateName(executable), out created);
			return created;
		}

		static string NormalizeProfileArgument(string[] args) {
			if (args != null && args.Length > 1) {
				var option = args[0].ToUpperInvariant();
				if (option.StartsWith("/C") || option.StartsWith("-C") || option.StartsWith("C")) {
					args[1] = Path.GetFullPath(args[1]);
					return ProfileFiles.SettingsPath(args[1]);
				}
			}
			return null;
		}

		// Never take a path from the journal. A custom /C profile must match the user's launch.
		static string ResolveProfile(UpdateJournal journal, string directory, string[] args) {
			var profiles = new[] { ProfileFiles.SettingsPath(directory), ProfileFiles.SettingsPath(ProfileFiles.AppDataDirectory),
				NormalizeProfileArgument(args) };
			foreach (var profile in profiles)
				if (profile != null && ProfileFiles.Hash(profile.ToUpperInvariant()) == journal.ProfileId)
					return profile;
			throw new IOException(System.Globalization.CultureInfo.InstalledUICulture.TwoLetterISOLanguageName == "ru"
				? "Запустите Text Switcher с исходным путём к профилю в параметре /C."
				: "Restart Text Switcher with the original /C profile to recover the update.");
		}

		static string[] PackageTargets(string executable) {
			var directory = Path.GetDirectoryName(executable);
			return PackageFiles.Select(name => name == ExecutableName ? executable :
				name == ExecutableConfigName ? executable + ".config" : Path.Combine(directory, name)).ToArray();
		}

		static string HashFile(string path) {
			if (!File.Exists(path)) return null;
			if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
				throw new IOException("Cannot update a redirected file: " + path);
			using (var sha = SHA256.Create())
			using (var file = File.OpenRead(path))
				return BitConverter.ToString(sha.ComputeHash(file));
		}

		static void Install(string stage, string executable, string[] arguments, IProgress<InstallStep> progress) {
			progress.Report(InstallStep.Backup);
			var targets = PackageTargets(executable);
			var backup = Directory.CreateDirectory(Path.Combine(stage, "backup"));
			if ((backup.Attributes & FileAttributes.ReparsePoint) != 0)
				throw new IOException("Invalid recovery directory.");
			var journal = ReadProtected<UpdateJournal>(Path.Combine(stage, "profile"));
			journal.Originals = targets.Select(HashFile).ToArray();
			journal.Replacements = PackageFiles.Select(name => HashFile(Path.Combine(stage, name))).ToArray();
			for (int i = 0; i < targets.Length; i++) {
				if (journal.Originals[i] == null) continue;
				var previous = Path.Combine(backup.FullName, PackageFiles[i]);
				ProfileFiles.WriteAtomic(previous, stream => {
					using (var input = File.OpenRead(targets[i])) input.CopyTo(stream);
				});
				if (HashFile(previous) != journal.Originals[i]) throw new IOException("Backup verification failed.");
			}
			// Publish only after all backups are durable. Keep them intact until startup or rollback completes.
			WriteProtected(executable + PendingSuffix, journal);
			bool childRunning = false;
			try {
				progress.Report(InstallStep.Replace);
				for (int i = 0; i < targets.Length; i++) {
					var staged = Path.Combine(stage, PackageFiles[i]);
					if (File.Exists(targets[i]))
						File.Replace(staged, targets[i], null);
					else
						File.Move(staged, targets[i]);
				}
				progress.Report(InstallStep.Restart);
				using (var app = Restart(executable, stage, arguments, true)) {
					childRunning = true;
					var timeout = Stopwatch.StartNew();
					while (timeout.ElapsedMilliseconds < 30000 && !app.WaitForExit(100))
						if (File.Exists(Path.Combine(stage, ReadyName))) break;
					if (File.Exists(Path.Combine(stage, ReadyName))) {
						ClearPending(executable);
						return;
					}
					if (!app.HasExited) {
						app.Kill();
						if (!app.WaitForExit(5000))
							throw new IOException("The new version could not be stopped.");
					}
					childRunning = false;
					throw new IOException("The new version did not finish starting.");
				}
			} catch (Exception e) {
				// Never replace live files. The next normal launch can retry after the child exits.
				if (childRunning) throw new RollbackException("Update recovery files: " + backup.FullName, new[] { e });
				progress.Report(InstallStep.Restore);
				try { Restore(stage, executable, arguments, journal); }
				catch (Exception restoreError) {
					throw new RollbackException("Update recovery files: " + backup.FullName, new[] { e, restoreError });
				}
				throw;
			}
		}

		static void Restore(string stage, string executable, string[] arguments, UpdateJournal journal) {
			var profile = ResolveProfile(journal, Path.GetDirectoryName(executable), arguments);
			var settings = Convert.FromBase64String(journal.Settings);
			var backup = Path.Combine(stage, "backup");
			if ((File.GetAttributes(backup) & FileAttributes.ReparsePoint) != 0)
				throw new IOException("Invalid recovery directory.");
			var targets = PackageTargets(executable);
			var current = targets.Select(HashFile).ToArray();
			// Preflight every changed file before making any changes. Repeated recovery is idempotent.
			for (int i = 0; i < targets.Length; i++) {
				if (current[i] == journal.Originals[i]) continue;
				if (current[i] != null && current[i] != journal.Replacements[i])
					throw new IOException("Unexpected file version: " + targets[i]);
				if (journal.Originals[i] != null && HashFile(Path.Combine(backup, PackageFiles[i])) != journal.Originals[i])
					throw new IOException("Backup verification failed: " + PackageFiles[i]);
			}
			for (int i = targets.Length - 1; i >= 0; i--) {
				if (current[i] == journal.Originals[i]) continue;
				if (journal.Originals[i] == null) File.Delete(targets[i]);
				else ProfileFiles.WriteAtomic(targets[i], stream => {
					using (var input = File.OpenRead(Path.Combine(backup, PackageFiles[i]))) input.CopyTo(stream);
				});
			}
			RestoreProfile(profile, settings, journal.Id);
			File.Delete(executable + PendingSuffix);
		}

		static void RestoreProfile(string profile, byte[] settings, Guid updateId) {
			byte[] current;
			try { current = File.ReadAllBytes(profile); }
			catch (FileNotFoundException) {
				ProfileFiles.WriteAtomic(profile, settings);
				return;
			}
			if (current.SequenceEqual(settings)) return;

			// A user may have edited the INI since the interruption. Keep their version outside the stage.
			var prefix = profile + ".recovery-" + updateId.ToString("N");
			for (int index = 0; ; index++) {
				var copy = prefix + (index == 0 ? "" : "-" + index) + ".bak";
				if (File.Exists(copy)) {
					if ((File.GetAttributes(copy) & FileAttributes.ReparsePoint) == 0 &&
					    File.ReadAllBytes(copy).SequenceEqual(current)) break;
					continue;
				}
				using (var output = new FileStream(copy, FileMode.CreateNew, FileAccess.Write, FileShare.None)) {
					output.Write(current, 0, current.Length);
					output.Flush(true);
				}
				break;
			}
			if (!File.ReadAllBytes(profile).SequenceEqual(current))
				throw new IOException("The settings changed during recovery.");
			ProfileFiles.WriteAtomic(profile, settings);
		}

		static void ClearPending(string executable) {
			try { File.Delete(executable + PendingSuffix); }
			catch (IOException) { }
			catch (UnauthorizedAccessException) { }
		}

		static string PendingStage(string executable, out UpdateJournal journal) {
			journal = null;
			var path = executable + PendingSuffix;
			if (!File.Exists(path)) return null;
			try {
				if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0) return null;
				journal = ReadProtected<UpdateJournal>(path);
				if (journal == null || journal.Id == Guid.Empty || journal.Settings == null ||
				    journal.Originals == null || journal.Originals.Length != PackageFiles.Length ||
				    journal.Replacements == null || journal.Replacements.Length != PackageFiles.Length)
					return null;
				var stage = Path.Combine(Path.GetDirectoryName(executable), StagePrefix + journal.Id.ToString("N"));
				if (!IsStageDirectory(stage)) return null;
				if (!File.Exists(Path.Combine(stage, ReadyName))) return stage;
				ClearPending(executable);
			} catch (Exception) {
				// An unrelated or invalid marker is not an instruction to touch the installation.
			}
			return null;
		}

		// Called with the main application mutex held, before loading or writing any profile.
		internal static bool RecoverOnStartup(string[] args) {
			var executable = Application.ExecutablePath;
			Mutex gate;
			if (Mutex.TryOpenExisting(GateName(executable), out gate)) {
				gate.Dispose();
				return true;
			}
			UpdateJournal journal;
			var stage = PendingStage(executable, out journal);
			if (stage == null) return false;
			try {
				ResolveProfile(journal, Path.GetDirectoryName(executable), args);
				// Never run a file found in the recovery directory. Make our own fresh copy.
				var helper = Path.Combine(stage, "Recovery-" + Guid.NewGuid().ToString("N") + ".exe");
				File.Copy(executable, helper);
				using (var current = Process.GetCurrentProcess())
				using (var process = Start(helper, new[] { RecoveryFlag, current.Id.ToString(),
					Path.GetFileName(executable) }.Concat(args))) { }
			} catch (Exception error) { ShowRecoveryError(stage, error); }
			return true;
		}

		static void RunRecovery(string[] args) {
			var stage = Path.GetFullPath(AppDomain.CurrentDomain.BaseDirectory).TrimEnd(Path.DirectorySeparatorChar);
			int parentId;
			if (args.Length < 3 || !Int32.TryParse(args[1], out parentId) || !IsStageDirectory(stage) ||
			    args[2] != Path.GetFileName(args[2]) || !args[2].EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) return;
			var executable = Path.Combine(Path.GetDirectoryName(stage), args[2]);
			Mutex gate = null;
			try {
				if (!EnterUpdate(executable, out gate)) return;
				WaitForExit(parentId);
				UpdateJournal journal;
				if (!String.Equals(PendingStage(executable, out journal), stage, StringComparison.OrdinalIgnoreCase)) return;
				var arguments = args.Skip(3).ToArray();
				Restore(stage, executable, arguments, journal);
				using (var restored = Restart(executable, stage, arguments, false)) { }
			} catch (Exception error) { ShowRecoveryError(stage, error); }
			finally { if (gate != null) gate.Dispose(); }
		}

		static void ShowRecoveryError(string stage, Exception error) {
			string message = System.Globalization.CultureInfo.InstalledUICulture.TwoLetterISOLanguageName == "ru"
				? "Не удалось восстановить предыдущую версию. Файлы восстановления сохранены."
				: "Could not restore the previous version. Recovery files have been kept.";
			MessageBox.Show(message + "\r\n" + stage + "\r\n" + error.Message, Program.DisplayName,
				MessageBoxButtons.OK, MessageBoxIcon.Error);
		}

		sealed class RollbackException : AggregateException {
			internal RollbackException(string message, IEnumerable<Exception> errors) : base(message, errors) {}
		}

		static Process Restart(string executable, string stage, string[] arguments, bool ready) {
			using (var current = Process.GetCurrentProcess())
				return Start(executable, new[] { StartupFlag, stage, current.Id.ToString(), ready ? "ready" : "cleanup" }
					.Concat(arguments));
		}

		static Process Start(string executable, IEnumerable<string> arguments) {
			return Process.Start(new ProcessStartInfo {
				FileName = executable, Arguments = String.Join(" ", arguments.Select(QuoteArgument)),
				WorkingDirectory = Path.GetDirectoryName(executable), UseShellExecute = false
			});
		}

		static string QuoteArgument(string value) {
			var quoted = new StringBuilder("\"");
			int slashes = 0;
			foreach (char c in value) {
				if (c == '\\') {
					slashes++;
					continue;
				}
				quoted.Append('\\', c == '"' ? slashes * 2 + 1 : slashes).Append(c);
				slashes = 0;
			}
			return quoted.Append('\\', slashes * 2).Append('"').ToString();
		}

		static void WaitForExit(int pid) {
			try {
				using (var process = Process.GetProcessById(pid))
					if (!process.WaitForExit(30000))
						throw new IOException("The application did not close in time.");
			} catch (ArgumentException) {
				// The process has already exited.
			}
		}

		internal static void FinishStartup(string stage, int installerId, bool signalReady) {
			stage = Path.GetFullPath(stage);
			if (!IsStageDirectory(stage) || !String.Equals(Path.GetDirectoryName(stage),
			    Path.GetDirectoryName(Application.ExecutablePath), StringComparison.OrdinalIgnoreCase))
				return;
			if (signalReady)
				File.WriteAllText(Path.Combine(stage, ReadyName), "");
			System.Threading.Tasks.Task.Run(() => {
				try {
					WaitForExit(installerId);
					Cleanup(stage);
				} catch { }
			});
		}

		static bool IsStageDirectory(string directory) {
			var name = Path.GetFileName(directory);
			Guid id;
			return name.StartsWith(StagePrefix, StringComparison.Ordinal) &&
				Guid.TryParseExact(name.Substring(StagePrefix.Length), "N", out id) &&
				Directory.Exists(directory) && (File.GetAttributes(directory) & FileAttributes.ReparsePoint) == 0;
		}

		internal static void Cleanup(string stage) {
			try {
				if (IsStageDirectory(stage))
					Directory.Delete(stage, true);
			} catch (IOException) {
				// A running installer may still hold its executable open.
			} catch (UnauthorizedAccessException) { }
		}
	}
}
