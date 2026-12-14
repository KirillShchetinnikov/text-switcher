using System;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Forms = System.Windows.Forms;

namespace Mahou {
	public partial class MahouUI {
		const int AutomaticBackupInterval = 5 * 60 * 1000;
		readonly SettingsToggle enableAutomaticBackup = new SettingsToggle();
		readonly SettingsButton chooseAutomaticBackupFolder = new SettingsButton();
		readonly TextBlock automaticBackupFolder = new TextBlock { TextWrapping = TextWrapping.Wrap };
		readonly TextBlock automaticBackupStatus = new TextBlock { TextWrapping = TextWrapping.Wrap };
		AutomaticProfileBackup automaticBackup;
		Forms.Timer automaticBackupTimer;
		string automaticBackupProfile;
		bool automaticBackupBusy, automaticBackupUpdatingControls, automaticBackupFailed;

		void BuildAutomaticBackupCard() {
			AutomationProperties.SetLiveSetting(automaticBackupStatus, AutomationLiveSetting.Polite);
			chooseAutomaticBackupFolder.Click += (_, __) => ChooseAutomaticBackupFolder();
			enableAutomaticBackup.Checked += (_, __) => ChangeAutomaticBackupEnabled();
			enableAutomaticBackup.Unchecked += (_, __) => ChangeAutomaticBackupEnabled();
			tab_backup.AddCard("Автоматические копии на диске", "Automatic backups to disk",
				enableAutomaticBackup, automaticBackupFolder, Row(chooseAutomaticBackupFolder), automaticBackupStatus);
			RefreshAutomaticBackupControls();
		}

		internal void InitializeAutomaticBackup() {
			automaticBackupTimer = new Forms.Timer();
			automaticBackupTimer.Tick += async (_, __) => await RunAutomaticBackup();
			Disposed += (_, __) => automaticBackupTimer.Dispose();
			ScheduleAutomaticBackup();
		}

		void ScheduleAutomaticBackup() {
			if (automaticBackupTimer == null || IsDisposed) return;
			LoadAutomaticBackup();
			automaticBackupTimer.Stop();
			if (automaticBackup == null || !automaticBackup.Enabled) return;
			automaticBackupTimer.Interval = 750;
			automaticBackupTimer.Start();
		}

		void LoadAutomaticBackup() {
			if (automaticBackupBusy || (automaticBackup != null &&
				String.Equals(automaticBackupProfile, Configs.filePath, StringComparison.OrdinalIgnoreCase))) return;
			automaticBackupProfile = Configs.filePath;
			automaticBackup = null;
			automaticBackupFailed = false;
			try { automaticBackup = new AutomaticProfileBackup(automaticBackupProfile, MMain.IsDevelopment); }
			catch (IOException) { automaticBackupFailed = true; }
			catch (UnauthorizedAccessException) { automaticBackupFailed = true; }
			RefreshAutomaticBackupControls();
		}

		void RefreshAutomaticBackupControls() {
			var store = automaticBackup;
			var folder = store == null ? null : store.Folder;
			var enabled = store != null && store.Enabled;
			var time = store == null ? null : store.LatestTime;
			automaticBackupUpdatingControls = true;
			try {
				enableAutomaticBackup.Text = SyncText("Автоматически сохранять ZIP", "Save ZIP backups automatically");
				enableAutomaticBackup.IsOn = enabled;
				enableAutomaticBackup.IsEnabled = !automaticBackupBusy && !String.IsNullOrEmpty(folder);
				chooseAutomaticBackupFolder.Text = SyncText("Выбрать папку…", "Choose folder…");
				chooseAutomaticBackupFolder.IsEnabled = !automaticBackupBusy;
				automaticBackupFolder.Text = folder ?? "";
				automaticBackupFolder.Visibility = String.IsNullOrEmpty(folder) ? Visibility.Collapsed : Visibility.Visible;
				if (automaticBackupFailed)
					automaticBackupStatus.Text = SyncText("Не удалось сохранить автоматическую копию. Проверьте доступ к папке.",
						"Could not save an automatic backup. Check folder access.");
				else if (time.HasValue)
					automaticBackupStatus.Text = SyncText("Последняя копия ", "Last backup ") + time.Value.ToString("g");
				else if (enabled)
					automaticBackupStatus.Text = SyncText("Первая копия будет создана автоматически.",
						"The first backup will be created automatically.");
				else automaticBackupStatus.Text = String.IsNullOrEmpty(folder)
					? SyncText("Выберите папку для автоматических копий.", "Choose a folder for automatic backups.") : "";
			} finally { automaticBackupUpdatingControls = false; }
		}

		void ChooseAutomaticBackupFolder() {
			if (automaticBackupBusy) return;
			LoadAutomaticBackup();
			var store = automaticBackup;
			if (store == null) return;
			automaticBackupBusy = true;
			RefreshArchiveControls();
			try {
				using (var dialog = new Forms.FolderBrowserDialog {
					Description = SyncText("Папка для автоматических резервных копий", "Folder for automatic backups"),
					SelectedPath = store.Folder ?? Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
					ShowNewFolderButton = true
				}) {
					if (dialog.ShowDialog(SettingsOwner) != Forms.DialogResult.OK) return;
					if (store != automaticBackup ||
						!String.Equals(automaticBackupProfile, Configs.filePath, StringComparison.OrdinalIgnoreCase)) return;
					store.ChooseFolder(dialog.SelectedPath);
					ListArchives();
				}
				automaticBackupFailed = false;
			} catch (Exception) { automaticBackupFailed = true; }
			finally {
				automaticBackupBusy = false;
				ScheduleAutomaticBackup();
				if (!IsDisposed) RefreshArchiveControls();
			}
		}

		void ChangeAutomaticBackupEnabled() {
			if (automaticBackupUpdatingControls || automaticBackupBusy || automaticBackup == null) return;
			try {
				automaticBackup.SetEnabled(enableAutomaticBackup.IsOn);
				automaticBackupFailed = false;
				ScheduleAutomaticBackup();
			} catch (Exception) { automaticBackupFailed = true; }
			RefreshAutomaticBackupControls();
		}

		async Task RunAutomaticBackup() {
			if (IsDisposed) return;
			automaticBackupTimer.Interval = AutomaticBackupInterval;
			if (automaticBackupBusy || profileTransferBusy || configs_loading) {
				automaticBackupTimer.Interval = 5000;
				return;
			}
			LoadAutomaticBackup();
			var store = automaticBackup;
			if (store == null || !store.Enabled) {
				automaticBackupTimer.Stop();
				return;
			}
			var path = automaticBackupProfile;
			var settings = MMain.MyConfs._INI.Raw;
			var previousTime = store.LatestTime;
			var wasFailed = automaticBackupFailed;
			automaticBackupBusy = true;
			RefreshArchiveControls();
			try {
				await Task.Run(() => store.SaveIfChanged(settings));
				automaticBackupFailed = false;
			} catch (Exception) {
				automaticBackupFailed = true;
			} finally {
				automaticBackupBusy = false;
				if (!IsDisposed) {
					if (!String.Equals(path, Configs.filePath, StringComparison.OrdinalIgnoreCase)) ScheduleAutomaticBackup();
					RefreshArchiveControls();
					if (previousTime != store.LatestTime) ListArchives();
					if (wasFailed != automaticBackupFailed || previousTime != store.LatestTime)
						AnnounceTransferStatus(automaticBackupStatus);
				}
			}
		}
	}
}
