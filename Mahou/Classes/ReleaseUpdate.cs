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

		internal static Release ParseRelease(string json, Version installed) {
			var release = new JavaScriptSerializer().Deserialize<GitHubRelease>(json);
			if (release == null || release.draft || release.prerelease)
				return null;
			Version version;
			if (String.IsNullOrEmpty(release.tag_name) || !release.tag_name.StartsWith("v", StringComparison.Ordinal) ||
			    !Version.TryParse(release.tag_name.Substring(1), out version) || version.Revision < 0 ||
			    release.tag_name != "v" + version)
				throw new InvalidDataException("Invalid release tag.");
			if (version <= installed)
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
		                               bool russian, IProgress<int> progress) {
			var path = Path.Combine(Path.GetDirectoryName(executable), StagePrefix + Guid.NewGuid().ToString("N"));
			Directory.CreateDirectory(path);
			try {
				var package = Path.Combine(path, PackageName);
				using (var response = Request(release.Url, proxy).GetResponse())
				using (var source = response.GetResponseStream())
				using (var destination = File.Create(package)) {
					var buffer = new byte[65536];
					long total = 0;
					int percent = 0;
					int read;
					while ((read = source.Read(buffer, 0, buffer.Length)) != 0) {
						total += read;
						if (total > release.Size)
							throw new InvalidDataException("The downloaded file exceeds its expected size.");
						destination.Write(buffer, 0, read);
						var nextPercent = (int)(95 * total / release.Size);
						if (progress != null && nextPercent != percent)
							progress.Report(nextPercent);
						percent = nextPercent;
					}
					if (total != release.Size)
						throw new InvalidDataException("Incomplete download.");
				}
				using (var input = File.OpenRead(package))
				using (var sha256 = SHA256.Create()) {
					var hash = BitConverter.ToString(sha256.ComputeHash(input)).Replace("-", "");
					if (!String.Equals(hash, release.Digest, StringComparison.OrdinalIgnoreCase))
						throw new InvalidDataException("The update checksum did not match.");
				}
				ExtractPackage(package, path, release.Version);
				File.Delete(package);

				File.Copy(executable, Path.Combine(path, "Updater.exe"));
				if (File.Exists(executable + ".config"))
					File.Copy(executable + ".config", Path.Combine(path, "Updater.exe.config"));
				var plan = new InstallPlan {
					ExecutableName = Path.GetFileName(executable), ReleaseVersion = release.Version.ToString(),
					Arguments = arguments, Russian = russian
				};
				File.WriteAllText(Path.Combine(path, PlanName), new JavaScriptSerializer().Serialize(plan));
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
			if (!version.Equals(versionInPackage))
				throw new InvalidDataException("The release tag does not match the executable.");
		}

		internal static void StartInstaller(string stage) {
			using (var current = Process.GetCurrentProcess())
			using (var installer = Start(Path.Combine(stage, "Updater.exe"), new[] { ApplyFlag, current.Id.ToString() })) {
			}
		}

		internal static bool RunInstaller(string[] args) {
			if (args.Length == 0 || args[0] != ApplyFlag)
				return false;
			var stage = Path.GetFullPath(AppDomain.CurrentDomain.BaseDirectory).TrimEnd(Path.DirectorySeparatorChar);
			int parentId;
			if (args.Length != 2 || !Int32.TryParse(args[1], out parentId) || !IsStageDirectory(stage))
				return true;

			InstallPlan plan = null;
			string executable = null;
			var quiet = false;
			try {
				plan = new JavaScriptSerializer().Deserialize<InstallPlan>(File.ReadAllText(Path.Combine(stage, PlanName)));
				if (String.IsNullOrEmpty(plan.ExecutableName) || plan.ExecutableName != Path.GetFileName(plan.ExecutableName) ||
				    !String.Equals(Path.GetExtension(plan.ExecutableName), ".exe", StringComparison.OrdinalIgnoreCase) ||
				    PackageFiles.Skip(2).Contains(plan.ExecutableName, StringComparer.OrdinalIgnoreCase))
					throw new InvalidDataException("Invalid application path.");
				executable = Path.Combine(Path.GetDirectoryName(stage), plan.ExecutableName);
				WaitForExit(parentId);
				quiet = true;
				var expectedVersion = Version.Parse(plan.ReleaseVersion);
				if (System.Reflection.AssemblyName.GetAssemblyName(Path.Combine(stage, ExecutableName)).Version != expectedVersion)
					throw new InvalidDataException("The staged executable version changed.");
				Install(stage, executable, plan.Arguments ?? new string[0]);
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
			}
			return true;
		}

		internal static void Install(string stage, string executable, string[] arguments) {
			var backup = Directory.CreateDirectory(Path.Combine(stage, "backup")).FullName;
			var applied = new List<string>();
			var directory = Path.GetDirectoryName(executable);
			var targets = PackageFiles.Select(name => name == ExecutableName ? executable :
				name == ExecutableConfigName ? executable + ".config" : Path.Combine(directory, name)).ToArray();
			try {
				for (int i = 0; i < targets.Length; i++) {
					var staged = Path.Combine(stage, PackageFiles[i]);
					if (File.Exists(targets[i]))
						File.Replace(staged, targets[i], Path.Combine(backup, PackageFiles[i]));
					else
						File.Move(staged, targets[i]);
					applied.Add(targets[i]);
				}
				using (var app = Restart(executable, stage, arguments, true)) {
					var timeout = Stopwatch.StartNew();
					while (timeout.ElapsedMilliseconds < 30000 && !app.WaitForExit(100))
						if (File.Exists(Path.Combine(stage, ReadyName)))
							return;
					if (!app.HasExited) {
						app.Kill();
						if (!app.WaitForExit(5000))
							throw new IOException("The new version could not be stopped.");
					}
					throw new IOException("The new version did not finish starting.");
				}
			} catch (Exception e) {
				var failures = new List<Exception> { e };
				for (int i = applied.Count - 1; i >= 0; i--) {
					try {
						var previous = Path.Combine(backup, PackageFiles[i]);
						if (File.Exists(previous))
							File.Replace(previous, applied[i], null);
						else
							File.Delete(applied[i]);
					} catch (Exception restoreError) { failures.Add(restoreError); }
				}
				if (failures.Count > 1)
					throw new RollbackException("Update recovery files: " + backup, failures);
				throw;
			}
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
