using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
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
		readonly ListBox searchResults = new ListBox { Visibility = Visibility.Collapsed };
		readonly TextBlock noMatches = SecondaryText();
		string[] shortcutNames;
		SearchHighlight searchHighlight;
		List<SearchEntry> searchIndex;
		bool searchingSettings;

		sealed class SearchEntry {
			internal readonly SettingsPage Page;
			internal readonly FrameworkElement Target;
			internal readonly int Shortcut;
			readonly string normalizedKeys;
			string searchable;
			public string Title { get; private set; }
			public string Path { get; private set; }
			public string AccessibleName { get { return Title + " " + Path; } }

			internal SearchEntry(string title, string path, string help, SettingsPage page, FrameworkElement target, int shortcut) {
				Title = title;
				Path = path;
				Page = page;
				Target = target;
				Shortcut = shortcut;
				searchable = SearchTerm(title + " " + help);
				if (shortcut >= 0) normalizedKeys = NormalizedShortcut(help);
			}

			internal bool Matches(string[] words, string keys) {
				if (Target.Visibility == Visibility.Collapsed) return false;
				// Update and sync buttons may change labels while a query is open.
				var button = Target as Button;
				if (button != null && Title != (button.Content as string)) {
					Title = button.Content as string;
					searchable = SearchTerm(Title + " " + AutomationProperties.GetHelpText(button));
				}
				if (String.IsNullOrWhiteSpace(Title)) return false;
				if (normalizedKeys != null && keys.Length > 0 && normalizedKeys.Contains(keys)) return true;
				foreach (string word in words)
					if (!searchable.Contains(word)) return false;
				return true;
			}
		}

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

		readonly TextBox dictionaryQuery = new TextBox();
		readonly ListBox dictionaryMatches = new ListBox();
		readonly TextBlock dictionarySearchStatus = SecondaryText();
		Task<DictionaryEntries> dictionaryEntries;
		int dictionarySearchVersion;

		sealed class DictionaryEntries {
			readonly List<string> sources, corrections;

			internal DictionaryEntries(string text) {
				KMHook.ParseSnippets(text, false, 0, out sources, out corrections);
			}

			internal List<string> Find(string query) {
				var exact = new List<string>();
				var partial = new List<string>();
				const StringComparison comparison = StringComparison.OrdinalIgnoreCase;
				for (int i = 0; i < sources.Count; i++) {
					string source = sources[i], correction = corrections[i];
					if (source.IndexOf(query, comparison) < 0 && correction.IndexOf(query, comparison) < 0) continue;
					var matches = source.Equals(query, comparison) || correction.Equals(query, comparison) ? exact : partial;
					matches.Add(source + " → " + correction);
				}
				exact.AddRange(partial);
				return exact;
			}
		}

		readonly SettingsButton dictionaryEditorButton = new SettingsButton();
		int dictionaryCountVersion;

		async void RefreshInactiveDictionaryCount(bool alreadyCounted = false) {
			int version = ++dictionaryCountVersion;
			if (alreadyCounted || dictionaryPath != null || !tab_autoswitch.IsVisible) return;
			string path = AS_dictfile;
			if (!File.Exists(path)) {
				lbl_AutoSwitchWordsCount.Text = MMain.Lang[Languages.Element.AutoSwitchDictionaryWordsCount] + "0";
				return;
			}
			lbl_AutoSwitchWordsCount.Text = SyncText("Слов: …", "Words: …");
			try {
				int count = await Task.Run(() => GetSnippetsCount(File.ReadAllText(path)).Item1);
				if (!IsDisposed && version == dictionaryCountVersion && path == AS_dictfile)
					lbl_AutoSwitchWordsCount.Text = MMain.Lang[Languages.Element.AutoSwitchDictionaryWordsCount] + count.ToString("N0");
			} catch (Exception error) {
				if (!IsDisposed && version == dictionaryCountVersion && path == AS_dictfile)
					lbl_AutoSwitchWordsCount.Text = SyncText("Слов: —", "Words: —");
				Logging.Log(() => "Dictionary count failed: " + error.Message, 1);
			}
		}

		void SetDictionaryEditorVisible(bool show) {
			txt_AutoSwitchDictionary.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
			dictionaryEditorButton.Text = show ? SyncText("Скрыть редактор", "Hide editor") :
				SyncText("Открыть редактор", "Open editor");
		}

		void ToggleDictionaryEditor() {
			if (txt_AutoSwitchDictionary.Visibility == Visibility.Visible) {
				SetDictionaryEditorVisible(false);
				return;
			}
			try {
				if (dictionaryPath != AS_dictfile) LoadDictionaryEditor();
				if (AutoSwitchDictionaryTooBig) {
					System.Diagnostics.Process.Start(Path.Combine(Environment.SystemDirectory, "notepad.exe"), "\"" + AS_dictfile + "\"");
					dictionaryStatus.Finish(SyncText("Большой словарь открыт в Блокноте. После сохранения перезапустите Text Switcher.",
						"Large dictionary opened in Notepad. Restart Text Switcher after saving changes."));
					return;
				}
				dictionaryQuery.Clear();
				SetDictionaryEditorVisible(true);
				txt_AutoSwitchDictionary.Focus();
			} catch (Exception error) {
				dictionaryStatus.Finish(SyncText("Не удалось открыть словарь. ", "Could not open the dictionary. ") + error.Message, true);
			}
		}

		StackPanel DictionaryEditor() {
			var panel = new StackPanel();
			var search = SearchBox(dictionaryQuery, "Найти слово", "Find a word");
			search.Margin = new Thickness(0);
			dictionaryEditorButton.SetResourceReference(FrameworkElement.StyleProperty, "SettingsLink");
			dictionaryEditorButton.Click += (_, __) => ToggleDictionaryEditor();
			presentationUpdates.Add(() => SetDictionaryEditorVisible(txt_AutoSwitchDictionary.Visibility == Visibility.Visible));
			panel.Children.Add(BrowseRow(search, dictionaryEditorButton));
			panel.Children.Add(dictionarySearchStatus);
			dictionaryMatches.Height = txt_AutoSwitchDictionary.Height;
			panel.Children.Add(dictionaryMatches);
			panel.Children.Add(txt_AutoSwitchDictionary);
			SetDictionaryEditorVisible(false);
			dictionaryMatches.Visibility = dictionarySearchStatus.Visibility = Visibility.Collapsed;
			transientFields.Add(dictionaryMatches);
			VirtualizingPanel.SetVirtualizationMode(dictionaryMatches, VirtualizationMode.Recycling);
			dictionaryQuery.TextChanged += (_, __) => SearchDictionary();
			dictionaryQuery.Unloaded += (_, __) => dictionaryQuery.Clear();
			presentationUpdates.Add(() => AutomationProperties.SetName(dictionaryMatches,
				SyncText("Результаты поиска", "Search results")));
			return panel;
		}

		async void SearchDictionary() {
			int version = ++dictionarySearchVersion;
			string query = dictionaryQuery.Text.Trim();
			bool searching = query.Length != 0;
			if (searching) SetDictionaryEditorVisible(false);
			dictionarySearchStatus.Visibility = searching ? Visibility.Visible : Visibility.Collapsed;
			dictionaryMatches.ItemsSource = null;
			dictionaryMatches.Visibility = Visibility.Collapsed;
			if (!searching) {
				dictionaryEntries = null;
				return;
			}
			dictionarySearchStatus.Text = SyncText("Поиск…", "Searching…");
			await Task.Delay(200);
			if (version != dictionarySearchVersion) return;
			try {
				// Large or inactive dictionaries may not be loaded in the editor.
				// Reuse parsed entries only while the search is active.
				if (dictionaryEntries == null) {
					string path = AS_dictfile;
					string text = savedDictionary == null ? null : txt_AutoSwitchDictionary.Text;
					dictionaryEntries = Task.Run(() => new DictionaryEntries(text ?? File.ReadAllText(path)));
				}
				var entries = await dictionaryEntries;
				if (version != dictionarySearchVersion) return;
				var matches = await Task.Run(() => entries.Find(query));
				if (version != dictionarySearchVersion) return;
				dictionarySearchStatus.Text = matches.Count == 0 ? SyncText("Ничего не найдено", "No matches") :
					SyncText("Найдено: ", "Matches: ") + matches.Count;
				if (matches.Count == 0) return;
				dictionaryMatches.ItemsSource = matches;
				dictionaryMatches.Visibility = Visibility.Visible;
				dictionaryMatches.ScrollIntoView(matches[0]);
			} catch (FileNotFoundException) {
				if (version != dictionarySearchVersion) return;
				dictionaryEntries = null;
				dictionarySearchStatus.Text = SyncText("Словарь не загружен", "Dictionary not downloaded");
			} catch (Exception error) {
				if (!(error is IOException || error is UnauthorizedAccessException)) throw;
				if (version != dictionarySearchVersion) return;
				dictionaryEntries = null;
				dictionarySearchStatus.Text = SyncText("Не удалось прочитать словарь", "Could not read the dictionary");
			}
		}

		void InstallSearch(DockPanel navigation, Grid layout) {
			transientFields.Add(searchResults);
			searchResults.SetResourceReference(ItemsControl.ItemTemplateProperty, "SettingsSearchResult");
			searchResults.SetResourceReference(ItemsControl.ItemContainerStyleProperty, "SettingsSearchRow");
			VirtualizingPanel.SetIsVirtualizing(searchResults, true);
			VirtualizingPanel.SetVirtualizationMode(searchResults, VirtualizationMode.Recycling);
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
			settingsQuery.GotKeyboardFocus += (_, __) => {
				if (!searchingSettings) SearchSettings();
			};
			settingsQuery.TextChanged += (_, __) => {
				if (searchingSettings || settingsQuery.Text.Length > 0) SearchSettings();
			};
			settingsWindow.PreviewKeyDown += (_, e) => {
				if (e.Key == Key.Escape && searchingSettings) {
					CloseSettingsSearch();
					e.Handled = true;
					return;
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
					searchResults.SelectedIndex = 0;
					searchResults.ScrollIntoView(searchResults.Items[0]);
					searchResults.Dispatcher.BeginInvoke(DispatcherPriority.Input, new Action(() => {
						if (!settingsQuery.IsKeyboardFocused || !searchResults.IsVisible) return;
						var item = searchResults.ItemContainerGenerator.ContainerFromIndex(0) as ListBoxItem;
						if (item != null) item.Focus();
					}));
					e.Handled = true;
				} else if (e.Key == Key.Enter) {
					OpenSearchResult();
					e.Handled = true;
				}
			};
			searchResults.PreviewKeyDown += (_, e) => {
				if (e.Key == Key.Enter) { OpenSearchResult(); e.Handled = true; }
			};
			searchResults.MouseLeftButtonUp += (_, e) => {
				var row = ItemsControl.ContainerFromElement(searchResults, e.OriginalSource as DependencyObject) as ListBoxItem;
				if (row == null) return;
				OpenSearchResult(row.Content as SearchEntry);
				e.Handled = true;
			};
			// Clicking the current section does not raise SelectionChanged.
			settingsSections.PreviewMouseLeftButtonDown += (_, e) => {
				if (searchingSettings && ItemsControl.ContainerFromElement(settingsSections, e.OriginalSource as DependencyObject) != null)
					CloseSettingsSearch();
			};
			settingsSections.PreviewKeyDown += (_, e) => {
				if (searchingSettings && (e.Key == Key.Enter || e.Key == Key.Space)) CloseSettingsSearch();
			};
			settingsSections.SelectionChanged += (_, __) => { ClearSearchHighlight(); CloseSettingsSearch(); };
			settingsSubsections.SelectionChanged += (_, __) => { ClearSearchHighlight(); CloseSettingsSearch(); };
			settingsWindow.IsVisibleChanged += (_, __) => ClearSearchHighlight();
		}

		string SearchAliases(SettingsPage page) {
			if (page == tab_snippets) return "сниппеты снипеты snippets";
			if (page == tab_autoswitch) return "автозамена автоматически способ вставки буфер обмена имитация клавиатуры приложения unicode clipboard keyboard insertion auto switch";
			if (page == tab_correction) return "общие настройки ручное автоисправление подстановки punctuation snippets";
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

		void CloseSettingsSearch() {
			if (!searchingSettings) return;
			var section = settingsSections.SelectedItem as ListBoxItem;
			if (section != null && (settingsQuery.IsKeyboardFocused || searchResults.IsKeyboardFocusWithin))
				section.Focus();
			searchingSettings = false;
			settingsQuery.Clear();
			searchResults.ItemsSource = null;
			searchResults.Visibility = Visibility.Collapsed;
			noMatches.Visibility = Visibility.Collapsed;
			searchIndex = null;
			RefreshSectionHeading();
		}

		void SearchSettings() {
			if (!searchingSettings) {
				ClearSearchHighlight();
				searchingSettings = true;
				RefreshSectionHeading();
			}
			string query = settingsQuery.Text.Trim();
			noMatches.Visibility = Visibility.Collapsed;
			// Cache captions and targets only while typing. The next search sees rebuilt rows and translated controls.
			if (searchIndex == null) searchIndex = BuildSearchIndex();
			string[] words = SearchTerm(query).Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
			string keys = NormalizedShortcut(query);
			searchResults.ItemsSource = searchIndex.Where(entry =>
				query.Length == 0 ? entry.Target == entry.Page : entry.Matches(words, keys)).ToList();
			if (searchResults.Items.Count > 0) {
				searchResults.Visibility = Visibility.Visible;
				searchResults.SelectedIndex = 0;
				searchResults.ScrollIntoView(searchResults.Items[0]);
			} else {
				searchResults.Visibility = Visibility.Collapsed;
				noMatches.Text = SyncText("Настройки не найдены. Попробуйте другое слово.", "No settings found. Try another word.");
				noMatches.Visibility = Visibility.Visible;
			}
		}

		List<SearchEntry> BuildSearchIndex() {
			bool ru = MMain.Lang == Languages.Russian;
			var entries = new List<SearchEntry>();
			foreach (var section in settingsNavigation)
			foreach (var page in section.Pages) {
				string path = section.Title(ru) + (section.Pages.Length == 1 ? "" : " → " + page.Text);
				entries.Add(new SearchEntry(path, "", SearchAliases(page), page, page, -1));
				if (page == tab_hotkeys && shortcutNames != null)
					for (int i = 0; i < shortcutNames.Length; i++)
						entries.Add(new SearchEntry(shortcutNames[i], path, AutomationProperties.GetHelpText((ListBoxItem)lsb_Hotkeys.Items[i]), page, lsb_Hotkeys, i));
				foreach (var element in SettingsElements(page.Cards)) {
					// Only index captions and explanations, never editable values or profile paths.
					var choices = element as SettingsChoices;
					if (choices != null) {
						foreach (var row in choices.Children.OfType<DockPanel>())
							foreach (var check in row.Children.OfType<CheckBox>())
								entries.Add(new SearchEntry(check.Content as string, path, "", page, check, -1));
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
					if (String.IsNullOrWhiteSpace(name)) continue;
					var description = AutomationProperties.GetHelpText(element);
					entries.Add(new SearchEntry(name, path, description, page, element, -1));
				}
			}
			return entries;
		}

		void OpenSearchResult(SearchEntry entry = null) {
			if (entry == null) entry = searchResults.SelectedItem as SearchEntry;
			if (entry == null) return;
			var page = entry.Page;
			var target = entry.Target;
			int shortcut = entry.Shortcut;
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
		}
	}
}
