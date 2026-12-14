using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace Mahou {
	public partial class MahouUI {
		readonly SettingsPage tab_samba = new SettingsPage("Samba / SMB", "Samba / SMB");
		readonly TextBlock sambaFolderLabel = new TextBlock();
		readonly TextBox sambaFolder = new TextBox();
		readonly SettingsButton sambaConnect = new SettingsButton();
		readonly SettingsButton sambaDisconnect = new SettingsButton();
		readonly SettingsButton sambaSync = new SettingsButton();
		readonly SettingsToggle sambaAutomatic = new SettingsToggle();
		readonly TextBlock sambaStatus = new TextBlock { TextWrapping = TextWrapping.Wrap };
		readonly SyncSelection sambaSelection = new SyncSelection();
		SambaSettingsStore samba;
		string sambaConfigPath, sambaStatusRu, sambaStatusEn;
		bool sambaBusy, sambaUpdatingControls;

		void BuildSambaCard() {
			AutomationProperties.SetLiveSetting(sambaStatus, AutomationLiveSetting.Polite);
			AutomationProperties.SetLabeledBy(sambaFolder, sambaFolderLabel);
			sambaSelection.Versions.SelectionChanged += (_, __) => {
				if (!sambaUpdatingControls) RefreshSambaControls();
			};
			sambaFolder.TextChanged += (_, __) => {
				if (!sambaUpdatingControls) RefreshSambaControls();
			};
			sambaConnect.Click += async (_, __) => await ConnectSamba();
			sambaDisconnect.Click += (_, __) => DisconnectSamba();
			sambaSync.Click += async (_, __) => await RunSambaSync(true);
			sambaAutomatic.Checked += (_, __) => ChangeSambaAutomatic();
			sambaAutomatic.Unchecked += (_, __) => ChangeSambaAutomatic();
			tab_samba.AddCard("Сетевая папка", "Network folder", Field(sambaFolderLabel, sambaFolder, true),
				sambaSelection.Connection, sambaStatus, sambaAutomatic, sambaSelection.Versions, Row(sambaConnect, sambaSync, sambaDisconnect));
			RefreshSambaControls();
		}

		void LoadSamba() {
			if (samba != null && String.Equals(sambaConfigPath, Configs.filePath, StringComparison.OrdinalIgnoreCase)) return;
			sambaConfigPath = Configs.filePath;
			samba = null;
			sambaSelection.CancelRead();
			sambaSelection.Clear();
			try {
				samba = new SambaSettingsStore(sambaConfigPath, MMain.IsDevelopment);
				sambaFolder.Text = samba.Folder ?? "";
				SetSambaStatus(null, null);
			} catch (Exception error) { ShowSambaError(error); }
		}

		void RefreshSambaControls() {
			var connected = samba != null && samba.Folder != null;
			var resolving = sambaSelection.Heads != null;
			sambaSelection.Describe(connected, false, connected ? samba.LastSyncUtcTicks : 0, MMain.Lang == Languages.Russian);
			sambaUpdatingControls = true;
			try {
				sambaFolderLabel.Text = SyncText(@"Путь к папке, например \\server\share",
					@"Folder path, for example \\server\share");
				sambaConnect.Text = SyncText("Подключить", "Connect");
				sambaDisconnect.Text = SyncText("Отключить", "Disconnect");
				sambaSync.Text = sambaSelection.Reading != null ? SyncText("Отменить чтение", "Cancel read") :
					resolving ? SyncText("Применить выбранную версию", "Use selected version") :
					SyncText("Синхронизировать сейчас", "Sync now");
				sambaAutomatic.Text = SyncText("Автоматическая синхронизация", "Automatic sync");
				sambaAutomatic.IsOn = connected && samba.Automatic;
				sambaFolder.IsReadOnly = connected || sambaBusy;
				sambaConnect.IsEnabled = !sambaBusy && !String.IsNullOrWhiteSpace(sambaFolder.Text);
				sambaDisconnect.IsEnabled = !sambaBusy;
				sambaSync.IsEnabled = sambaSelection.CanCancel || connected && !profileTransferBusy && !sambaBusy &&
					(!resolving || sambaSelection.Versions.SelectedItem != null);
				sambaAutomatic.IsEnabled = connected && !sambaBusy;
				sambaConnect.Visibility = connected ? Visibility.Collapsed : Visibility.Visible;
				var visibility = connected ? Visibility.Visible : Visibility.Collapsed;
				sambaSync.Visibility = sambaDisconnect.Visibility = sambaAutomatic.Visibility = visibility;
				sambaSelection.Versions.Visibility = resolving ? Visibility.Visible : Visibility.Collapsed;
				sambaSelection.Versions.IsEnabled = !sambaBusy;
				AutomationProperties.SetName(sambaSelection.Versions, SyncText("Версия настроек", "Settings version"));
				sambaStatus.Text = sambaStatusRu == null
					? (connected ? SyncText("Синхронизируются сохранённые настройки текста и горячих клавиш.", "Sync includes saved text settings and shortcuts.")
						: SyncText("Windows использует доступ к папке из текущего сеанса.",
							"Windows uses the folder access from the current session."))
					: SyncText(sambaStatusRu, sambaStatusEn);
			} finally { sambaUpdatingControls = false; }
		}

		void SetSambaStatus(string russian, string english) {
			sambaStatusRu = russian;
			sambaStatusEn = english;
			RefreshSambaControls();
			AnnounceTransferStatus(sambaStatus);
		}

		void ShowSambaError(Exception error) {
			if (error is ArgumentException || error is NotSupportedException)
				SetSambaStatus(@"Укажите полный путь к папке, например \\server\share.",
					@"Enter a full folder path, such as \\server\share.");
			else if (error is InvalidDataException)
				SetSambaStatus("Не удалось прочитать версию настроек.", "Could not read the settings version.");
			else SetSambaStatus("Папка недоступна для чтения или записи. Проверьте путь и права в Проводнике.",
				"The folder could not be read or written. Check the path and permissions in File Explorer.");
		}

		async Task ConnectSamba() {
			if (sambaBusy) return;
			var folder = sambaFolder.Text;
			LoadSamba();
			var store = samba;
			if (store == null || store.Folder != null) return;
			sambaBusy = true;
			SetSambaStatus("Проверка доступа к папке…", "Checking folder access…");
			try {
				await Task.Run(() => store.Connect(folder));
				if (IsCurrentSamba(store, sambaConfigPath)) {
					sambaFolder.Text = store.Folder;
					sambaSelection.Clear();
					SetSambaStatus("Папка подключена. Нажмите «Синхронизировать сейчас» для первого обмена.",
						"Folder connected. Select Sync now to start syncing.");
				}
			} catch (Exception error) {
				if (IsCurrentSamba(store, sambaConfigPath)) ShowSambaError(error);
			} finally {
				sambaBusy = false;
				if (!IsDisposed) RefreshSambaControls();
			}
		}

		void DisconnectSamba() {
			if (sambaBusy || samba == null) return;
			try {
				samba.Disconnect();
				sambaSelection.Clear();
				SetSambaStatus("Папка отключена на этом ПК.", "Folder disconnected on this PC.");
			} catch (Exception error) { ShowSambaError(error); }
		}

		void ChangeSambaAutomatic() {
			if (sambaUpdatingControls || sambaBusy || samba == null || samba.Folder == null) return;
			try {
				samba.SetAutomatic(sambaAutomatic.IsOn);
				ScheduleSettingsSync();
			} catch (Exception error) { ShowSambaError(error); }
		}

		async Task RunSambaSync(bool manual) {
			if (manual && sambaSelection.CanCancel) {
				sambaSelection.CancelRead();
				SetSambaStatus("Отмена чтения…", "Cancelling read…");
				return;
			}
			if (sambaBusy || profileTransferBusy || IsDisposed || configs_loading) return;
			LoadSamba();
			var store = samba;
			if (store == null || store.Folder == null ||
				(!manual && (!store.Automatic || String.IsNullOrEmpty(store.BaselineId)))) return;
			var path = sambaConfigPath;
			Func<bool> isCurrent = () => IsCurrentSamba(store, path);
			sambaBusy = true;
			sambaSelection.Reading = new CancellationTokenSource();
			if (manual) SetSambaStatus("Обмен с сетевой папкой…", "Syncing with the network folder…");
			else RefreshSambaControls();
			try {
				await ExchangeSettings(store, path, manual, sambaSelection, isCurrent, SetSambaStatus);
			} catch (Exception error) {
				if (isCurrent()) {
					if (sambaSelection.Reading != null && sambaSelection.Reading.IsCancellationRequested)
						SetSambaStatus("Чтение отменено.", "Read cancelled.");
					else ShowSambaError(error);
				}
			} finally {
				sambaBusy = false;
				sambaSelection.FinishRead();
				if (!IsDisposed) RefreshSambaControls();
			}
		}

		bool IsCurrentSamba(SambaSettingsStore store, string path) {
			return !IsDisposed && store == samba && String.Equals(Configs.filePath, path, StringComparison.OrdinalIgnoreCase);
		}
	}
}
