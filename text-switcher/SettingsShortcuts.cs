using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;

namespace Mahou {
	public partial class MahouUI {
		readonly TextBox shortcutQuery = new TextBox();
		readonly TextBlock shortcutConflict = SecondaryText();
		readonly TextBlock shortcutEmpty = SecondaryText();
		readonly WrapPanel activeKeys = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Center };
		WrapPanel[] shortcutBadges;

		void BuildShortcutEditor() {
			var split = new Grid();
			split.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.3, GridUnitType.Star) });
			split.ColumnDefinitions.Add(new ColumnDefinition());
			split.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
			split.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
			lsb_Hotkeys.Height = 348;
			var list = new StackPanel();
			list.Children.Add(SearchBox(shortcutQuery, "Найти действие или сочетание", "Find action or shortcut"));
			list.Children.Add(shortcutEmpty);
			list.Children.Add(lsb_Hotkeys);
			var left = new Border { Child = list };
			left.SetResourceReference(FrameworkElement.StyleProperty, "SettingsCard");
			split.Children.Add(left);
			txt_Hotkey.Width = Double.NaN;
			txt_Hotkey.HorizontalContentAlignment = HorizontalAlignment.Center;
			txt_Hotkey.MinHeight = 38;
			txt_Hotkey.FontSize = 15;
			chk_HotKeyEnabled.Margin = new Thickness(0, 6, 0, 6);
			var change = new SettingsButton { Margin = new Thickness(0, 10, 0, 6) };
			change.SetBinding(UIElement.IsEnabledProperty, new Binding("IsEnabled") { Source = txt_Hotkey });
			change.Click += (_, __) => txt_Hotkey.Focus();
			// A modifier key alone temporarily clears the chord while capturing a new one.
			txt_Hotkey.GotKeyboardFocus += (_, __) => shortcutQuery.Clear();
			shortcutConflict.SetResourceReference(TextBlock.ForegroundProperty, "Warning");
			FormatLabel(lbl_HotkeyHelp);
			var capture = new Grid();
			capture.Children.Add(txt_Hotkey);
			activeKeys.IsHitTestVisible = false;
			activeKeys.VerticalAlignment = VerticalAlignment.Center;
			capture.Children.Add(activeKeys);
			txt_Hotkey.IsKeyboardFocusWithinChanged += (_, __) => {
				QueueSettingsRefresh(null, null);
				activeKeys.Visibility = txt_Hotkey.IsKeyboardFocusWithin ? Visibility.Collapsed : Visibility.Visible;
				if (txt_Hotkey.IsKeyboardFocusWithin) txt_Hotkey.SetResourceReference(TextBox.ForegroundProperty, "Text");
				else txt_Hotkey.Foreground = System.Windows.Media.Brushes.Transparent;
			};
			txt_Hotkey.Foreground = System.Windows.Media.Brushes.Transparent;
			var editor = Group(grb_Hotkey, chk_HotKeyEnabled, capture, change, shortcutConflict,
				chk_WinInHotKey, chk_DoubleHotkey, Hint("Для перезапуска доступно только одиночное нажатие.",
					"Restart only supports a single press.", () => lsb_Hotkeys.SelectedIndex == 13), lbl_HotkeyHelp);
			var right = new Border { Child = editor };
			right.SetResourceReference(FrameworkElement.StyleProperty, "SettingsCard");
			split.Children.Add(right);
			split.SizeChanged += (_, __) => {
				bool narrow = split.ActualWidth < 675;
				split.ColumnDefinitions[1].Width = narrow ? new GridLength(0) : new GridLength(1, GridUnitType.Star);
				Grid.SetColumn(right, narrow ? 0 : 1);
				Grid.SetRow(right, narrow ? 1 : 0);
				left.Margin = new Thickness(0, 0, narrow ? 0 : 12, 10);
				lsb_Hotkeys.Height = narrow ? 193 : 348;
			};
			tab_hotkeys.Cards.Children.Add(split);
			AutomationProperties.SetLabeledBy(txt_Hotkey, grb_Hotkey);
			shortcutQuery.TextChanged += (_, __) => FilterShortcuts(true);
			shortcutQuery.PreviewKeyDown += (_, e) => {
				if (e.Key != Key.Enter && e.Key != Key.Down) return;
				var selected = lsb_Hotkeys.SelectedItem as ListBoxItem;
				if (selected == null || selected.Visibility != Visibility.Visible) return;
				selected.Focus();
				e.Handled = true;
			};
			presentationUpdates.Add(() => {
				change.Text = txt_Hotkey.IsKeyboardFocusWithin ? SyncText("Нажмите сочетание", "Press a shortcut") :
					SyncText("Изменить сочетание", "Change shortcut");
				chk_WinInHotKey.Text = SyncText("Добавить клавишу Win", "Include the Win key");
				shortcutEmpty.Text = SyncText("Команды не найдены", "No actions found");
				AutomationProperties.SetName(lsb_Hotkeys, tab_hotkeys.Text);
			});
			RefreshShortcutBadges();
		}

		void SetShortcutNames(string[] names) {
			shortcutNames = names;
			shortcutBadges = null;
			lsb_Hotkeys.Items.Clear();
			lsb_Hotkeys.ItemTemplate = null;
			shortcutBadges = new WrapPanel[names.Length];
			for (int index = 0; index < names.Length; index++) {
				var badge = new WrapPanel { VerticalAlignment = VerticalAlignment.Center, MaxWidth = 149,
					Margin = new Thickness(6, 0, 0, 0) };
				shortcutBadges[index] = badge;
				DockPanel.SetDock(badge, System.Windows.Controls.Dock.Right);
				var row = new DockPanel();
				row.Children.Add(badge);
				row.Children.Add(new TextBlock { Text = names[index], TextWrapping = TextWrapping.Wrap,
					VerticalAlignment = VerticalAlignment.Center });
				var item = new ListBoxItem { Content = row, MinHeight = 42 };
				AutomationProperties.SetName(item, names[index]);
				lsb_Hotkeys.Items.Add(item);
			}
			RefreshShortcutBadges();
		}

		static void RenderKeys(WrapPanel panel, string keys, bool enabled, bool large) {
			string identity = keys + "|" + enabled;
			if ((string)panel.Tag == identity) return;
			panel.Tag = identity;
			panel.Children.Clear();
			foreach (var part in keys.Split(new[] { " + " }, StringSplitOptions.RemoveEmptyEntries)) {
				var text = new TextBlock { Text = part, FontSize = large ? 15 : 12, TextWrapping = TextWrapping.Wrap };
				text.SetResourceReference(TextBlock.ForegroundProperty, enabled ? "Text" : "Muted");
				var keycap = new Border { Child = text, Padding = large ? new Thickness(10, 5, 10, 5) : new Thickness(5, 2, 5, 2),
					Margin = new Thickness(2), CornerRadius = new CornerRadius(5), BorderThickness = new Thickness(1, 1, 1, 2) };
				keycap.SetResourceReference(Border.BackgroundProperty, "Field");
				keycap.SetResourceReference(Border.BorderBrushProperty, "Border");
				panel.Children.Add(keycap);
			}
		}

		static string NormalizedShortcut(string value) {
			return value.ToLowerInvariant().Replace("control", "ctrl").Replace(" ", "").Replace("+", "");
		}

		void FilterShortcuts(bool select) {
			if (shortcutBadges == null) return;
			string term = NormalizedShortcut(shortcutQuery.Text);
			int first = -1;
			for (int i = 0; i < shortcutNames.Length; i++) {
				string name = shortcutNames[i] + " " + AutomationProperties.GetHelpText((ListBoxItem)lsb_Hotkeys.Items[i]);
				bool match = NormalizedShortcut(name).Contains(term);
				((ListBoxItem)lsb_Hotkeys.Items[i]).Visibility = match ? Visibility.Visible : Visibility.Collapsed;
				if (match && first < 0) first = i;
			}
			shortcutEmpty.Visibility = first < 0 ? Visibility.Visible : Visibility.Collapsed;
			grb_Hotkey.IsEnabled = first >= 0;
			if (select && first >= 0 && (lsb_Hotkeys.SelectedIndex < 0 ||
				((ListBoxItem)lsb_Hotkeys.SelectedItem).Visibility != Visibility.Visible)) lsb_Hotkeys.SelectedIndex = first;
			if (select && first >= 0) lsb_Hotkeys.ScrollIntoView(lsb_Hotkeys.SelectedItem);
		}

		void RefreshShortcutBadges() {
			if (shortcutBadges == null) return;
			int selected = lsb_Hotkeys.SelectedIndex;
			shortcutConflict.Text = "";
			for (int index = 0; index < shortcutBadges.Length; index++) {
				ReadHotkey(index, (enabled, twice, mods, key) => {
					mods = mods ?? "";
					string keys = HotkeyReadable(mods, (System.Windows.Forms.Keys)key, true, twice, false).Replace("Control", "Ctrl");
					if (mods.Contains("Win")) keys = keys.Length == 0 ? "Win" : "Win + " + keys;
					if (key == 0 || keys.Length == 0) keys = SyncText("Не задано", "Unassigned");
					else if (twice) keys += " ×2";
					RenderKeys(shortcutBadges[index], keys, enabled, false);
					AutomationProperties.SetHelpText((ListBoxItem)lsb_Hotkeys.Items[index], keys);
					if (index != selected) return;
					grb_Hotkey.Header = shortcutNames[index];
					RenderKeys(activeKeys, keys, enabled, true);
					if (!enabled || key == 0) return;
					for (int other = 0; other < shortcutNames.Length; other++) {
						if (other == selected) continue;
						ReadHotkey(other, (on, dbl, modifiers, code) => {
							if (!on || dbl != twice || code != key || Hotkey.GetMods(modifiers ?? "") != Hotkey.GetMods(mods)) return;
							bool shared = (selected == 2 && (other == 1 || other == 3)) ||
								(other == 2 && (selected == 1 || selected == 3));
							shortcutConflict.Text += (shared ? SyncText("Общее сочетание с действием ", "Shared with ") :
								SyncText("Это сочетание уже назначено для ", "Already assigned to ")) + "«" + shortcutNames[other] + "»\n";
						});
					}
				});
			}
			shortcutConflict.Visibility = shortcutConflict.Text.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
			FilterShortcuts(false);
		}
	}
}
