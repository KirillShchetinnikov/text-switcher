using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Forms = System.Windows.Forms;

namespace Mahou {
	public partial class MahouUI {
		readonly SettingsPage tab_drive = new SettingsPage("Google Диск", "Google Drive");
		readonly SettingsButton driveConnect = new SettingsButton();
		readonly SettingsButton driveSync = new SettingsButton();
		readonly SettingsButton driveDisconnect = new SettingsButton();
		readonly SettingsToggle driveAutomatic = new SettingsToggle();
		readonly SyncSelection driveSelection = new SyncSelection();
		readonly TextBlock driveStatus = new TextBlock { TextWrapping = TextWrapping.Wrap };
		GoogleDriveSync drive;
		Forms.Timer driveTimer;
		CancellationTokenSource driveSignIn;
		string driveConfigPath;
		string driveStatusRu, driveStatusEn;
		bool driveBusy, driveUpdatingControls, driveAuthRequired;

		void BuildGoogleDriveCard() {
			AutomationProperties.SetLiveSetting(driveStatus, AutomationLiveSetting.Polite);
			driveSelection.Versions.SelectionChanged += (_, __) => {
				if (!driveUpdatingControls) RefreshGoogleDriveControls();
			};
			driveConnect.Click += async (_, __) => {
				if (driveSignIn != null) driveSignIn.Cancel();
				else await ConnectGoogleDrive();
			};
			driveDisconnect.Click += (_, __) => DisconnectGoogleDrive();
			driveSync.Click += async (_, __) => await RunGoogleDriveSync(true);
			driveAutomatic.Checked += (_, __) => ChangeGoogleDriveAutomatic();
			driveAutomatic.Unchecked += (_, __) => ChangeGoogleDriveAutomatic();
			tab_drive.AddCard("Синхронизация настроек", "Settings sync", driveSelection.Connection, driveStatus, driveAutomatic, driveSelection.Versions,
				Row(driveConnect, driveSync, driveDisconnect));
			RefreshGoogleDriveControls();
		}

		internal void InitializeSettingsSync() {
			driveTimer = new Forms.Timer { Interval = 1000 };
			driveTimer.Tick += async (_, __) => {
				driveTimer.Interval = 90000;
				await Task.WhenAll(RunGoogleDriveSync(false), RunSambaSync(false));
			};
			Disposed += (_, __) => {
				driveTimer.Dispose();
				driveSelection.CancelRead();
				sambaSelection.CancelRead();
				if (driveSignIn != null) driveSignIn.Cancel();
			};
			LoadGoogleDrive();
			LoadSamba();
			driveTimer.Start();
		}

		void ScheduleSettingsSync(bool profileSaved = false) {
			if (driveTimer == null || IsDisposed) return;
			LoadGoogleDrive();
			LoadSamba();
			if (profileSaved && drive != null) drive.Proxy = GetUpdateProxy();
			if ((drive != null && drive.Current != null && drive.Current.Automatic) || (samba != null && samba.Automatic))
				driveTimer.Interval = 1000;
		}

		void LoadGoogleDrive() {
			if (String.Equals(driveConfigPath, Configs.filePath, StringComparison.OrdinalIgnoreCase) && drive != null) return;
			driveConfigPath = Configs.filePath;
			drive = null;
			driveSelection.CancelRead();
			driveSelection.Clear();
			driveAuthRequired = false;
			try {
				drive = new GoogleDriveSync(driveConfigPath, MMain.IsDevelopment, GetUpdateProxy());
				if (drive.SessionInvalid) ShowGoogleDriveError(new GoogleDriveSync.AuthorizationRequired());
				else SetDriveStatus(null, null);
			} catch (Exception error) {
				ShowGoogleDriveError(error);
			}
		}

		void RefreshGoogleDriveControls() {
			var connected = drive != null && drive.Current != null;
			var resolving = driveSelection.Heads != null;
			driveSelection.Describe(connected, driveAuthRequired, connected ? drive.Current.LastSyncUtcTicks : 0, MMain.Lang == Languages.Russian);
			driveUpdatingControls = true;
			try {
				driveConnect.Text = driveSignIn != null ? SyncText("Отменить вход", "Cancel sign-in") :
					connected ? SyncText("Переподключить", "Reconnect") : SyncText("Подключить", "Connect");
				driveConnect.Visibility = !connected || driveAuthRequired || driveSignIn != null ? Visibility.Visible : Visibility.Collapsed;
				driveConnect.IsEnabled = driveSignIn != null || !driveBusy;
				driveDisconnect.Text = SyncText("Отключить", "Disconnect");
				driveDisconnect.Visibility = connected ? Visibility.Visible : Visibility.Collapsed;
				driveDisconnect.IsEnabled = !driveBusy;
				driveSync.Text = driveSelection.Reading != null ? SyncText("Отменить чтение", "Cancel read") :
					resolving ? SyncText("Применить выбранную версию", "Use selected version") :
					SyncText("Синхронизировать сейчас", "Sync now");
				driveSync.IsEnabled = driveSelection.CanCancel || connected && !driveAuthRequired && !driveBusy && !profileTransferBusy &&
					(!resolving || driveSelection.Versions.SelectedItem != null);
				driveAutomatic.Text = SyncText("Автоматическая синхронизация", "Automatic sync");
				driveAutomatic.IsOn = connected && drive.Current.Automatic;
				driveAutomatic.IsEnabled = connected && !driveAuthRequired && !driveBusy;
				driveAutomatic.Visibility = connected ? Visibility.Visible : Visibility.Collapsed;
				driveSelection.Versions.Visibility = resolving ? Visibility.Visible : Visibility.Collapsed;
				driveSelection.Versions.IsEnabled = !driveBusy;
				AutomationProperties.SetName(driveSelection.Versions, SyncText("Версия настроек", "Settings version"));
				driveStatus.Text = driveStatusRu == null ?
					(connected ? SyncText("Синхронизируются сохранённые настройки текста и горячих клавиш.", "Sync includes saved text settings and shortcuts.") :
						SyncText("Для подключения выберите JSON-файл настольного OAuth-клиента Google.", "To connect, select the JSON file for a Google desktop OAuth client.")) :
					SyncText(driveStatusRu, driveStatusEn);
			} finally { driveUpdatingControls = false; }
		}

		void SetDriveStatus(string russian, string english) {
			driveStatusRu = russian;
			driveStatusEn = english;
			RefreshGoogleDriveControls();
			AnnounceTransferStatus(driveStatus);
		}

		void ShowGoogleDriveError(Exception error) {
			if (error is GoogleDriveSync.AuthorizationRequired) {
				driveAuthRequired = true;
				SetDriveStatus("Войдите в Google ещё раз, чтобы продолжить синхронизацию.",
					"Sign in to Google again to resume syncing.");
			} else if (error is OperationCanceledException) {
				SetDriveStatus("Вход в Google отменён.", "Google sign-in cancelled.");
			} else if (error is System.Net.WebException) {
				SetDriveStatus("Google Диск недоступен. Проверьте подключение и доступ к Drive API.",
					"Google Drive is unavailable. Check your connection and Drive API access.");
			} else if (error is InvalidDataException || error is ArgumentException || error is InvalidOperationException) {
				SetDriveStatus("Не удалось прочитать данные синхронизации.", "Could not read the sync data.");
			} else {
				SetDriveStatus("Не удалось сохранить или загрузить данные синхронизации.",
					"Could not save or load the sync data.");
			}
		}

		async Task ConnectGoogleDrive() {
			if (driveBusy) return;
			LoadGoogleDrive();
			var client = drive;
			if (client == null) return;
			string clientFile = null;
			driveBusy = true;
			if (client.Current == null) {
				try {
					using (var picker = new Forms.OpenFileDialog {
						Title = SyncText("Выберите настройки OAuth-клиента Google", "Select Google OAuth client credentials"),
						Filter = "JSON (*.json)|*.json", CheckFileExists = true, RestoreDirectory = true
					}) {
						if (picker.ShowDialog(SettingsOwner) != Forms.DialogResult.OK) return;
						clientFile = picker.FileName;
					}
				} finally {
					driveBusy = false;
				}
			}
			driveBusy = true;
			using (var signIn = new CancellationTokenSource(TimeSpan.FromMinutes(3))) {
				driveSignIn = signIn;
				SetDriveStatus("Подтвердите вход в браузере.", "Complete sign-in in your browser.");
				try {
					await Task.Run(() => client.Connect(clientFile, signIn.Token));
					if (drive == client && !IsDisposed) {
						driveAuthRequired = false;
						driveSelection.Clear();
						SetDriveStatus("Подключено. Нажмите «Синхронизировать сейчас» для первого обмена.",
							"Connected. Select Sync now to start syncing.");
					}
				} catch (Exception error) {
					if (drive == client && !IsDisposed) {
						if (error is InvalidDataException || error is ArgumentException)
							SetDriveStatus("Выберите JSON-файл OAuth-клиента типа «Приложение для ПК».",
								"Select the JSON file for an OAuth client of type Desktop app.");
						else ShowGoogleDriveError(error);
					}
				} finally {
					driveSignIn = null;
					driveBusy = false;
					if (!IsDisposed) RefreshGoogleDriveControls();
				}
			}
		}

		void DisconnectGoogleDrive() {
			if (driveBusy || drive == null) return;
			try {
				drive.Disconnect();
				driveSelection.Clear();
				driveAuthRequired = false;
				SetDriveStatus("Google Диск отключён на этом ПК.", "Google Drive disconnected on this PC.");
			} catch (Exception error) { ShowGoogleDriveError(error); }
		}

		void ChangeGoogleDriveAutomatic() {
			if (driveUpdatingControls || driveBusy || drive == null || drive.Current == null) return;
			try {
				drive.SetAutomatic(driveAutomatic.IsOn);
				ScheduleSettingsSync();
			} catch (Exception error) { ShowGoogleDriveError(error); }
		}

		async Task RunGoogleDriveSync(bool manual) {
			if (manual && driveSelection.CanCancel) {
				driveSelection.CancelRead();
				SetDriveStatus("Отмена чтения…", "Cancelling read…");
				return;
			}
			if (driveBusy || profileTransferBusy || IsDisposed || configs_loading) return;
			LoadGoogleDrive();
			var client = drive;
			if (client == null || client.Current == null || driveAuthRequired ||
				(!manual && (!client.Current.Automatic || String.IsNullOrEmpty(client.BaselineId)))) return;
			var path = driveConfigPath;
			Func<bool> isCurrent = () => !IsDisposed && drive == client &&
				String.Equals(Configs.filePath, path, StringComparison.OrdinalIgnoreCase);
			driveBusy = true;
			driveSelection.Reading = new CancellationTokenSource();
			if (manual) SetDriveStatus("Обмен с Google Диском…", "Syncing with Google Drive…");
			else RefreshGoogleDriveControls();
			try {
				await ExchangeSettings(client, path, manual, driveSelection, isCurrent, SetDriveStatus);
			} catch (Exception error) {
				if (isCurrent()) {
					if (driveSelection.Reading != null && driveSelection.Reading.IsCancellationRequested)
						SetDriveStatus("Чтение отменено.", "Read cancelled.");
					else ShowGoogleDriveError(error);
				}
			} finally {
				driveBusy = false;
				driveSelection.FinishRead();
				if (!IsDisposed) RefreshGoogleDriveControls();
			}
		}

	}
}
