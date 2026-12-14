using System;
using System.Linq;
using System.Net;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace Mahou {
	public partial class MahouUI {
		ReleaseUpdate.Release availableRelease;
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
			btn_CheckForUpdates.Text = MMain.Lang[Languages.Element.Checking];
			grb_DownloadUpdate.IsEnabled = false;
			try {
				var proxy = GetUpdateProxy();
				var version = Assembly.GetExecutingAssembly().GetName().Version;
				availableRelease = await Task.Run(() => ReleaseUpdate.Check(version, proxy));
				if (IsDisposed)
					return;
				var lang = MMain.Lang;
				grb_MahouReleaseTitle.Header = availableRelease == null ? lang[Languages.Element.tab_Updates] : availableRelease.Title;
				txt_UpdateDetails.Text = availableRelease == null ? lang[Languages.Element.YouHaveLatest] : availableRelease.Notes;
				RefreshReleaseDownloadButton();
				if (atStartup && availableRelease != null)
					NotifyNewRelease(availableRelease.Version);
			} catch (Exception e) {
				availableRelease = null;
				Logging.Log(() => "Release check failed: " + e.Message, 1);
				if (!atStartup && !IsDisposed) {
					grb_MahouReleaseTitle.Header = MMain.Lang[Languages.Element.Error];
					txt_UpdateDetails.Text = MMain.Lang[Languages.Element.UpdateCheckFailed] + "\r\n" + e.Message;
				}
			} finally {
				updateBusy = false;
				if (!IsDisposed) {
					btn_CheckForUpdates.IsEnabled = true;
					btn_CheckForUpdates.Text = MMain.Lang[Languages.Element.CheckForUpdates];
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
			btn_DownloadUpdate.Text = MMain.Lang[Languages.Element.DownloadUpdate] + "...";
			var release = availableRelease;
			string stage = null;
			bool installerStarted = false;
			try {
				if (!SaveChangesBeforeUpdate()) return;
				var proxy = GetUpdateProxy();
				var executable = Application.ExecutablePath;
				var arguments = MMain.StartupArguments;
				var russian = MMain.Lang == Languages.Russian;
				var progress = new Progress<int>(value => {
					if (!IsDisposed && updateBusy)
						prb_UpdateDownloadProgress.Value = value;
				});
				stage = await Task.Run(() => ReleaseUpdate.Prepare(release, proxy, executable, arguments, russian, progress));
				// The user may have continued editing while the download was in progress.
				if (IsDisposed || !SaveChangesBeforeUpdate() || !MMain.MyConfs.WriteToDisk(true)) return;
				prb_UpdateDownloadProgress.Value = 100;
				ReleaseUpdate.StartInstaller(stage);
				installerStarted = true;
			} catch (Exception error) {
				Logging.Log(() => "Update preparation failed: " + error.Message, 1);
				if (!IsDisposed)
					MessageBox.Show(SettingsOwner, MMain.Lang[Languages.Element.UpdateDownloadFailed] + "\r\n\r\n" + error.Message,
						MMain.Lang[Languages.Element.Error], MessageBoxButtons.OK, MessageBoxIcon.Error);
				return;
			} finally {
				if (!installerStarted) {
					if (stage != null) ReleaseUpdate.Cleanup(stage);
					updateBusy = false;
					if (!IsDisposed) {
						prb_UpdateDownloadProgress.Value = 0;
						btn_CheckForUpdates.IsEnabled = btn_DownloadUpdate.IsEnabled = true;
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
