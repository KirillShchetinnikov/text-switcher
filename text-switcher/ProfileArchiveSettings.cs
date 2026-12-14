using System;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Forms = System.Windows.Forms;

namespace Mahou {
	public partial class MahouUI {
		readonly SettingsButton saveArchive = new SettingsButton();
		readonly SettingsButton restoreArchive = new SettingsButton();
		readonly TextBlock archiveStatus = new TextBlock { TextWrapping = TextWrapping.Wrap };
		string archiveStatusRu, archiveStatusEn;

		readonly ListBox localArchives = new ListBox { MaxHeight = 208, ItemTemplate = null };
		readonly SettingsButton refreshArchives = new SettingsButton();
		readonly SettingsButton restoreSelectedArchive = new SettingsButton();
		readonly TextBlock listMessage = SecondaryText();
		int archiveRequest;
		string manualArchive;

		void UpdateRestoreAction() {
			restoreSelectedArchive.IsEnabled = !profileTransferBusy && !automaticBackupBusy && localArchives.SelectedItem != null;
		}

		async void ListArchives() {
			int request = ++archiveRequest;
			var folder = automaticBackup == null ? null : automaticBackup.Folder;
			var manual = manualArchive;
			localArchives.Items.Clear();
			localArchives.Visibility = Visibility.Collapsed;
			if (!tab_backup.IsVisible) return;
			listMessage.Text = SyncText("Поиск копий…", "Looking for backups…");
			try {
				var files = await Task.Run(() => {
					string mask = MMain.IsDevelopment ? "TextSwitcher.Dev-auto-*.zip" : "TextSwitcher-auto-*.zip";
					var paths = String.IsNullOrEmpty(folder) ? Enumerable.Empty<string>() : Directory.EnumerateFiles(folder, mask);
					if (manual != null) paths = paths.Concat(new[] { manual });
					return paths.Distinct(StringComparer.OrdinalIgnoreCase).Select(path => new FileInfo(path))
						.Where(file => file.Exists).OrderByDescending(file => file.LastWriteTimeUtc)
						.Select(file => new { file.FullName, file.Name, file.Length, file.LastWriteTime }).ToList();
				});
				if (IsDisposed || request != archiveRequest) return;
				foreach (var file in files) {
					var title = new TextBlock { Text = file.Name, TextWrapping = TextWrapping.Wrap };
					var info = SecondaryText();
					info.Text = file.LastWriteTime.ToString("g") + "   ·   " +
						Math.Ceiling(file.Length / 1024.0).ToString("N0") + SyncText(" КБ", " KB");
					var row = new ListBoxItem { Tag = file.FullName, Content = new StackPanel { Children = { title, info } } };
					AutomationProperties.SetName(row, title.Text + " " + info.Text);
					localArchives.Items.Add(row);
				}
				localArchives.Visibility = files.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
				listMessage.Text = files.Count > 0 ? SyncText("Выберите копию для восстановления.", "Choose a backup to restore.") :
					SyncText("Здесь появятся автоматические копии и последний ZIP, сохранённый в этом сеансе.",
						"Automatic backups and the latest ZIP saved in this session appear here.");
			} catch (Exception) {
				if (!IsDisposed && request == archiveRequest)
					listMessage.Text = SyncText("Не удалось прочитать папку с копиями.", "Could not read the backup folder.");
			}
		}

		void BuildArchiveCard() {
			AutomationProperties.SetLiveSetting(archiveStatus, AutomationLiveSetting.Polite);
			saveArchive.Click += async (_, __) => await SaveProfileArchive();
			restoreArchive.Click += async (_, __) => await RestoreProfileArchive();
			tab_backup.AddCard("ZIP-архив на диске", "ZIP archive on disk",
				archiveStatus, Row(saveArchive, restoreArchive));
			BuildAutomaticBackupCard();
			tab_backup.AddCard("Доступные копии", "Available backups", listMessage, localArchives,
				Row(restoreSelectedArchive, refreshArchives));
			tab_backup.IsVisibleChanged += (_, e) => { if ((bool)e.NewValue) ListArchives(); };
			localArchives.SelectionChanged += (_, __) => UpdateRestoreAction();
			refreshArchives.Click += (_, __) => ListArchives();
			restoreSelectedArchive.Click += async (_, __) => {
				var selected = localArchives.SelectedItem as ListBoxItem;
				if (selected != null) await RestoreProfileArchive((string)selected.Tag);
			};
			RefreshArchiveControls();
		}

		void RefreshArchiveControls() {
			refreshArchives.Text = SyncText("Обновить список", "Refresh list");
			restoreSelectedArchive.Text = SyncText("Восстановить выбранную копию…", "Restore selected backup…");
			AutomationProperties.SetName(localArchives, SyncText("Резервные копии", "Backups"));
			UpdateRestoreAction();
			saveArchive.Text = SyncText("Сохранить ZIP…", "Save ZIP…");
			restoreArchive.Text = SyncText("Восстановить из ZIP…", "Restore from ZIP…");
			saveArchive.IsEnabled = !profileTransferBusy;
			restoreArchive.IsEnabled = !profileTransferBusy && !automaticBackupBusy;
			archiveStatus.Text = archiveStatusRu == null ?
				SyncText("Архив включает сохранённые настройки, подстановки и словари.",
					"The archive includes saved settings, snippets, and dictionaries.") :
				SyncText(archiveStatusRu, archiveStatusEn);
			RefreshAutomaticBackupControls();
		}

		void ReportArchiveStatus(string russian, string english) {
			archiveStatusRu = russian;
			archiveStatusEn = english;
			RefreshArchiveControls();
			AnnounceTransferStatus(archiveStatus);
		}

		async Task SaveProfileArchive() {
			if (profileTransferBusy || configs_loading) return;
			SetProfileTransferBusy(true);
			try {
				string destination;
				using (var dialog = new Forms.SaveFileDialog {
					Title = SyncText("Сохранить резервную копию", "Save a backup"),
					Filter = "ZIP (*.zip)|*.zip", DefaultExt = "zip", AddExtension = true,
					FileName = "TextSwitcher-backup-" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm") + ".zip",
					OverwritePrompt = true, CheckPathExists = true, RestoreDirectory = true
				}) {
					if (dialog.ShowDialog(SettingsOwner) != Forms.DialogResult.OK) return;
					destination = dialog.FileName;
				}
				if (!String.Equals(Path.GetExtension(destination), ".zip", StringComparison.OrdinalIgnoreCase)) {
					ReportArchiveStatus("Укажите имя файла с расширением .zip.", "Enter a file name ending in .zip.");
					return;
				}
				var path = Configs.filePath;
				var saved = MMain.MyConfs._INI.Raw;
				ReportArchiveStatus("Создание резервной копии…", "Creating the backup…");
				await Task.Run(() => ProfileArchive.Write(destination, ProfileArchive.Capture(path, saved)));
				if (!IsDisposed) {
					manualArchive = destination;
					ReportArchiveStatus("Архив сохранён. " + destination, "Archive saved. " + destination);
					ListArchives();
				}
			} catch (Exception error) {
				if (!IsDisposed) ShowArchiveError(error, false);
			} finally { SetProfileTransferBusy(false); }
		}

		async Task RestoreProfileArchive(string source = null) {
			if (profileTransferBusy || automaticBackupBusy || configs_loading) return;
			SetProfileTransferBusy(true);
			var path = Configs.filePath;
			string recovery = null;
			try {
				recovery = ProfileArchive.RecoveryPath(path, MMain.IsDevelopment);
				if (source == null) using (var dialog = new Forms.OpenFileDialog {
					Title = SyncText("Открыть резервную копию", "Open a backup"),
					Filter = "ZIP (*.zip)|*.zip", CheckFileExists = true, RestoreDirectory = true
				}) {
					if (dialog.ShowDialog(SettingsOwner) != Forms.DialogResult.OK) return;
					source = dialog.FileName;
				}
				ReportArchiveStatus("Проверка резервной копии…", "Checking the backup…");
				var files = await Task.Run(() => ProfileArchive.Read(source));
				if (IsDisposed) return;
				if (!String.Equals(path, Configs.filePath, StringComparison.OrdinalIgnoreCase) || configs_loading) {
					ReportArchiveStatus("Профиль изменился. Откройте архив ещё раз.", "The profile changed. Open the archive again.");
					return;
				}
				if (!ConfirmProfileTransfer(
					Path.GetFileName(source) + Environment.NewLine + "Восстановить настройки и файлы из ZIP? Перед заменой будет сохранена копия текущего профиля. Несохранённые изменения в окне настроек будут сброшены.",
					Path.GetFileName(source) + Environment.NewLine + "Restore the settings and files from the ZIP? The current profile will be backed up first. Unsaved edits in Settings will be discarded.")) {
					ReportArchiveStatus("Восстановление отменено.", "Restore cancelled.");
					return;
				}
				if (IsDisposed || !String.Equals(path, Configs.filePath, StringComparison.OrdinalIgnoreCase)) return;
				ReportArchiveStatus("Восстановление профиля…", "Restoring the profile…");
				ProfileArchive.Restore(path, MMain.MyConfs._INI.Raw, recovery, files, ReloadArchivedProfile);
				ReportArchiveStatus("Копия восстановлена. Предыдущий профиль сохранён в " + recovery,
					"Backup restored. The previous profile was saved to " + recovery);
				ScheduleSettingsSync();
			} catch (Exception error) {
				if (IsDisposed) return;
				if (recovery != null && error is AggregateException)
					ReportArchiveStatus("Не удалось завершить восстановление. Предыдущая копия сохранена в " + recovery,
						"Restore could not be completed. The previous backup was saved to " + recovery);
				else ShowArchiveError(error, true);
			} finally { SetProfileTransferBusy(false); }
		}

		void ReloadArchivedProfile() {
			AutoSwitchDictionaryTooBig = false;
			ReloadTransferredSettings();
		}

		void ShowArchiveError(Exception error, bool restoring) {
			if (restoring && (error is InvalidDataException || error is ArgumentException))
				ReportArchiveStatus("Не удалось прочитать ZIP-копию Text Switcher. Проверьте файл.",
					"Could not read the Text Switcher ZIP backup. Check the file.");
			else if (restoring)
				ReportArchiveStatus("Не удалось восстановить резервную копию.", "Could not restore the backup.");
			else ReportArchiveStatus("Не удалось сохранить ZIP. Проверьте доступ к папке и размер профиля.",
				"Could not save the ZIP. Check folder access and profile size.");
		}
	}
}
