using System;
using System.Windows;
using System.Windows.Controls;
using Forms = System.Windows.Forms;

namespace Mahou {
	public partial class MahouUI {
		const string SleepSection = "Sleep";
		readonly SettingsPage tab_sleep = new SettingsPage("Предотвращение сна", "Keep awake");
		readonly TextBlock sleepModeLabel = new TextBlock();
		readonly ComboBox sleepMode = new ComboBox();
		readonly ComboBoxItem[] sleepModes = {
			new ComboBoxItem { Tag = KeepAwakeMode.UntilDisabled },
			new ComboBoxItem { Tag = KeepAwakeMode.Minutes30 },
			new ComboBoxItem { Tag = KeepAwakeMode.Hour1 },
			new ComboBoxItem { Tag = KeepAwakeMode.Hours2 },
			new ComboBoxItem { Tag = KeepAwakeMode.WhileProgramRuns }
		};
		readonly SettingsToggle keepSleepDisplayOn = new SettingsToggle();
		readonly SettingsToggle keepAwakeOnStartup = new SettingsToggle();
		readonly StackPanel sleepProgramFields = new StackPanel();
		readonly TextBlock sleepProgramLabel = new TextBlock();
		readonly TextBox sleepProgram = new TextBox { IsReadOnly = true };
		readonly SettingsButton pickSleepProcess = new SettingsButton();
		readonly SettingsButton pickSleepExecutable = new SettingsButton();
		readonly SettingsButton toggleSleep = new SettingsButton();
		readonly TextBlock sleepStatus = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 3) };
		KeepAwake keepAwake;

		bool SleepInRussian { get { return MMain.Lang == Languages.Russian; } }
		KeepAwakeMode SelectedSleepMode {
			get {
				var item = sleepMode.SelectedItem as ComboBoxItem;
				return item == null ? KeepAwakeMode.UntilDisabled : (KeepAwakeMode)item.Tag;
			}
		}

		void InitializeSleepSettings() {
			keepAwake = new KeepAwake();
			keepAwake.Changed += RefreshSleepStatus;
			keepAwake.RequestFailed += () => ShowSleepNotice(SleepInRussian
				? "Не удалось включить предотвращение сна в Windows." : "Windows could not enable keep awake.");
			Disposed += (_, __) => keepAwake.Dispose();
			SettingsControls.AddItems(sleepMode, sleepModes);
			sleepMode.SelectionChanged += (_, __) => sleepProgramFields.Visibility =
				SelectedSleepMode == KeepAwakeMode.WhileProgramRuns ? Visibility.Visible : Visibility.Collapsed;
			sleepMode.SelectedIndex = 0;
			pickSleepProcess.Click += (_, __) => SetSleepProgram(PickRunningExecutable());
			pickSleepExecutable.Click += (_, __) => SetSleepProgram(PickExecutable());
			toggleSleep.Click += (_, __) => ToggleSleepPrevention(fromSettings: true);
		}

		void BuildSleepSettings() {
			sleepProgramFields.Children.Add(Field(sleepProgramLabel, sleepProgram, true));
			sleepProgramFields.Children.Add(Row(pickSleepProcess, pickSleepExecutable));
			tab_sleep.AddCard("Сейчас", "Current status", sleepStatus, Row(toggleSleep));
			tab_sleep.AddCard("Параметры", "Options", Field(sleepModeLabel, sleepMode, true), sleepProgramFields,
				keepSleepDisplayOn, keepAwakeOnStartup);
		}

		void SetSleepProgram(string executable) {
			var name = ProgramExclusions.GetProcessName(executable);
			if (name != null) sleepProgram.Text = name + ".exe";
		}

		void LoadSleepSettings() {
			var config = MMain.MyConfs;
			KeepAwakeMode mode;
			if (!Enum.TryParse(config.Read(SleepSection, "Mode"), out mode) || !Enum.IsDefined(typeof(KeepAwakeMode), mode))
				mode = KeepAwakeMode.UntilDisabled;
			foreach (var item in sleepModes) {
				if ((KeepAwakeMode)item.Tag == mode) sleepMode.SelectedItem = item;
			}
			sleepProgram.Text = "";
			SetSleepProgram(config.Read(SleepSection, "Program"));
			bool displayOn;
			keepSleepDisplayOn.IsOn = Boolean.TryParse(config.Read(SleepSection, "KeepDisplayOn"), out displayOn) && displayOn;
			bool onStartup;
			keepAwakeOnStartup.IsOn = Boolean.TryParse(config.Read(SleepSection, "EnableOnStartup"), out onStartup) && onStartup;
			ApplySleepSettings();
		}

		void ApplySleepSettings() {
			keepAwake.Configure(SelectedSleepMode, sleepProgram.Text, keepSleepDisplayOn.IsOn, SleepInRussian
				? "Text Switcher — предотвращение сна включено пользователем" : "Text Switcher — keep awake enabled by the user");
		}

		void SaveSleepSettings() {
			var config = MMain.MyConfs;
			config.Write(SleepSection, "Mode", SelectedSleepMode.ToString());
			config.Write(SleepSection, "Program", sleepProgram.Text);
			config.Write(SleepSection, "KeepDisplayOn", keepSleepDisplayOn.IsOn.ToString());
			config.Write(SleepSection, "EnableOnStartup", keepAwakeOnStartup.IsOn.ToString());
		}

		void TranslateSleepSettings(bool russian) {
			sleepModeLabel.Text = russian ? "Как долго предотвращать сон" : "How long to stay awake";
			sleepModes[0].Content = russian ? "До ручного выключения" : "Until I turn it off";
			sleepModes[1].Content = russian ? "30 минут" : "30 minutes";
			sleepModes[2].Content = russian ? "1 час" : "1 hour";
			sleepModes[3].Content = russian ? "2 часа" : "2 hours";
			sleepModes[4].Content = russian ? "Пока запущена программа" : "While a program is running";
			sleepProgramLabel.Text = russian ? "Программа" : "Program";
			pickSleepProcess.Text = russian ? "Из запущенных" : "From running programs";
			pickSleepExecutable.Text = russian ? "Выбрать файл .exe" : "Choose an .exe file";
			keepSleepDisplayOn.Text = russian ? "Оставлять экран включённым" : "Keep the screen on";
			keepAwakeOnStartup.Text = russian ? "Включать предотвращение сна при запуске Text Switcher" : "Enable keep awake when Text Switcher starts";
			RefreshSleepStatus();
		}

		void RefreshSleepStatus() {
			bool ru = SleepInRussian;
			string action = keepAwake.Enabled
				? (ru ? "Разрешить переход в спящий режим" : "Turn keep awake off")
				: (ru ? "Предотвращать переход в спящий режим" : "Turn keep awake on");
			toggleSleep.Text = keepAwake.Enabled ? (ru ? "Выключить" : "Turn off") : (ru ? "Включить" : "Turn on");
			if (icon != null) icon.SetKeepAwake(keepAwake.Enabled, action);
			if (!keepAwake.Enabled) {
				sleepStatus.Text = ru ? "Предотвращение сна выключено" : "Keep awake is off";
			} else if (!keepAwake.Holding) {
				sleepStatus.Text = String.Format(ru ? "Ожидание запуска {0}" : "Waiting for {0} to start", keepAwake.ExecutableName);
			} else if (keepAwake.EndsAt.HasValue) {
				sleepStatus.Text = String.Format(ru ? "Переход в спящий режим заблокирован до {0:g}" : "Keeping awake until {0:g}",
					keepAwake.EndsAt.Value.ToLocalTime());
			} else {
				sleepStatus.Text = ru ? "Переход в спящий режим заблокирован" : "Keep awake is on";
			}
		}

		bool ValidateSleepProgram() {
			if (SelectedSleepMode != KeepAwakeMode.WhileProgramRuns || !String.IsNullOrEmpty(sleepProgram.Text)) return true;
			SelectSettingsPage(tab_sleep);
			ShowSleepNotice(SleepInRussian ? "Выберите программу." : "Choose a program.");
			pickSleepProcess.Focus();
			return false;
		}

		void ToggleSleepPrevention(bool fromSettings = false) {
			if (keepAwake.Enabled) {
				keepAwake.Stop();
				return;
			}
			if (fromSettings) {
				if (!ValidateSleepProgram()) return;
				SaveSleepSettings();
				MMain.MyConfs.WriteToDisk();
				ApplySleepSettings();
			}
			StartSleepPrevention();
		}

		void StartSleepPrevention() {
			if (keepAwake.CanEnable) keepAwake.Start();
			else ShowSleepNotice(SleepInRussian
				? "Выберите программу в разделе «Предотвращение сна» и нажмите «Применить»."
				: "Choose a program in Keep awake and click Apply.");
		}

		void ShowSleepNotice(string message) {
			if (SettingsVisible && CurrentSettingsPage == tab_sleep)
				System.Windows.MessageBox.Show(settingsWindow, message, tab_sleep.Text, MessageBoxButton.OK, MessageBoxImage.Warning);
			else icon.trIcon.ShowBalloonTip(5000, tab_sleep.Text, message, Forms.ToolTipIcon.Warning);
		}
	}
}
