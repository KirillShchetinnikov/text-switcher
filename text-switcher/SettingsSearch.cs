using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace Mahou {
	public partial class MahouUI {
		readonly TextBox settingsQuery = new TextBox();
		readonly ListBox searchResults = new ListBox { ItemTemplate = null, Visibility = Visibility.Collapsed };
		readonly TextBlock noMatches = SecondaryText();
		string[] shortcutNames;
		SearchHighlight searchHighlight;

		// Draw above the row without changing its layout, theme bindings or keyboard focus.
		sealed class SearchHighlight : Adorner {
			internal SearchHighlight(FrameworkElement target) : base(target) {
				IsHitTestVisible = false;
				Focusable = false;
			}

			protected override void OnRender(DrawingContext dc) {
				var accent = (AdornedElement as FrameworkElement).TryFindResource("Accent") as Brush
					?? SystemColors.HighlightBrush;
				var bounds = new Rect(AdornedElement.RenderSize);
				bounds.Inflate(2, 1);
				if (!SystemParameters.HighContrast) {
					dc.PushOpacity(0.14);
					dc.DrawRoundedRectangle(accent, null, bounds, 6, 6);
					dc.Pop();
				}
				dc.DrawRoundedRectangle(null, new Pen(accent, 2), bounds, 6, 6);
			}
		}

		void ClearSearchHighlight() {
			if (searchHighlight == null) return;
			var layer = VisualTreeHelper.GetParent(searchHighlight) as AdornerLayer;
			if (layer != null) layer.Remove(searchHighlight);
			searchHighlight = null;
		}

		void HighlightSearchTarget(FrameworkElement target) {
			ClearSearchHighlight();
			if (target == null || !target.IsVisible) return;
			var layer = AdornerLayer.GetAdornerLayer(target);
			if (layer == null) return;
			var highlight = new SearchHighlight(target);
			searchHighlight = highlight;
			layer.Add(highlight);
			bool fade = SystemParameters.ClientAreaAnimation && !SystemParameters.HighContrast;
			var animation = new DoubleAnimation(1, 0, TimeSpan.FromMilliseconds(fade ? 500 : 0)) {
				BeginTime = TimeSpan.FromSeconds(2)
			};
			animation.Completed += (_, __) => {
				if (searchHighlight == highlight) ClearSearchHighlight();
			};
			highlight.BeginAnimation(UIElement.OpacityProperty, animation);
		}

		Grid SearchBox(TextBox editor, string ru, string en, bool global = false) {
			transientFields.Add(editor);
			var panel = new Grid { Margin = new Thickness(0, 0, 0, 10) };
			editor.MinHeight = 36;
			editor.Padding = new Thickness(32, 5, 6, 5);
			editor.VerticalContentAlignment = VerticalAlignment.Center;
			panel.Children.Add(editor);
			var icon = new TextBlock { Text = "\uE721", FontFamily = new System.Windows.Media.FontFamily("Segoe MDL2 Assets"),
				VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 0, 0), IsHitTestVisible = false };
			icon.SetResourceReference(TextBlock.ForegroundProperty, "Muted");
			panel.Children.Add(icon);
			var hint = SecondaryText();
			hint.Margin = new Thickness(33, 0, 5, 0);
			hint.VerticalAlignment = VerticalAlignment.Center;
			hint.IsHitTestVisible = false;
			panel.Children.Add(hint);
			presentationUpdates.Add(() => {
				hint.Text = SyncText(ru, en) + (global ? "     Ctrl + F" : "");
				AutomationProperties.SetName(editor, SyncText(ru, en));
			});
			editor.TextChanged += (_, __) => hint.Visibility = editor.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
			editor.PreviewKeyDown += (_, e) => {
				if (e.Key == Key.Escape && editor.Text.Length != 0) { editor.Clear(); e.Handled = true; }
			};
			return panel;
		}

		void InstallSearch(DockPanel navigation, Grid layout) {
			var field = SearchBox(settingsQuery, "Поиск настроек", "Find settings", true);
			field.Margin = new Thickness(14, 8, 14, 10);
			DockPanel.SetDock(field, System.Windows.Controls.Dock.Top);
			navigation.Children.Insert(1, field);
			foreach (var result in new FrameworkElement[] { searchResults, noMatches }) {
				Grid.SetColumn(result, 1);
				Grid.SetRow(result, 1);
				result.Visibility = Visibility.Collapsed;
				result.Margin = new Thickness(20, 0, 18, 12);
				layout.Children.Add(result);
			}
			settingsQuery.TextChanged += (_, __) => SearchSettings();
			settingsWindow.PreviewKeyDown += (_, e) => {
				if (e.Key == Key.Escape && settingsQuery.Text.Length > 0) {
					settingsQuery.Clear();
					settingsQuery.Focus();
					e.Handled = true;
				}
				if (e.Key != Key.F || Keyboard.Modifiers != System.Windows.Input.ModifierKeys.Control ||
					txt_Hotkey.IsKeyboardFocused || specificKeyRows.Any(x => x.Shortcut.IsKeyboardFocused)) return;
				settingsQuery.Focus();
				settingsQuery.SelectAll();
				e.Handled = true;
			};
			settingsQuery.PreviewKeyDown += (_, e) => {
				if (searchResults.Items.Count == 0) return;
				if (e.Key == Key.Down) {
					((ListBoxItem)searchResults.Items[0]).Focus();
					e.Handled = true;
				} else if (e.Key == Key.Enter) {
					OpenSearchResult();
					e.Handled = true;
				}
			};
			searchResults.PreviewKeyDown += (_, e) => {
				if (e.Key == Key.Enter) { OpenSearchResult(); e.Handled = true; }
			};
			settingsSections.SelectionChanged += (_, __) => { ClearSearchHighlight(); settingsQuery.Clear(); };
			settingsSubsections.SelectionChanged += (_, __) => { ClearSearchHighlight(); settingsQuery.Clear(); };
			settingsWindow.IsVisibleChanged += (_, __) => ClearSearchHighlight();
		}

		void OpenSearchResult() {
			var row = searchResults.SelectedItem as ListBoxItem;
			if (row != null) ((Action)row.Tag)();
		}

		string SearchAliases(SettingsPage page) {
			if (page == tab_snippets) return "сниппеты снипеты snippets";
			if (page == tab_autoswitch) return "автозамена автоматически auto switch";
			if (page == tab_manual) return "вручную конвертация выделения convert selection";
			if (page == tab_sleep) return "режим сна удержание сна sleep";
			if (page == tab_general) return "приложение основные автозагрузка оформление theme startup";
			if (page == tab_persistent) return "постоянная раскладка persistent layout";
			if (page == tab_indicators) return "на экране каретка вид appearance caret";
			if (page == tab_excluded) return "исключённые приложения оверлей excluded overlay";
			if (page == tab_backup) return "автобэкап бэкап backup";
			if (page == tab_hotkeys) return "хоткеи hotkeys shortcuts";
			return "";
		}

		static string SearchTerm(string value) {
			return value.ToLowerInvariant().Replace('ё', 'е');
		}

		void SearchSettings() {
			ClearSearchHighlight();
			string query = settingsQuery.Text.Trim();
			searchResults.Items.Clear();
			noMatches.Visibility = Visibility.Collapsed;
			searchResults.Visibility = Visibility.Collapsed;
			settingsPageHost.Visibility = query.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
			if (query.Length == 0) return;
			bool ru = MMain.Lang == Languages.Russian;
			string[] words = SearchTerm(query).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
			foreach (var section in settingsNavigation)
			foreach (var page in section.Pages) {
				string path = section.Title(ru) + (section.Pages.Length == 1 ? "" : " → " + page.Text);
				AddSearchHit(words, path, "", SearchAliases(page), page, page, -1);
				if (page == tab_hotkeys && shortcutNames != null)
					for (int i = 0; i < shortcutNames.Length; i++)
						AddSearchHit(words, shortcutNames[i], path, AutomationProperties.GetHelpText((ListBoxItem)lsb_Hotkeys.Items[i]), page, lsb_Hotkeys, i);
				foreach (var element in SettingsElements(page.Cards)) {
					// Only index captions and explanations, never editable values or profile paths.
					var choices = element as SettingsChoices;
					if (choices != null) {
						foreach (var row in choices.Children.OfType<DockPanel>())
							foreach (var check in row.Children.OfType<CheckBox>())
								AddSearchHit(words, check.Content as string, path, "", page, check, -1);
						continue;
					}
					string name = null;
					var block = element as TextBlock;
					var button = element as Button;
					var option = element as CheckBox;
					if (option != null) name = option.Content as string;
					else if (element is Expander) name = AutomationProperties.GetName(element);
					else if (element is GroupBox) name = ((GroupBox)element).Header as string;
					else if (button != null && !(button is SettingsLink)) name = button.Content as string;
					else if (block != null && (block.Tag as string == "SearchLabel" || block.Tag as string == "Description"))
						name = block.Text;
					if (String.IsNullOrWhiteSpace(name) || element.Visibility == Visibility.Collapsed) continue;
					var description = AutomationProperties.GetHelpText(element);
					AddSearchHit(words, name, path, description, page, element, -1);
				}
			}
			if (searchResults.Items.Count > 0) {
				searchResults.Visibility = Visibility.Visible;
				searchResults.SelectedIndex = 0;
				searchResults.ScrollIntoView(searchResults.Items[0]);
			} else {
				noMatches.Text = SyncText("Настройки не найдены. Попробуйте другое слово.", "No settings found. Try another word.");
				noMatches.Visibility = Visibility.Visible;
			}
		}

		void AddSearchHit(string[] words, string title, string path, string help, SettingsPage page, FrameworkElement target, int shortcut) {
			string searchable = SearchTerm(title + " " + help);
			if (!words.All(w => searchable.Contains(w)) &&
				(shortcut < 0 || !NormalizedShortcut(help).Contains(NormalizedShortcut(String.Join(" ", words))))) return;
			var label = new TextBlock { Text = title, TextWrapping = TextWrapping.Wrap };
			var column = new StackPanel();
			column.Children.Add(label);
			if (path.Length > 0) {
				var detail = SecondaryText();
				detail.Text = path;
				column.Children.Add(detail);
			}
			var row = new ListBoxItem { Content = column, Padding = new Thickness(10, 7, 10, 7) };
			AutomationProperties.SetName(row, title + " " + path);
			row.Tag = new Action(() => {
				settingsQuery.Clear();
				SelectSettingsPage(page);
				if (shortcut >= 0) {
					shortcutQuery.Clear();
					lsb_Hotkeys.SelectedIndex = shortcut;
				}
				FrameworkElement ancestor = target;
				while (ancestor != null && ancestor != page) {
					var group = ancestor as Expander;
					if (group != null) group.IsExpanded = true;
					ancestor = LogicalTreeHelper.GetParent(ancestor) as FrameworkElement;
				}
				settingsWindow.Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() => {
					if (CurrentSettingsPage != page || !page.IsVisible) return;
					if (target == page) {
						page.ScrollToTop();
						page.Focus();
						HighlightSearchTarget(settingsSubsections.IsVisible
							? settingsSubsections.SelectedItem as FrameworkElement : sectionTitle);
						return;
					}
					if (shortcut >= 0) {
						var item = (ListBoxItem)lsb_Hotkeys.Items[shortcut];
						lsb_Hotkeys.ScrollIntoView(item);
						// The list may not have realized the selected row yet.
						settingsWindow.Dispatcher.BeginInvoke(DispatcherPriority.ContextIdle, new Action(() => {
							if (!item.IsVisible || lsb_Hotkeys.SelectedItem != item) return;
							item.Focus();
							item.BringIntoView();
							HighlightSearchTarget(item);
						}));
						return;
					}
					if (target is Expander) {
						var group = (Expander)target;
						group.ApplyTemplate();
						var header = group.Template.FindName("HeaderSite", group) as Control;
						if (header != null) {
							header.Focus();
							header.BringIntoView();
							HighlightSearchTarget(header);
							return;
						}
					}
					if (target.Focusable && target.IsEnabled) target.Focus();
					else {
						var parent = target.Parent as FrameworkElement;
						if (parent != null) {
							var control = SettingsElements(parent).FirstOrDefault(c => c.Focusable && c.IsEnabled && c.IsVisible);
							if (control != null) control.Focus();
						}
					}
					var destination = target;
					if ((target is TextBlock || target is SettingsToggle) && target.Parent is Grid)
						destination = (Grid)target.Parent;
					if (target is GroupBox) {
						var group = (GroupBox)target;
						group.ApplyTemplate();
						destination = group.Template.FindName("Heading", group) as FrameworkElement ?? group;
					}
					destination.BringIntoView();
					HighlightSearchTarget(destination);
				}));
			});
			row.MouseLeftButtonUp += (_, e) => { ((Action)row.Tag)(); e.Handled = true; };
			searchResults.Items.Add(row);
		}
	}
}
