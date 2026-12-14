using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using Forms = System.Windows.Forms;

namespace Mahou {
	public partial class MahouUI {
		bool profileTransferBusy;

		void SetProfileTransferBusy(bool busy) {
			profileTransferBusy = busy;
			if (IsDisposed) return;
			RefreshGoogleDriveControls();
			RefreshSambaControls();
			RefreshArchiveControls();
		}

		sealed class SyncSelection {
			internal readonly ComboBox Versions = new ComboBox();
			internal SettingsRevision[] Heads;
			internal readonly TextBlock Connection = SecondaryText();

			internal void Describe(bool connected, bool authRequired, long ticks, bool ru) {
				Connection.Text = !connected ? (ru ? "Не подключено" : "Disconnected") :
					authRequired ? (ru ? "Требуется повторный вход" : "Sign in again") :
					(ru ? "Подключено" : "Connected");
				if (connected && ticks > 0 && ticks <= DateTime.MaxValue.Ticks)
					Connection.Text += (ru ? "   ·   Последнее обновление " : "   ·   Last update ") +
						new DateTime(ticks, DateTimeKind.Utc).ToLocalTime().ToString("g");
			}

			internal void Clear() {
				Heads = null;
				Versions.ItemsSource = null;
			}
		}

		sealed class SyncChoice {
			internal SettingsRevision Revision;
			internal string Label;
			public override string ToString() { return Label; }
		}

		string SyncText(string russian, string english) {
			return MMain.Lang == Languages.Russian ? russian : english;
		}

		static void AnnounceTransferStatus(TextBlock status) {
			var automation = UIElementAutomationPeer.FromElement(status);
			if (automation != null) automation.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
		}

		async Task ExchangeSettings(SettingsSyncStore store, string path, bool manual, SyncSelection selection,
			Func<bool> isCurrent, Action<string, string> report) {
			var choice = manual && selection.Heads != null ? selection.Versions.SelectedItem as SyncChoice : null;
			var expected = selection.Heads;
			var revisions = await Task.Run(() => store.ListRevisions());
			if (!isCurrent()) return;

			var heads = SettingsRevision.Heads(revisions);
			var baseline = store.BaselineId;
			var local = PortableSettings.Capture(MMain.MyConfs._INI);
			var hash = ProfileFiles.Hash(local);
			if (heads.Length == 0) {
				selection.Clear();
				if (!manual || !ConfirmProfileTransfer("Создать общую копию из сохранённых настроек этого ПК?",
					"Create a shared copy from this PC's saved settings?")) {
					report("Общей копии пока нет. Нажмите «Синхронизировать сейчас», чтобы создать её.",
						"No shared copy yet. Select Sync now to create one.");
					return;
				}
				if (!isCurrent() || local != PortableSettings.Capture(MMain.MyConfs._INI)) return;
			} else if (heads.Length == 1 && heads[0].id == baseline) {
				if (hash == store.BaselineHash) {
					ReportSyncComplete(selection, report);
					return;
				}
			} else {
				bool canPull = heads.Length == 1 && hash == store.BaselineHash && heads[0].DescendsFrom(baseline, revisions);
				if (canPull && !manual && SettingsVisible) {
					report("Общие настройки применятся после закрытия окна настроек.",
						"Shared settings will be applied when you close Settings.");
					return;
				}
				var selected = choice != null && SameSyncHeads(heads, expected) ? choice : null;
				if (!canPull && selected == null) {
					if (heads.Length == 1) {
						var remote = await DownloadSettings(store, heads[0]);
						if (!isCurrent()) return;
						if (remote == PortableSettings.Capture(MMain.MyConfs._INI)) {
							store.SetBaseline(heads[0].id, ProfileFiles.Hash(remote));
							ReportSyncComplete(selection, report);
							return;
						}
					}
					ShowSyncChoices(selection, heads, report, String.IsNullOrEmpty(baseline));
					return;
				}
				var incoming = selected == null ? heads[0] : selected.Revision;
				if (incoming != null) {
					var remote = await DownloadSettings(store, incoming);
					if (!isCurrent()) return;
					if (local != PortableSettings.Capture(MMain.MyConfs._INI)) {
						ShowSyncChoices(selection, heads, report, false);
						return;
					}
					if (remote != local) {
						if (SettingsVisible && (!manual || !ConfirmProfileTransfer(
							"Применить общую версию? Несохранённые изменения в окне настроек будут сброшены.",
							"Apply the shared version? Unsaved edits in Settings will be discarded."))) {
							report("Общие настройки ожидают применения.", "Shared settings are ready to apply.");
							return;
						}
						if (!isCurrent() || local != PortableSettings.Capture(MMain.MyConfs._INI)) return;
						ApplySettingsSnapshot(store.BackupDirectory, path, remote);
					}
					local = remote;
					hash = ProfileFiles.Hash(remote);
					if (heads.Length == 1) {
						store.SetBaseline(incoming.id, hash);
						ReportSyncComplete(selection, report);
						return;
					}
				}
			}

			if (!isCurrent()) return;
			var id = await Task.Run(() => store.Publish(local, heads));
			if (isCurrent()) {
				store.SetBaseline(id, hash);
				ReportSyncComplete(selection, report);
			}
		}

		static Task<string> DownloadSettings(SettingsSyncStore store, SettingsRevision revision) {
			return Task.Run(() => PortableSettings.Normalize(store.Download(revision)));
		}

		void ApplySettingsSnapshot(string backupDirectory, string path, string snapshot) {
			var previous = File.ReadAllBytes(path);
			var updated = PortableSettings.Merge(File.ReadAllText(path), snapshot);
			Directory.CreateDirectory(backupDirectory);
			ProfileFiles.WriteAtomic(Path.Combine(backupDirectory, "previous.ini"), previous);
			ProfileFiles.WriteAtomic(path, Encoding.UTF8.GetBytes(updated));
			try {
				ReloadTransferredSettings();
			} catch {
				ProfileFiles.WriteAtomic(path, previous);
				ReloadTransferredSettings();
				throw;
			}
		}

		void ReloadTransferredSettings() {
			MMain.MyConfs = new Configs();
			LoadConfigs();
			if (drive != null) drive.Proxy = GetUpdateProxy();
			ScheduleAutomaticBackup();
		}

		bool ConfirmProfileTransfer(string russian, string english) {
			return Forms.MessageBox.Show(SettingsOwner, SyncText(russian, english), Program.DisplayName,
				Forms.MessageBoxButtons.YesNo, Forms.MessageBoxIcon.Question, Forms.MessageBoxDefaultButton.Button2) == Forms.DialogResult.Yes;
		}

		static bool SameSyncHeads(SettingsRevision[] current, SettingsRevision[] previous) {
			return previous != null && current.Select(item => item.id).SequenceEqual(previous.Select(item => item.id));
		}

		void ShowSyncChoices(SyncSelection selection, SettingsRevision[] heads, Action<string, string> report, bool firstSync) {
			if (!SameSyncHeads(heads, selection.Heads)) {
				selection.Heads = heads;
				var local = new SyncChoice { Label = SyncText("Настройки этого ПК", "Settings on this PC") };
				selection.Versions.ItemsSource = new[] { local }.Concat(heads.Select((revision, index) => {
					DateTimeOffset time;
					var date = DateTimeOffset.TryParse(revision.modifiedTime, CultureInfo.InvariantCulture,
						DateTimeStyles.AssumeUniversal, out time) ? time.ToLocalTime().ToString("g") : "";
					return new SyncChoice { Revision = revision,
						Label = String.Format(SyncText("Общая версия {0} · {1}", "Shared version {0} · {1}"), index + 1, date) };
				})).ToArray();
			}
			if (firstSync)
				report("Выберите настройки для первого обмена.", "Choose which settings to use for the first sync.");
			else report("Настройки изменились на нескольких ПК. Выберите версию.",
				"Settings changed on multiple PCs. Choose a version to use.");
		}

		static void ReportSyncComplete(SyncSelection selection, Action<string, string> report) {
			selection.Clear();
			var time = DateTime.Now.ToString("g");
			report("Последняя успешная синхронизация " + time, "Last successful sync " + time);
		}
	}
}
