using System;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Mahou {
	public partial class MahouUI {
		ReleaseUpdate.Release availableRelease;
		readonly UpdateStatus releaseCheckStatus = new UpdateStatus();
		readonly UpdateStatus releaseDownloadStatus = new UpdateStatus();
		bool updateBusy;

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
			btn_CheckForUpdates.IsEnabled = false;
			availableRelease = null;
			RefreshReleaseDownloadButton();
			releaseDownloadStatus.Finish("");
			releaseCheckStatus.Start(UpdateStep.CheckRelease);
			txt_UpdateDetails.Text = "";
			grb_MahouReleaseTitle.Header = MMain.Lang[Languages.Element.tab_Updates];
			try {
				var proxy = GetUpdateProxy();
				var version = Assembly.GetExecutingAssembly().GetName().Version;
				availableRelease = await Task.Run(() => ReleaseUpdate.Check(version, proxy));
				if (IsDisposed)
					return;
				var lang = MMain.Lang;
				grb_MahouReleaseTitle.Header = availableRelease == null ? lang[Languages.Element.tab_Updates] : availableRelease.Title;
				txt_UpdateDetails.Text = availableRelease == null ? lang[Languages.Element.YouHaveLatest] : availableRelease.Notes;
				if (atStartup && availableRelease != null)
					NotifyNewRelease(availableRelease.Version);
			} catch (Exception e) {
				availableRelease = null;
				Logging.Log(() => "Release check failed: " + e.Message, 1);
				if (!IsDisposed) {
					grb_MahouReleaseTitle.Header = MMain.Lang[Languages.Element.Error];
					txt_UpdateDetails.Text = MMain.Lang[Languages.Element.UpdateCheckFailed] + "\r\n" + e.Message;
				}
			} finally {
				updateBusy = false;
				if (!IsDisposed) {
					releaseCheckStatus.Finish("");
					btn_CheckForUpdates.IsEnabled = true;
					RefreshReleaseDownloadButton();
				}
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
			var caption = MMain.Lang[Languages.Element.UpdateMahou];
			btn_DownloadUpdate.Text = availableRelease == null ? MMain.Lang[Languages.Element.DownloadUpdate] :
				String.Format(caption, availableRelease.Version);
			grb_DownloadUpdate.IsEnabled = availableRelease != null;
			btn_DownloadUpdate.IsEnabled = !updateBusy && !MMain.IsDevelopment;
		}

		async void Btn_CheckForUpdatesClick(object sender, EventArgs e) {
			if (!MMain.IsDevelopment && !updateBusy)
				await CheckForRelease(false);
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
			if (MMain.IsDevelopment || updateBusy || availableRelease == null)
				return;

			updateBusy = true;
			btn_CheckForUpdates.IsEnabled = btn_DownloadUpdate.IsEnabled = false;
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
				if (!SaveChangesBeforeUpdate() || !MMain.MyConfs.WriteToDisk(true)) {
					releaseDownloadStatus.Finish(SyncText("Установка отменена.", "Installation cancelled."));
					return;
				}
				releaseDownloadStatus.Start(UpdateStep.StartInstaller);
				ReleaseUpdate.StartInstaller(stage);
				installerStarted = true;
			} catch (Exception error) {
				Logging.Log(() => "Update preparation failed: " + error.Message, 1);
				if (!IsDisposed)
					releaseDownloadStatus.Finish(MMain.Lang[Languages.Element.UpdateDownloadFailed] + " " + error.Message, true);
				return;
			} finally {
				if (!installerStarted) {
					if (stage != null) System.Threading.ThreadPool.QueueUserWorkItem(_ => ReleaseUpdate.Cleanup(stage));
					updateBusy = false;
					if (!IsDisposed) {
						btn_CheckForUpdates.IsEnabled = true;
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
