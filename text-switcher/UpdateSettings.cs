using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Mahou {
	public partial class MahouUI {
		ReleaseUpdate.Release availableRelease;
		readonly System.Windows.Controls.TextBlock releaseSummary = SecondaryText();
		bool releaseChecked;
		readonly UpdateStatus releaseDownloadStatus = new UpdateStatus();
		bool updateBusy;
		bool installingRelease;

		const string AutoSwitchDictionaryUrl = "https://raw.githubusercontent.com/KirillShchetinnikov/text-switcher/main/AS_dict.txt";
		const int MaxDictionaryBytes = 32 * 1024 * 1024;
		readonly UpdateStatus dictionaryStatus = new UpdateStatus();
		bool dictionaryBusy;
		long? dictionarySize;

		bool DictionaryEdited {
			get { return savedDictionary != null && txt_AutoSwitchDictionary.Text != savedDictionary; }
		}

		void RefreshDictionaryControls() {
			bool enabled = chk_AutoSwitch.IsOn && !dictionaryBusy;
			txt_AutoSwitchDictionary.IsEnabled = enabled;
			btn_UpdateAutoSwitchDictionary.IsEnabled = enabled && !installingRelease;
			btn_UpdateAutoSwitchDictionary.Text = dictionarySize.HasValue ?
				MMain.Lang[Languages.Element.Download] + " AS_dict.txt" + (dictionarySize.Value > 0 ?
					" (" + UpdateStatus.Size(dictionarySize.Value, MMain.Lang == Languages.Russian) + ")" : "") :
				MMain.Lang[Languages.Element.AutoSwitchUpdateDictionary];
		}

		static HttpWebResponse OpenAutoSwitchDictionary(string method, IWebProxy proxy) {
			var request = (HttpWebRequest)WebRequest.Create(AutoSwitchDictionaryUrl);
			request.Method = method;
			request.Timeout = 15000;
			request.ReadWriteTimeout = 30000;
			if (proxy != null) request.Proxy = proxy;
			return (HttpWebResponse)request.GetResponse();
		}

		sealed class DictionaryUpdate {
			internal string Text;
			internal Tuple<int, Color, int, string> Count;
			internal Action Apply;
		}

		static DictionaryUpdate DownloadDictionary(IWebProxy proxy, IProgress<UpdateProgress> progress) {
			string text;
			using (var response = OpenAutoSwitchDictionary("GET", proxy))
			using (var source = response.GetResponseStream())
			using (var data = new MemoryStream()) {
				UpdateProgress.CopyDownload(source, data, response.ContentLength, MaxDictionaryBytes, progress);
				progress.Report(new UpdateProgress(UpdateStep.ValidateDictionary));
				data.Position = 0;
				using (var reader = new StreamReader(data, new UTF8Encoding(false, true)))
					text = reader.ReadToEnd().Replace("\r\n", "\n").Replace("\n", Environment.NewLine);
			}
			var count = GetSnippetsCount(text);
			if (count.Item1 == 0 || count.Item2 == Color.Red)
				throw new InvalidDataException("Invalid auto-correction dictionary.");
			progress.Report(new UpdateProgress(UpdateStep.IndexDictionary));
			var apply = KMHook.PrepareAutoSwitch(text, count.Item1);
			if (apply == null) throw new InvalidDataException("Empty auto-correction dictionary.");
			return new DictionaryUpdate { Text = text, Count = count, Apply = apply };
		}

		async void btn_UpdateAutoSwitchDictionary_Click(object sender, EventArgs e) {
			if (dictionaryBusy || installingRelease) return;
			if (DictionaryEdited) {
				dictionaryStatus.Finish(SyncText("Сохраните или отмените правки словаря перед обновлением.",
					"Save or discard your dictionary edits before updating."), true);
				return;
			}
			bool checkSize = !dictionarySize.HasValue;
			dictionaryBusy = true;
			dictionarySize = null;
			RefreshDictionaryControls();
			RefreshReleaseDownloadButton();
			var progress = dictionaryStatus.Start(checkSize ? UpdateStep.CheckDictionary : UpdateStep.Connect);
			dictionaryStatus.BringIntoView();
			try {
				var path = AS_dictfile;
				var proxy = GetUpdateProxy();
				if (checkSize) {
					var size = await Task.Run(() => {
						using (var response = OpenAutoSwitchDictionary("HEAD", proxy)) return response.ContentLength;
					});
					if (IsDisposed) return;
					if (size > MaxDictionaryBytes) throw new InvalidDataException("Dictionary exceeds the size limit.");
					if (path == AS_dictfile) dictionarySize = size;
					dictionaryStatus.Finish(dictionarySize.HasValue ?
						SyncText("Нажмите «Скачать», чтобы заменить основной словарь. Личный словарь сохранится.",
							"Click Download to replace the main dictionary. Your personal dictionary will be kept.") : "");
					return;
				}

				var originalTime = dictionaryWriteTime;
				var update = await Task.Run(() => DownloadDictionary(proxy, progress));
				if (IsDisposed) return;
				if (path != AS_dictfile || profileTransferBusy || DictionaryEdited ||
						!chk_AutoSwitch.IsOn) {
					dictionaryStatus.Finish(SyncText("Словарь или настройки изменились. Повторите обновление.",
						"The dictionary or settings changed. Please try again."), true);
					return;
				}
				dictionaryStatus.Start(UpdateStep.SaveDictionary);
				SetProfileTransferBusy(true);
				try {
					bool saved = await Task.Run(() => {
						if (File.GetLastWriteTimeUtc(path) != originalTime) return false;
						WriteProfileText(path, update.Text);
						return true;
					});
					if (IsDisposed) return;
					if (!saved) {
						dictionaryStatus.Finish(SyncText("Файл словаря изменился. Откройте настройки заново.",
							"The dictionary file changed. Reopen Settings."), true);
						return;
					}
				} finally { SetProfileTransferBusy(false); }
				if (IsDisposed) return;
				if (path != AS_dictfile) {
					dictionaryStatus.Finish(SyncText("Словарь сохранён в предыдущем профиле.",
						"Dictionary saved to the previous profile."));
					return;
				}
				SetDictionaryEditor(update.Text, update.Count, update.Apply);
				dictionaryStatus.Finish(pendingDictionary == null ?
					SyncText("Словарь обновлён и уже используется.", "Dictionary updated and in use.") :
					SyncText("Словарь загружен. Нажмите «Применить», чтобы включить автоисправление.",
						"Dictionary downloaded. Click Apply to enable auto-correction."));
			} catch (Exception error) {
				var web = error as WebException;
				if (web != null && web.Response != null) web.Response.Dispose();
				Logging.Log(() => "Dictionary update failed: " + error.Message, 1);
				if (!IsDisposed) {
					var message = checkSize ? SyncText("Не удалось узнать размер словаря.", "Could not check the dictionary size.") :
						SyncText("Не удалось обновить словарь.", "Could not update the dictionary.");
					var reason = error is InvalidDataException || error is DecoderFallbackException ?
						SyncText("Проверьте размер и формат файла.", "Check the file size and format.") : error.Message;
					dictionaryStatus.Finish(message + " " + reason, true);
				}
			} finally {
				dictionaryBusy = false;
				if (!IsDisposed) {
					RefreshDictionaryControls();
					RefreshReleaseDownloadButton();
				}
			}
		}

		internal void ScheduleStartupUpdateCheck() {
			if (MMain.IsDevelopment || !chk_StartupUpdatesCheck.IsOn)
				return;
			var seconds = Math.Max(1, Math.Min(3600, MMain.MyConfs.ReadInt("Updates", "Delay")));
			var timer = new Timer { Interval = seconds * 1000 };
			timer.Tick += async (_, __) => {
				timer.Dispose();
				if (chk_StartupUpdatesCheck.IsOn && !IsDisposed && !updateBusy)
					await CheckForRelease(true);
			};
			Disposed += (_, __) => timer.Dispose();
			timer.Start();
		}

		async Task CheckForRelease(bool atStartup) {
			updateBusy = true;
			availableRelease = null;
			releaseChecked = false;
			RefreshReleaseDownloadButton();
			releaseDownloadStatus.Start(UpdateStep.CheckRelease);
			txt_UpdateDetails.Text = "";
			try {
				var proxy = GetUpdateProxy();
				var version = Assembly.GetExecutingAssembly().GetName().Version;
				availableRelease = await Task.Run(() => ReleaseUpdate.Check(version, proxy));
				if (IsDisposed)
					return;
				releaseChecked = true;
				releaseDownloadStatus.Finish("");
				if (availableRelease != null) txt_UpdateDetails.Text = availableRelease.Notes;
				if (atStartup && availableRelease != null)
					NotifyNewRelease(availableRelease.Version);
			} catch (Exception e) {
				availableRelease = null;
				Logging.Log(() => "Release check failed: " + e.Message, 1);
				if (!IsDisposed)
					releaseDownloadStatus.Finish(MMain.Lang[Languages.Element.UpdateCheckFailed] + " " + e.Message, true);
			} finally {
				updateBusy = false;
				if (!IsDisposed) RefreshReleaseDownloadButton();
			}
		}

		void NotifyNewRelease(Version version) {
			var title = String.Format(MMain.Lang[Languages.Element.NewReleaseAvailable], version);
			var body = MMain.Lang[Languages.Element.NewReleaseInstructions];
			if (icon.trIcon.Visible) {
				icon.trIcon.BalloonTipClicked += (_, __) => ShowUpdateSettings();
				icon.trIcon.ShowBalloonTip(7000, title, body, ToolTipIcon.Info);
			} else {
				MessageBox.Show(body, title, MessageBoxButtons.OK, MessageBoxIcon.Information);
			}
		}

		void ShowUpdateSettings() {
			SelectSettingsPage(tab_updates);
			if (!SettingsVisible)
				SetSettingsVisible(true);
			else
				settingsWindow.Activate();
		}

		IWebProxy GetUpdateProxy() {
			return String.IsNullOrWhiteSpace(txt_ProxyServerPort.Text) ? null : MakeProxy();
		}

		void RefreshReleaseDownloadButton() {
			bool found = availableRelease != null;
			btn_DownloadUpdate.IsEnabled = !updateBusy && !dictionaryBusy && !MMain.IsDevelopment;
			btn_DownloadUpdate.Text = installingRelease ? SyncText("Обновление…", "Updating…") :
				updateBusy ? SyncText("Проверка…", "Checking…") :
				found ? String.Format(MMain.Lang[Languages.Element.UpdateMahou], availableRelease.Version) :
				releaseChecked ? SyncText("Проверить ещё раз", "Check again") :
				SyncText("Проверить обновления", "Check for updates");
			grb_MahouReleaseTitle.Visibility = found && txt_UpdateDetails.Text.Length != 0 ?
				System.Windows.Visibility.Visible : System.Windows.Visibility.Collapsed;
			if (found)
				grb_MahouReleaseTitle.Header = SyncText("Что нового в версии ", "What's new in ") + availableRelease.Version;
			releaseSummary.Visibility = !updateBusy && releaseChecked ? System.Windows.Visibility.Visible : System.Windows.Visibility.Collapsed;
			releaseSummary.Text = found ? SyncText("После установки программа перезапустится.",
					"The app will restart after installation.") : MMain.Lang[Languages.Element.YouHaveLatest];
		}

		bool SaveChangesBeforeUpdate() {
			if (savedSettings == null || (!passwordEdited && SettingsValues().SequenceEqual(savedSettings)))
				return true;
			var message = SyncText(
				"Сохранить изменения и продолжить обновление? При отмене программа останется открытой.",
				"Save changes and continue updating? Cancel to keep Text Switcher open.");
			return MessageBox.Show(SettingsOwner, message, Program.DisplayName, MessageBoxButtons.OKCancel,
				MessageBoxIcon.Question) == DialogResult.OK && SaveConfigs();
		}

		async void Btn_DownloadUpdateClick(object sender, EventArgs e) {
			if (MMain.IsDevelopment || updateBusy || dictionaryBusy)
				return;
			if (availableRelease == null) {
				await CheckForRelease(false);
				return;
			}

			updateBusy = installingRelease = true;
			RefreshDictionaryControls();
			RefreshReleaseDownloadButton();
			releaseDownloadStatus.Finish("");
			var release = availableRelease;
			string stage = null;
			bool installerStarted = false;
			try {
				if (!SaveChangesBeforeUpdate()) return;
				var proxy = GetUpdateProxy();
				var executable = Application.ExecutablePath;
				var arguments = MMain.StartupArguments;
				var russian = MMain.Lang == Languages.Russian;
				var progress = releaseDownloadStatus.Start(UpdateStep.Connect);
				releaseDownloadStatus.BringIntoView();
				stage = await Task.Run(() => ReleaseUpdate.Prepare(release, proxy, executable, arguments, russian, progress));
				// The user may have continued editing while the download was in progress.
				if (IsDisposed) return;
				if (profileTransferBusy) {
					releaseDownloadStatus.Finish(SyncText("Дождитесь завершения операции с профилем и повторите обновление.",
						"Wait for the profile operation to finish and retry the update."), true);
					return;
				}
				if (!SaveChangesBeforeUpdate() || !MMain.MyConfs.WriteToDisk(true)) {
					releaseDownloadStatus.Finish(SyncText("Установка отменена.", "Installation cancelled."));
					return;
				}
				releaseDownloadStatus.Start(UpdateStep.StartInstaller);
				// Lock edits only for the final profile snapshot and handoff, keeping the UI thread free.
				var profile = Configs.filePath;
				settingsWindow.IsEnabled = false;
				SetProfileTransferBusy(true);
				try {
					await Task.Run(() => ReleaseUpdate.StartInstaller(stage, profile, executable));
					installerStarted = true;
				} finally {
					if (!installerStarted) {
						SetProfileTransferBusy(false);
						if (!IsDisposed) settingsWindow.IsEnabled = true;
					}
				}
			} catch (Exception error) {
				Logging.Log(() => "Update preparation failed: " + error.Message, 1);
				if (!IsDisposed)
					releaseDownloadStatus.Finish(MMain.Lang[Languages.Element.UpdateDownloadFailed] + " " + error.Message, true);
				return;
			} finally {
				if (!installerStarted) {
					if (stage != null) System.Threading.ThreadPool.QueueUserWorkItem(_ => ReleaseUpdate.Cleanup(stage));
					updateBusy = installingRelease = false;
					if (!IsDisposed) {
						RefreshDictionaryControls();
						RefreshReleaseDownloadButton();
					}
				}
			}

			try { PreExit(); }
			catch (Exception error) { Logging.Log(() => "Update shutdown cleanup failed: " + error.Message, 1); }
			Application.ExitThread();
		}
	}
}
