using System;
using System.Reflection;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Forms.Integration;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using WpfWindow = System.Windows.Window;

namespace Mahou {
	public partial class MahouUI {
		WpfWindow settingsWindow;
		SettingsSection[] settingsNavigation;
		ListBox settingsSections;
		ListBox settingsSubsections;
		ContentControl settingsPageHost;
		TextBlock settingsHeading;
		TextBlock sectionTitle;
		TextBlock[] sectionLabels;
		TextBlock[] shortcutBadges;
		bool disposingSettingsWindow;
		bool capturingSnippetExpansion;
		internal IntPtr SettingsHandle { get; private set; }

		sealed class SettingsSection {
			internal readonly string Russian;
			internal readonly string English;
			internal readonly string Glyph;
			internal readonly SettingsPage[] Pages;
			internal SettingsPage SelectedPage;

			internal SettingsSection(string russian, string english, string glyph, params SettingsPage[] pages) {
				Russian = russian;
				English = english;
				Glyph = glyph;
				Pages = pages;
				SelectedPage = pages[0];
			}

			internal string Title(bool russian) {
				return russian ? Russian : English;
			}
		}

		void BuildSettingsWindow() {
			var workArea = SystemParameters.WorkArea;
			settingsWindow = new WpfWindow {
				Title = Text, FontFamily = new FontFamily("Segoe UI"), FontSize = 13,
				Icon = Imaging.CreateBitmapSourceFromHIcon(TrayIcon.WindowImage.Handle, Int32Rect.Empty,
					System.Windows.Media.Imaging.BitmapSizeOptions.FromEmptyOptions()),
				Width = Math.Min(1080, workArea.Width), Height = Math.Min(700, workArea.Height),
				MinWidth = Math.Min(720, workArea.Width), MinHeight = Math.Min(410, workArea.Height),
				UseLayoutRounding = true, SnapsToDevicePixels = true, WindowStartupLocation = WindowStartupLocation.CenterScreen
			};
			string assembly = Assembly.GetExecutingAssembly().GetName().Name;
			settingsWindow.Resources.MergedDictionaries.Add(new ResourceDictionary {
				Source = new Uri("/" + assembly + ";component/SettingsStyles.xaml", UriKind.Relative)
			});
			settingsWindow.SetResourceReference(Control.BackgroundProperty, "Canvas");
			settingsWindow.SetResourceReference(Control.ForegroundProperty, "Text");
			settingsWindow.SourceInitialized += (_, __) => {
				SettingsHandle = new WindowInteropHelper(settingsWindow).Handle;
				ApplySettingsTitleBar();
			};
			settingsWindow.Activated += MahouUIActivated;
			settingsWindow.Deactivated += MahouUIDeactivate;
			settingsWindow.Closing += (_, e) => {
				if (disposingSettingsWindow) return;
				e.Cancel = true;
				settingsWindow.Dispatcher.BeginInvoke(new Action(() => {
					if (SettingsVisible) Btn_CancelClick(settingsWindow, EventArgs.Empty);
				}));
			};
			ElementHost.EnableModelessKeyboardInterop(settingsWindow);
			SystemParameters.StaticPropertyChanged += SettingsSystemThemeChanged;
			Disposed += (_, __) => {
				SystemParameters.StaticPropertyChanged -= SettingsSystemThemeChanged;
				disposingSettingsWindow = true;
				settingsWindow.Close();
				SettingsHandle = IntPtr.Zero;
			};

			settingsNavigation = new[] {
				new SettingsSection("Раскладки и клавиши", "Layouts and keys", "\uE765", tab_layouts, tab_hotkeys),
				new SettingsSection("Обработка текста", "Text tools", "\uE8AC",
					tab_manual, tab_autoswitch, tab_snippets, tab_translator),
				new SettingsSection("Настройки для программ", "App settings", "\uE7F4", tab_excluded, tab_persistent),
				new SettingsSection("Индикаторы и звуки", "Indicators and sounds", "\uE767", tab_indicators, tab_tray, tab_sounds),
				new SettingsSection("Предотвращение сна", "Keep awake", "\uE708", tab_sleep),
				new SettingsSection("Общие настройки", "General settings", "\uE713", tab_general, tab_updates),
				new SettingsSection("Синхронизация и копии", "Sync and backups", "\uE895", tab_drive, tab_samba, tab_backup, tab_pixeldrain)
			};
			BuildSettingsContent();

			var layout = new Grid();
			layout.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(248) });
			layout.ColumnDefinitions.Add(new ColumnDefinition());
			layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
			layout.RowDefinitions.Add(new RowDefinition());
			layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

			settingsSections = new ListBox {
				Margin = new Thickness(8, 4, 8, 12), BorderThickness = new Thickness(0),
				Background = Brushes.Transparent, ItemTemplate = null
			};
			sectionLabels = new TextBlock[settingsNavigation.Length];
			for (int index = 0; index < settingsNavigation.Length; index++) {
				var glyph = new TextBlock { Text = settingsNavigation[index].Glyph, FontSize = 15,
					FontFamily = new FontFamily("Segoe MDL2 Assets"), VerticalAlignment = VerticalAlignment.Center,
					Margin = new Thickness(0, 0, 10, 0) };
				DockPanel.SetDock(glyph, System.Windows.Controls.Dock.Left);
				var title = new TextBlock { TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
				sectionLabels[index] = title;
				var row = new DockPanel();
				row.Children.Add(glyph);
				row.Children.Add(title);
				settingsSections.Items.Add(new ListBoxItem { Content = row, MinHeight = 42 });
			}
			settingsHeading = new TextBlock { FontSize = 19, FontWeight = FontWeights.SemiBold,
				Margin = new Thickness(20, 20, 12, 8) };
			var navigation = new DockPanel();
			DockPanel.SetDock(settingsHeading, System.Windows.Controls.Dock.Top);
			navigation.Children.Add(settingsHeading);
			navigation.Children.Add(settingsSections);
			var sidebar = new Border { Child = navigation, BorderThickness = new Thickness(0, 0, 1, 0) };
			sidebar.SetResourceReference(Border.BackgroundProperty, "Sidebar");
			sidebar.SetResourceReference(Border.BorderBrushProperty, "Border");
			Grid.SetRowSpan(sidebar, 3);
			layout.Children.Add(sidebar);
			sectionTitle = new TextBlock { FontSize = 25, FontWeight = FontWeights.SemiBold,
				TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 5) };
			AutomationProperties.SetAutomationId(sectionTitle, "SettingsSectionTitle");
			settingsSubsections = new ListBox { ItemTemplate = null };
			settingsSubsections.SetResourceReference(FrameworkElement.StyleProperty, "SettingsSubsections");
			var heading = new StackPanel { Margin = new Thickness(20, 15, 20, 10) };
			heading.Children.Add(sectionTitle);
			heading.Children.Add(settingsSubsections);
			Grid.SetColumn(heading, 1);
			layout.Children.Add(heading);
			settingsPageHost = new ContentControl {
				Margin = new Thickness(20, 0, 10, 0), IsTabStop = false,
				HorizontalContentAlignment = HorizontalAlignment.Stretch, VerticalContentAlignment = VerticalAlignment.Stretch
			};
			Grid.SetColumn(settingsPageHost, 1);
			Grid.SetRow(settingsPageHost, 1);
			layout.Children.Add(settingsPageHost);

			var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
			btn_OK.SetResourceReference(FrameworkElement.StyleProperty, "SettingsPrimary");
			foreach (var button in new[] { btn_OK, btn_Cancel, btn_Apply }) {
				button.Margin = new Thickness(8, 0, 0, 0);
				actions.Children.Add(button);
			}
			var footerContent = new DockPanel();
			DockPanel.SetDock(actions, System.Windows.Controls.Dock.Right);
			footerContent.Children.Add(actions);
			footerContent.Children.Add(pendingNotice);
			var footer = new Border { Child = footerContent, Padding = new Thickness(16, 11, 20, 11),
				BorderThickness = new Thickness(0, 1, 0, 0) };
			footer.SetResourceReference(Border.BorderBrushProperty, "Border");
			Grid.SetColumn(footer, 1);
			Grid.SetRow(footer, 2);
			layout.Children.Add(footer);
			settingsWindow.Content = layout;

			settingsSections.SelectionChanged += (_, e) => {
				if (e.Source != settingsSections || settingsSections.SelectedIndex < 0) return;
				var section = settingsNavigation[settingsSections.SelectedIndex];
				sectionTitle.Text = section.Title(MMain.Lang == Languages.Russian);
				settingsSubsections.Visibility = section.Pages.Length > 1 ? Visibility.Visible : Visibility.Collapsed;
				settingsSubsections.Items.Clear();
				foreach (var page in section.Pages) {
					var item = new ListBoxItem { Tag = page, Content = page.Text };
					AutomationProperties.SetName(item, page.Text);
					settingsSubsections.Items.Add(item);
				}
				settingsSubsections.SelectedIndex = Array.IndexOf(section.Pages, section.SelectedPage);
			};
			settingsSubsections.SelectionChanged += (_, e) => {
				if (e.Source != settingsSubsections || settingsSubsections.SelectedIndex < 0) return;
				var section = settingsNavigation[settingsSections.SelectedIndex];
				var page = section.Pages[settingsSubsections.SelectedIndex];
				section.SelectedPage = page;
				if (CurrentSettingsPage == page) return;
				settingsPageHost.Content = page;
				if (settingsWindow.IsActive) MahouUIActivated(settingsWindow, EventArgs.Empty);
			};
			RefreshContentHeadings();
			settingsSections.SelectedIndex = 0;
			ApplySettingsColors();
			ObserveSettings();
		}

		SettingsPage CurrentSettingsPage {
			get { return settingsPageHost == null ? null : settingsPageHost.Content as SettingsPage; }
		}

		void SelectSettingsPage(SettingsPage page) {
			for (int index = 0; index < settingsNavigation.Length; index++) {
				var section = settingsNavigation[index];
				int pageIndex = Array.IndexOf(section.Pages, page);
				if (pageIndex < 0) continue;
				section.SelectedPage = page;
				settingsSections.SelectedIndex = index;
				settingsSubsections.SelectedIndex = pageIndex;
				settingsSections.ScrollIntoView(settingsSections.SelectedItem);
				return;
			}
		}

		void RefreshSettingsNavigation(bool russian) {
			if (settingsNavigation == null) return;
			settingsHeading.Text = russian ? "Настройки" : "Settings";
			AutomationProperties.SetName(settingsSections, russian ? "Разделы настроек" : "Settings sections");
			AutomationProperties.SetName(settingsSubsections, russian ? "Вкладки раздела" : "Section tabs");
			for (int index = 0; index < settingsNavigation.Length; index++) {
				var section = settingsNavigation[index];
				string title = section.Title(russian);
				sectionLabels[index].Text = title;
				AutomationProperties.SetName((ListBoxItem)settingsSections.Items[index], title);
				foreach (var page in section.Pages) page.Translate(russian);
			}
			foreach (ListBoxItem item in settingsSubsections.Items) {
				var page = (SettingsPage)item.Tag;
				item.Content = page.Text;
				AutomationProperties.SetName(item, page.Text);
			}
			if (settingsSections.SelectedIndex >= 0)
				sectionTitle.Text = settingsNavigation[settingsSections.SelectedIndex].Title(russian);
			RefreshGoogleDriveControls();
			RefreshSambaControls();
			RefreshPresentation();
			RefreshArchiveControls();
		}

		void SetShortcutNames(string[] names) {
			shortcutBadges = null;
			lsb_Hotkeys.Items.Clear();
			lsb_Hotkeys.ItemTemplate = null;
			shortcutBadges = new TextBlock[names.Length];
			for (int index = 0; index < names.Length; index++) {
				var badgeText = new TextBlock { VerticalAlignment = VerticalAlignment.Center };
				shortcutBadges[index] = badgeText;
				var badge = new Border { Child = badgeText, Padding = new Thickness(8, 2, 8, 2),
					Margin = new Thickness(10, 0, 0, 0), CornerRadius = new CornerRadius(5), BorderThickness = new Thickness(1) };
				badge.SetResourceReference(Border.BackgroundProperty, "Field");
				badge.SetResourceReference(Border.BorderBrushProperty, "Border");
				DockPanel.SetDock(badge, System.Windows.Controls.Dock.Right);
				var row = new DockPanel();
				row.Children.Add(badge);
				row.Children.Add(new TextBlock { Text = names[index], TextWrapping = TextWrapping.Wrap,
					VerticalAlignment = VerticalAlignment.Center });
				var item = new ListBoxItem { Content = row };
				AutomationProperties.SetName(item, names[index]);
				lsb_Hotkeys.Items.Add(item);
			}
			RefreshShortcutBadges();
		}

		void RefreshShortcutBadges() {
			if (shortcutBadges == null) return;
			for (int index = 0; index < shortcutBadges.Length; index++) {
				var badge = shortcutBadges[index];
				ReadHotkey(index, (enabled, twice, mods, key) => {
					mods = mods ?? "";
					string keys = HotkeyReadable(mods, (System.Windows.Forms.Keys)key, true, twice, false);
					if (mods.Contains("Win")) keys = keys.Length == 0 ? "Win" : "Win + " + keys;
					badge.Text = keys.Length == 0 ? "—" : keys;
					badge.SetResourceReference(TextElement.ForegroundProperty, enabled ? "Text" : "Muted");
					AutomationProperties.SetHelpText((ListBoxItem)lsb_Hotkeys.Items[index], badge.Text);
				});
			}
		}

		void SettingsSystemThemeChanged(object sender, System.ComponentModel.PropertyChangedEventArgs e) {
			if (e.PropertyName != "HighContrast") return;
			settingsWindow.Dispatcher.BeginInvoke(new Action(ApplySettingsColors));
		}

		void ApplySettingsColors() {
			if (settingsWindow == null || disposingSettingsWindow) return;
			var palette = new SettingsPalette(Hchk_DARK.IsOn);
			if (icon != null) icon.SetMenuTheme(palette);
			var colors = settingsWindow.Resources;
			colors["Canvas"] = SettingsControls.Brush(palette.Canvas);
			colors["Sidebar"] = SettingsControls.Brush(palette.Sidebar);
			colors["Surface"] = SettingsControls.Brush(palette.Surface);
			colors["Field"] = SettingsControls.Brush(palette.Field);
			colors["Text"] = SettingsControls.Brush(palette.Text);
			colors["Muted"] = SettingsControls.Brush(palette.Muted);
			colors["Border"] = SettingsControls.Brush(palette.Border);
			colors["Outline"] = SettingsControls.Brush(palette.Outline);
			colors["Accent"] = SettingsControls.Brush(palette.Accent);
			colors["OnAccent"] = SettingsControls.Brush(palette.OnAccent);
			colors["Selection"] = SettingsControls.Brush(palette.Selection);
			colors["Hover"] = SettingsControls.Brush(palette.Hover);
			colors["Pressed"] = SettingsControls.Brush(palette.Pressed);
			colors["Warning"] = SettingsControls.Brush(palette.Warning);
			colors["InteractionText"] = SettingsControls.Brush(palette.HighContrast ? palette.OnAccent : palette.Text);
			colors["Link"] = SettingsControls.Brush(palette.HighContrast ? System.Drawing.SystemColors.HotTrack : palette.Accent);
			colors["ScrollTrack"] = SettingsControls.Brush(palette.Canvas);
			ApplySettingsTitleBar();
		}

		void ApplySettingsTitleBar() {
			if (SettingsHandle == IntPtr.Zero) return;
			int dark = Hchk_DARK.IsOn && !SystemParameters.HighContrast ? 1 : 0;
			WinAPI.DwmSetWindowAttribute(SettingsHandle, WinAPI.DWMWA_USE_IMMERSIVE_DARK_MODE, ref dark, sizeof(int));
		}

		bool SettingsVisible { get { return settingsWindow != null && settingsWindow.IsVisible; } }

		void SetSettingsVisible(bool visible) {
			if (settingsWindow == null || disposingSettingsWindow || visible == SettingsVisible) return;
			Logging.Log(() => Program.DisplayName + " window visibility changed to [" + visible + "].");
			if (visible) {
				settingsWindow.Show();
				if (settingsWindow.WindowState == System.Windows.WindowState.Minimized)
					settingsWindow.WindowState = System.Windows.WindowState.Normal;
				settingsWindow.Activate();
				WinAPI.SetForegroundWindow(SettingsHandle);
			} else {
				settingsWindow.Hide();
				ScheduleSettingsSync();
			}
			if (MMain.mahou != null && ENABLED) KMHook.ClearModifiers();
			icon.CheckShHi(visible);
			Memory.Flush();
		}

		internal bool SettingsEditorHasFocus {
			get {
				var focused = System.Windows.Input.Keyboard.FocusedElement;
				return focused is TextBoxBase || focused is PasswordBox;
			}
		}

		string ReadSnippetExpansionKey() {
			string item = cbb_SnippetExpandKeys.Items.Count > 2 ? cbb_SnippetExpandKeys.Items[2] as string : null;
			return item != null && item.StartsWith("*[", StringComparison.Ordinal) && item.EndsWith("]", StringComparison.Ordinal)
				? item.Substring(2, item.Length - 3) : SnippetsExpKeyOther;
		}

		void Cbb_SnippetExpandKeysSelectedIndexChanged(object sender, SelectionChangedEventArgs e) {
			if (configs_loading || capturingSnippetExpansion || cbb_SnippetExpandKeys.SelectedIndex != 2) return;
			var previous = e.RemovedItems.Count > 0 ? e.RemovedItems[0] : null;
			cbb_SnippetExpandKeys.IsDropDownOpen = false;
			var shortcut = CaptureSnippetExpansionKey();
			configs_loading = true;
			try {
				if (shortcut != null) {
					cbb_SnippetExpandKeys.Items[2] = "*[" + shortcut + "]";
					cbb_SnippetExpandKeys.SelectedIndex = 2;
				} else {
					cbb_SnippetExpandKeys.SelectedItem = previous;
				}
			} finally {
				configs_loading = false;
			}
		}

		string CaptureSnippetExpansionKey() {
			bool ru = MMain.Lang == Languages.Russian;
			var dialog = new WpfWindow {
				Owner = settingsWindow, Title = MMain.Lang[Languages.Element.SnippetsExpandKey],
				Width = 390, SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.NoResize,
				WindowStartupLocation = WindowStartupLocation.CenterOwner, ShowInTaskbar = false,
				FontFamily = settingsWindow.FontFamily, FontSize = settingsWindow.FontSize
			};
			dialog.Resources.MergedDictionaries.Add(settingsWindow.Resources);
			dialog.SetResourceReference(Control.BackgroundProperty, "Canvas");
			dialog.SetResourceReference(Control.ForegroundProperty, "Text");
			var prompt = new TextBlock { Text = ru ? "Нажмите сочетание клавиш" : "Press a key combination",
				Margin = new Thickness(0, 0, 0, 10), TextWrapping = TextWrapping.Wrap };
			var chord = new TextBlock { Text = "—", FontSize = 17, TextWrapping = TextWrapping.Wrap, Focusable = true,
				Margin = new Thickness(0, 0, 0, 12) };
			var cancel = new Button { Content = btn_Cancel.Text, MinWidth = 98, HorizontalAlignment = HorizontalAlignment.Right };
			cancel.Click += (_, __) => dialog.DialogResult = false;
			var body = new StackPanel { Margin = new Thickness(16) };
			body.Children.Add(prompt);
			body.Children.Add(chord);
			body.Children.Add(cancel);
			dialog.Content = body;
			dialog.Loaded += (_, __) => chord.Focus();

			string result = null;
			var captured = System.Windows.Forms.Keys.None;
			dialog.PreviewKeyDown += (_, e) => {
				if (SettingsControls.IsTabNavigation(e) || (cancel.IsKeyboardFocused && (e.Key == Key.Enter || e.Key == Key.Space))) return;
				var key = SettingsControls.CaptureKey(e).KeyCode;
				string mods = KMHook.GetModsStr(Keyboard.IsKeyDown(Key.LeftCtrl), Keyboard.IsKeyDown(Key.RightCtrl),
					Keyboard.IsKeyDown(Key.LeftShift), Keyboard.IsKeyDown(Key.RightShift),
					Keyboard.IsKeyDown(Key.LeftAlt), Keyboard.IsKeyDown(Key.RightAlt),
					Keyboard.IsKeyDown(Key.LWin), Keyboard.IsKeyDown(Key.RWin));
				switch (key) {
					case System.Windows.Forms.Keys.LControlKey:
					case System.Windows.Forms.Keys.RControlKey:
					case System.Windows.Forms.Keys.LShiftKey:
					case System.Windows.Forms.Keys.RShiftKey:
					case System.Windows.Forms.Keys.LMenu:
					case System.Windows.Forms.Keys.RMenu:
					case System.Windows.Forms.Keys.ControlKey:
					case System.Windows.Forms.Keys.ShiftKey:
					case System.Windows.Forms.Keys.Menu:
					case System.Windows.Forms.Keys.LWin:
					case System.Windows.Forms.Keys.RWin:
					case System.Windows.Forms.Keys.None:
						if (result == null) chord.Text = mods;
						break;
					default:
						captured = key;
						chord.Text = result = mods + key;
						break;
				}
				e.Handled = true;
			};
			dialog.PreviewKeyUp += (_, e) => {
				if (result != null && SettingsControls.CaptureKey(e).KeyCode == captured) dialog.DialogResult = true;
			};
			capturingSnippetExpansion = true;
			UnregisterHotkeys();
			try {
				return dialog.ShowDialog() == true ? result : null;
			} finally {
				capturingSnippetExpansion = false;
				RegisterHotkeys();
			}
		}

		sealed class SettingsWindowOwner : System.Windows.Forms.IWin32Window {
			public IntPtr Handle { get; private set; }
			internal SettingsWindowOwner(IntPtr handle) { Handle = handle; }
		}

		System.Windows.Forms.IWin32Window SettingsOwner {
			get { return SettingsVisible ? (System.Windows.Forms.IWin32Window)new SettingsWindowOwner(SettingsHandle) : this; }
		}
	}
}
