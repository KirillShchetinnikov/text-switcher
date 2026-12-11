using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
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
		readonly ComboBox driveVersions = new ComboBox();
		readonly TextBlock driveStatus = new TextBlock { TextWrapping = TextWrapping.Wrap };
		GoogleDriveSync drive;
		Forms.Timer driveTimer;
		CancellationTokenSource driveSignIn;
		string driveConfigPath;
		GoogleDriveSync.Revision[] driveHeads;
		string driveStatusRu, driveStatusEn;
		bool driveBusy, driveUpdatingControls, driveAuthRequired;

		sealed class DriveChoice {
			internal GoogleDriveSync.Revision Revision;
			internal string Label;
			public override string ToString() { return Label; }
		}

		string DriveText(string russian, string english) {
			return MMain.Lang == Languages.Russian ? russian : english;
		}

		void BuildGoogleDriveCard() {
			AutomationProperties.SetLiveSetting(driveStatus, AutomationLiveSetting.Polite);
			driveVersions.SelectionChanged += (_, __) => {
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
			tab_drive.AddCard("Синхронизация настроек", "Settings sync", driveStatus, driveAutomatic, driveVersions,
				Row(driveConnect, driveSync, driveDisconnect));
			RefreshGoogleDriveControls();
		}

		internal void InitializeGoogleDriveSync() {
			driveTimer = new Forms.Timer { Interval = 1000 };
			driveTimer.Tick += async (_, __) => {
				driveTimer.Interval = 90000;
				await RunGoogleDriveSync(false);
			};
			Disposed += (_, __) => {
				driveTimer.Dispose();
				if (driveSignIn != null) driveSignIn.Cancel();
			};
			LoadGoogleDrive();
			driveTimer.Start();
		}

		void ScheduleGoogleDriveSync() {
			if (driveTimer == null || IsDisposed) return;
			LoadGoogleDrive();
			if (drive != null && drive.Current != null && drive.Current.Automatic)
				driveTimer.Interval = 1000;
		}

		void LoadGoogleDrive() {
			if (String.Equals(driveConfigPath, Configs.filePath, StringComparison.OrdinalIgnoreCase) && drive != null) return;
			driveConfigPath = Configs.filePath;
			drive = null;
			driveHeads = null;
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
			var resolving = driveHeads != null;
			driveUpdatingControls = true;
			try {
				driveConnect.Text = driveSignIn != null ? DriveText("Отменить вход", "Cancel sign-in") :
					connected ? DriveText("Переподключить", "Reconnect") : DriveText("Подключить", "Connect");
				driveConnect.Visibility = !connected || driveAuthRequired || driveSignIn != null ? Visibility.Visible : Visibility.Collapsed;
				driveConnect.IsEnabled = driveSignIn != null || !driveBusy;
				driveDisconnect.Text = DriveText("Отключить", "Disconnect");
				driveDisconnect.Visibility = connected ? Visibility.Visible : Visibility.Collapsed;
				driveDisconnect.IsEnabled = !driveBusy;
				driveSync.Text = resolving ? DriveText("Применить выбранную версию", "Use selected version") :
					DriveText("Синхронизировать сейчас", "Sync now");
				driveSync.IsEnabled = connected && !driveAuthRequired && !driveBusy &&
					(!resolving || driveVersions.SelectedItem != null);
				driveAutomatic.Text = DriveText("Автоматическая синхронизация", "Automatic sync");
				driveAutomatic.IsOn = connected && drive.Current.Automatic;
				driveAutomatic.IsEnabled = connected && !driveAuthRequired && !driveBusy;
				driveAutomatic.Visibility = connected ? Visibility.Visible : Visibility.Collapsed;
				driveVersions.Visibility = resolving ? Visibility.Visible : Visibility.Collapsed;
				AutomationProperties.SetName(driveVersions, DriveText("Версия настроек", "Settings version"));
				driveStatus.Text = driveStatusRu == null ?
					(connected ? DriveText("Google Диск подключён.", "Google Drive connected.") :
						DriveText("Для подключения выберите JSON-файл настольного OAuth-клиента Google.", "To connect, select the JSON file for a Google desktop OAuth client.")) :
					DriveText(driveStatusRu, driveStatusEn);
			} finally { driveUpdatingControls = false; }
		}

		void SetDriveStatus(string russian, string english) {
			driveStatusRu = russian;
			driveStatusEn = english;
			RefreshGoogleDriveControls();
			var automation = System.Windows.Automation.Peers.UIElementAutomationPeer.FromElement(driveStatus);
			if (automation != null) automation.RaiseAutomationEvent(System.Windows.Automation.Peers.AutomationEvents.LiveRegionChanged);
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
						Title = DriveText("Выберите настройки OAuth-клиента Google", "Select Google OAuth client credentials"),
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
						driveHeads = null;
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
				driveHeads = null;
				driveAuthRequired = false;
				SetDriveStatus("Google Диск отключён на этом ПК.", "Google Drive disconnected on this PC.");
			} catch (Exception error) { ShowGoogleDriveError(error); }
		}

		void ChangeGoogleDriveAutomatic() {
			if (driveUpdatingControls || driveBusy || drive == null || drive.Current == null) return;
			try {
				drive.SetAutomatic(driveAutomatic.IsOn);
				ScheduleGoogleDriveSync();
			} catch (Exception error) { ShowGoogleDriveError(error); }
		}

		async Task RunGoogleDriveSync(bool manual) {
			if (driveBusy || IsDisposed || configs_loading) return;
			LoadGoogleDrive();
			var client = drive;
			if (client == null || client.Current == null || driveAuthRequired ||
				(!manual && (!client.Current.Automatic || String.IsNullOrEmpty(client.Current.BaselineId)))) return;
			var path = driveConfigPath;
			var choice = manual ? driveVersions.SelectedItem as DriveChoice : null;
			if (driveHeads == null) choice = null;
			var expected = driveHeads;
			driveBusy = true;
			if (manual) SetDriveStatus("Обмен с Google Диском…", "Syncing with Google Drive…");
			else RefreshGoogleDriveControls();
			try {
				var revisions = await Task.Run(() => client.ListRevisions());
				if (!DriveProfileIsCurrent(client, path)) return;
				var heads = GoogleDriveSync.Heads(revisions);
				var baseline = client.Current.BaselineId;
				var local = GoogleDriveProfile.Capture(MMain.MyConfs._INI);
				var hash = GoogleDriveSync.Hash(local);

				if (heads.Length == 0) {
					driveHeads = null;
					driveVersions.ItemsSource = null;
					if (!manual || !ConfirmDrivePublish()) {
						SetDriveStatus("Облачной копии нет. Нажмите «Синхронизировать сейчас», чтобы создать её.",
							"No cloud copy. Select Sync now to create one.");
						return;
					}
					if (!DriveProfileIsCurrent(client, path) || local != GoogleDriveProfile.Capture(MMain.MyConfs._INI))
						return;
				} else if (heads.Length == 1 && heads[0].id == baseline) {
					if (hash == client.Current.BaselineHash) {
						SetDriveSynchronized();
						return;
					}
				} else {
					bool automaticDownload = heads.Length == 1 && hash == client.Current.BaselineHash &&
						GoogleDriveSync.DescendsFrom(heads[0], baseline, revisions);
					var selected = choice != null && SameDriveHeads(heads, expected) ? choice : null;
					if (automaticDownload && !manual && SettingsVisible) {
						SetDriveStatus("Облачные настройки применятся после закрытия окна настроек.",
							"Cloud settings will be applied when you close Settings.");
						return;
					}
					if (!automaticDownload && selected == null) {
						if (heads.Length == 1) {
							var remote = await DownloadDriveProfile(client, heads[0]);
							if (!DriveProfileIsCurrent(client, path)) return;
							if (remote == GoogleDriveProfile.Capture(MMain.MyConfs._INI)) {
								client.SetBaseline(heads[0].id, GoogleDriveSync.Hash(remote));
								SetDriveSynchronized();
								return;
							}
						}
						ShowDriveChoices(heads, String.IsNullOrEmpty(baseline));
						return;
					}
					var incoming = selected == null ? heads[0] : selected.Revision;
					if (incoming != null) {
						var remote = await DownloadDriveProfile(client, incoming);
						if (!DriveProfileIsCurrent(client, path)) return;
						if (local != GoogleDriveProfile.Capture(MMain.MyConfs._INI)) {
							ShowDriveChoices(heads, false);
							return;
						}
						if (remote != local) {
							if (SettingsVisible && (!manual || !ConfirmDriveDownload())) {
								SetDriveStatus("Облачные настройки ожидают применения.", "Cloud settings are ready to apply.");
								return;
							}
							if (!DriveProfileIsCurrent(client, path) || local != GoogleDriveProfile.Capture(MMain.MyConfs._INI))
								return;
							ApplyDriveProfile(client, path, remote);
						}
						local = remote;
						hash = GoogleDriveSync.Hash(remote);
						if (heads.Length == 1) {
							client.SetBaseline(incoming.id, hash);
							SetDriveSynchronized();
							return;
						}
					}
				}

				if (!DriveProfileIsCurrent(client, path)) return;
				var snapshot = local;
				var id = await Task.Run(() => client.Publish(snapshot, heads));
				if (DriveProfileIsCurrent(client, path)) {
					client.SetBaseline(id, hash);
					SetDriveSynchronized();
				}
			} catch (Exception error) {
				if (DriveProfileIsCurrent(client, path)) ShowGoogleDriveError(error);
			} finally {
				driveBusy = false;
				if (!IsDisposed) RefreshGoogleDriveControls();
			}
		}

		bool DriveProfileIsCurrent(GoogleDriveSync client, string path) {
			return !IsDisposed && drive == client && String.Equals(Configs.filePath, path, StringComparison.OrdinalIgnoreCase);
		}

		static Task<string> DownloadDriveProfile(GoogleDriveSync client, GoogleDriveSync.Revision revision) {
			return Task.Run(() => GoogleDriveProfile.Normalize(client.Download(revision)));
		}

		void ApplyDriveProfile(GoogleDriveSync client, string path, string snapshot) {
			var previous = File.ReadAllBytes(path);
			var updated = GoogleDriveProfile.Merge(File.ReadAllText(path), snapshot);
			GoogleDriveSync.WriteAtomic(Path.Combine(client.DirectoryPath, "previous.ini"), previous);
			GoogleDriveSync.WriteAtomic(path, Encoding.UTF8.GetBytes(updated));
			try {
				MMain.MyConfs.ReadFromDisk();
				LoadConfigs();
			} catch {
				GoogleDriveSync.WriteAtomic(path, previous);
				MMain.MyConfs.ReadFromDisk();
				LoadConfigs();
				throw;
			}
		}

		bool ConfirmDrivePublish() {
			return Forms.MessageBox.Show(SettingsOwner, DriveText("Создать облачную копию из сохранённых настроек этого ПК?",
				"Create a cloud copy from this PC's saved settings?"), Program.DisplayName,
				Forms.MessageBoxButtons.YesNo, Forms.MessageBoxIcon.Question, Forms.MessageBoxDefaultButton.Button2) == Forms.DialogResult.Yes;
		}

		bool ConfirmDriveDownload() {
			return Forms.MessageBox.Show(SettingsOwner, DriveText(
				"Применить облачную версию? Несохранённые изменения в окне настроек будут сброшены.",
				"Apply the cloud version? Unsaved edits in Settings will be discarded."), Program.DisplayName,
				Forms.MessageBoxButtons.YesNo, Forms.MessageBoxIcon.Question, Forms.MessageBoxDefaultButton.Button2) == Forms.DialogResult.Yes;
		}

		static bool SameDriveHeads(GoogleDriveSync.Revision[] current, GoogleDriveSync.Revision[] previous) {
			return previous != null && current.Select(item => item.id).SequenceEqual(previous.Select(item => item.id));
		}

		void ShowDriveChoices(GoogleDriveSync.Revision[] heads, bool firstSync) {
			if (!SameDriveHeads(heads, driveHeads)) {
				driveHeads = heads;
				var local = new DriveChoice { Label = DriveText("Настройки этого ПК", "Settings on this PC") };
				driveVersions.ItemsSource = new[] { local }.Concat(heads.Select((revision, index) => {
					DateTimeOffset time;
					var date = DateTimeOffset.TryParse(revision.modifiedTime, CultureInfo.InvariantCulture,
						DateTimeStyles.AssumeUniversal, out time) ? time.ToLocalTime().ToString("g") : "";
					return new DriveChoice { Revision = revision,
						Label = String.Format(DriveText("Облачная версия {0} · {1}", "Cloud version {0} · {1}"), index + 1, date) };
				})).ToArray();
			}
			if (firstSync)
				SetDriveStatus("Выберите настройки для первого обмена.", "Choose which settings to use for the first sync.");
			else SetDriveStatus("Настройки изменились на нескольких ПК. Выберите версию.",
				"Settings changed on multiple PCs. Choose a version to use.");
		}

		void SetDriveSynchronized() {
			driveHeads = null;
			driveVersions.ItemsSource = null;
			var time = DateTime.Now.ToString("g");
			SetDriveStatus("Синхронизировано " + time, "Synced " + time);
		}
	}
}
