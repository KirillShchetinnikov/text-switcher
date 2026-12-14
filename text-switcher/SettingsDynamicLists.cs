using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using Keys = System.Windows.Forms.Keys;

namespace Mahou {
	public partial class MahouUI {
		readonly ObservableCollection<string> protectedWords = new ObservableCollection<string>();
		readonly ListBox protectedWordList = new ListBox { Height = 160 };

		void LoadProtectedWords(string value) {
			// Keep pending edits separate from the set used by the keyboard hook until Apply.
			var applied = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			var selected = protectedWordList.SelectedItem;
			protectedWords.Clear();
			foreach (var word in value.Split((char[])null, StringSplitOptions.RemoveEmptyEntries))
				if (applied.Add(word)) protectedWords.Add(word);
			protectedWordList.SelectedItem = selected;
			KMHook.ProtectedWords = applied;
		}

		StackPanel ProtectedWordsEditor() {
			protectedWordList.ItemsSource = protectedWords;
			var add = new Button();
			var edit = new Button { IsEnabled = false };
			var remove = new Button { IsEnabled = false };
			presentationUpdates.Add(() => {
				AutomationProperties.SetName(protectedWordList, SyncText("Личный словарь", "Personal dictionary"));
				add.Content = MMain.Lang[Languages.Element.ExclusionAdd];
				edit.Content = SyncText("Изменить", "Edit");
				remove.Content = MMain.Lang[Languages.Element.ExclusionRemove];
			});
			add.Click += (_, __) => EditProtectedWords(-1);
			edit.Click += (_, __) => EditProtectedWords(protectedWordList.SelectedIndex);
			remove.Click += (_, __) => RemoveProtectedWord();
			protectedWordList.SelectionChanged += (_, __) =>
				edit.IsEnabled = remove.IsEnabled = protectedWordList.SelectedIndex >= 0;
			protectedWordList.MouseDoubleClick += (_, e) => {
				if (ItemsControl.ContainerFromElement(protectedWordList, e.OriginalSource as DependencyObject) is ListBoxItem)
					EditProtectedWords(protectedWordList.SelectedIndex);
			};
			protectedWordList.PreviewKeyDown += (_, e) => {
				if (protectedWordList.SelectedIndex < 0) return;
				if (e.Key == System.Windows.Input.Key.Delete) RemoveProtectedWord();
				else if (e.Key == System.Windows.Input.Key.F2) EditProtectedWords(protectedWordList.SelectedIndex);
				else return;
				e.Handled = true;
			};
			var panel = new StackPanel();
			panel.Children.Add(protectedWordList);
			panel.Children.Add(Row(add, edit, remove));
			return panel;
		}

		void RemoveProtectedWord() {
			int index = protectedWordList.SelectedIndex;
			if (index < 0) return;
			protectedWords.RemoveAt(index);
			protectedWordList.SelectedIndex = Math.Min(index, protectedWords.Count - 1);
			protectedWordList.Focus();
		}

		void EditProtectedWords(int index) {
			bool adding = index < 0;
			var title = adding ? SyncText("Добавить слова", "Add words") : SyncText("Изменить слово", "Edit word");
			var label = new TextBlock { Text = adding ? SyncText("По одному слову в строке", "One word per line")
				: SyncText("Слово", "Word") };
			var input = new TextBox {
				Text = adding ? "" : protectedWords[index], AcceptsReturn = adding, Margin = new Thickness(0, 5, 0, 0),
				VerticalScrollBarVisibility = adding ? ScrollBarVisibility.Auto : ScrollBarVisibility.Hidden
			};
			LabelFor(label, input);
			var fields = new DockPanel();
			DockPanel.SetDock(label, System.Windows.Controls.Dock.Top);
			fields.Children.Add(label);
			fields.Children.Add(input);
			Button confirm;
			var dialog = CreateListDialog(title, 445, adding ? 300 : 178, fields, out confirm);
			if (!adding) confirm.Content = SyncText("Сохранить", "Save");
			confirm.IsEnabled = !adding;
			input.TextChanged += (_, __) => confirm.IsEnabled = !String.IsNullOrWhiteSpace(input.Text);
			dialog.Loaded += (_, __) => { input.Focus(); input.SelectAll(); };
			confirm.Click += (_, __) => {
				var words = input.Text.Split('\r', '\n').Select(line => line.Trim()).Where(line => line.Length > 0).ToArray();
				if (words.Any(word => word.Any(Char.IsWhiteSpace)) || (!adding && words.Length != 1)) {
					System.Windows.MessageBox.Show(dialog, SyncText("Введите по одному слову в строке без пробелов.",
						"Enter one word per line without spaces."), title, MessageBoxButton.OK, MessageBoxImage.Warning);
					input.Focus();
					return;
				}
				var existing = new HashSet<string>(protectedWords, StringComparer.OrdinalIgnoreCase);
				if (adding) {
					foreach (var word in words)
						if (existing.Add(word)) protectedWords.Add(word);
				} else {
					existing.Remove(protectedWords[index]);
					if (existing.Contains(words[0])) {
						System.Windows.MessageBox.Show(dialog, SyncText("Это слово уже есть в словаре.",
							"This word is already in the dictionary."), title, MessageBoxButton.OK, MessageBoxImage.Information);
						input.Focus();
						return;
					}
					protectedWords[index] = words[0];
				}
				protectedWordList.SelectedItem = protectedWords.First(word =>
					String.Equals(word, words[0], StringComparison.OrdinalIgnoreCase));
				dialog.DialogResult = true;
			};
			if (dialog.ShowDialog() == true) {
				protectedWordList.ScrollIntoView(protectedWordList.SelectedItem);
				protectedWordList.Focus();
			}
		}

		sealed class RuleRow {
			internal readonly TextBox Rule = new TextBox { Width = 208 };
			internal readonly CheckBox Snippets = new CheckBox();
			internal readonly CheckBox AutoSwitch = new CheckBox();
		}

		sealed class TranslationRow {
			internal readonly ComboBox From = new ComboBox { Width = 170 };
			internal readonly ComboBox To = new ComboBox { Width = 170 };
			internal string OriginalFrom;
			internal string OriginalTo;

			internal string Source { get { return LanguageCode(From, OriginalFrom); } }
			internal string Destination { get { return LanguageCode(To, OriginalTo); } }

			static string LanguageCode(ComboBox combo, string original) {
				return combo.SelectedIndex < 0 ? original : TranslatePanel.GTLangsSh[combo.SelectedIndex];
			}
		}

		sealed class SpecificKey {
			internal int Key;
			internal string Modifiers, Layout;
		}

		sealed class SpecificKeyRow {
			internal readonly TextBox Shortcut = new TextBox { Width = 155, IsReadOnly = true };
			internal readonly SettingsToggle Win = new SettingsToggle { Text = "Win" };
			internal readonly ComboBox Layout = new ComboBox { Width = 182 };
			internal int Key;
			internal string Modifiers, OriginalLayout;

			internal string LayoutName { get { return Layout.SelectedItem as string ?? OriginalLayout; } }

			internal SpecificKey Read() {
				var modifiers = String.Join(" + ", Modifiers.Split(new[] { " + " }, StringSplitOptions.RemoveEmptyEntries)
					.Where(mod => !String.Equals(mod.Trim(), "Win", StringComparison.OrdinalIgnoreCase)));
				if (Win.IsOn) modifiers = modifiers.Length == 0 ? "Win" : modifiers + " + Win";
				return new SpecificKey { Key = Key, Modifiers = modifiers, Layout = LayoutName };
			}
		}

		readonly List<RuleRow> ruleRows = new List<RuleRow>();
		readonly List<TranslationRow> translationRows = new List<TranslationRow>();
		readonly List<SpecificKeyRow> specificKeyRows = new List<SpecificKeyRow>();
		readonly List<SpecificKey> activeSpecificKeys = new List<SpecificKey>();

		bool ValidateNCRSets() {
			for (int i = 0; i < ruleRows.Count; i++) {
				var editor = ruleRows[i].Rule;
				if (KMHook.ParseSkipPattern(editor.Text) != null) continue;

				settingsQuery.Clear();
				SelectSettingsPage(tab_snippets);
				for (DependencyObject parent = editor; parent != null; parent = LogicalTreeHelper.GetParent(parent)) {
					var group = parent as Expander;
					if (group != null) group.IsExpanded = true;
				}
				string message = String.Format(SyncText(
					"В правиле пропуска №{0} неверное регулярное выражение. Исправьте его в разделе «Подстановки текста». Настройки не сохранены.",
					"Skip rule {0} contains an invalid regular expression. Correct it in Text expansion. Settings were not saved."), i + 1);
				if (!chk_Snippets.IsOn) message += SyncText(
					" Для редактирования временно включите подстановки.", " Temporarily enable text expansion to edit the rule.");
				MessageBox.Show(settingsWindow, message, MMain.Lang[Languages.Element.Error], MessageBoxButton.OK, MessageBoxImage.Warning);
				editor.BringIntoView();
				if (editor.IsEnabled) {
					editor.Focus();
					editor.SelectAll();
				}
				return false;
			}
			return true;
		}

		void SaveNCRSets() {
			var rows = ruleRows.Select((row, index) => String.Join("\0", "set_" + (index + 1), row.Rule.Text,
				(row.Snippets.IsChecked == true).ToString(), (row.AutoSwitch.IsChecked == true).ToString())).ToArray();
			MMain.MyConfs.Write("Snippets", "NCRSets", rows.Length == 0 ? "set_0" : String.Join("\0", rows));
		}

		void LoadNCRSets() {
			ruleRows.Clear();
			pan_NoConvertRules.Children.Clear();
			var rules = new List<KMHook.NCR>();
			var raw = MMain.MyConfs.Read("Snippets", "NCRSets");
			if (raw != "set_0") {
				foreach (string item in raw.Split(new[] { "\0set_" }, StringSplitOptions.RemoveEmptyEntries)) {
					var fields = item.Split('\0');
					if (fields.Length != 4) continue;
					bool snippets, autoSwitch;
					bool.TryParse(fields[2], out snippets);
					bool.TryParse(fields[3], out autoSwitch);
					AddRule(fields[1], snippets, autoSwitch);
					// Keep malformed legacy rows editable, but never run them on keyboard input.
					var pattern = KMHook.ParseSkipPattern(fields[1]);
					if (pattern != null)
						rules.Add(new KMHook.NCR { pattern = pattern, isnip = snippets, iauto = autoSwitch });
				}
			}
			KMHook.NCRules = rules.ToArray();
			RefreshDynamicCounts();
		}

		void AddRule(string rule, bool snippets, bool autoSwitch) {
			var row = new RuleRow();
			row.Rule.Text = rule;
			row.Snippets.Content = MMain.Lang[Languages.Element.tab_Snippets];
			row.Snippets.IsChecked = snippets;
			row.AutoSwitch.Content = MMain.Lang[Languages.Element.tab_AutoSwitch];
			row.AutoSwitch.IsChecked = autoSwitch;
			AutomationProperties.SetLabeledBy(row.Rule, lbl_NCR);
			ruleRows.Add(row);
			pan_NoConvertRules.Children.Add(Row(row.Rule, row.Snippets, row.AutoSwitch));
		}

		void Btn_NCR_AddClick(object sender, EventArgs e) {
			AddRule("^[A-Z]+$", false, false);
			RefreshDynamicCounts();
		}

		void Btn_NCR_SubClick(object sender, EventArgs e) {
			RemoveLastRow(ruleRows, pan_NoConvertRules);
		}

		static IEnumerable<string[]> ReadSettingsRows(string raw, int columns) {
			return raw.Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries)
				.Select(row => row.Split('/')).Where(fields => fields.Length == columns).Take(99);
		}

		void SaveTrSets() {
			var rows = translationRows.Select((row, index) => String.Join("/", "set_" + (index + 1), row.Source, row.Destination));
			MMain.MyConfs.Write("TranslatePanel", "LanguageSets",
				translationRows.Count == 0 ? "set_0" : String.Join("|", rows));
		}

		void LoadTrSetsValues() {
			translationRows.Clear();
			pan_TrSets.Children.Clear();
			var applied = new Dictionary<string, string>();
			foreach (var fields in ReadSettingsRows(MMain.MyConfs.Read("TranslatePanel", "LanguageSets"), 3)) {
				AddTranslation(fields[1], fields[2]);
				applied["cbb_fr" + translationRows.Count] = fields[1];
				applied["cbb_to" + translationRows.Count] = fields[2];
			}
			TrSetsValues = applied;
			RefreshDynamicCounts();
		}

		void AddTranslation(string source, string destination) {
			bool ru = MMain.Lang == Languages.Russian;
			var row = new TranslationRow { OriginalFrom = source, OriginalTo = destination };
			SettingsControls.AddItems(row.From, TranslatePanel.GTLangs);
			SettingsControls.AddItems(row.To, TranslatePanel.GTLangs);
			row.From.SelectedIndex = Array.IndexOf(TranslatePanel.GTLangsSh, source);
			row.To.SelectedIndex = Array.IndexOf(TranslatePanel.GTLangsSh, destination);
			var from = new TextBlock { Text = ru ? "С языка" : "From" };
			var to = new TextBlock { Text = ru ? "На язык" : "To" };
			LabelFor(from, row.From);
			LabelFor(to, row.To);
			translationRows.Add(row);
			pan_TrSets.Children.Add(Row(new TextBlock { Text = translationRows.Count.ToString() },
				from, row.From, to, row.To));
		}

		void Btn_TrAddSetClick(object sender, EventArgs e) {
			if (translationRows.Count >= 99) return;
			AddTranslation(TranslatePanel.GTLangsSh[0], TranslatePanel.GTLangsSh[0]);
			RefreshDynamicCounts();
		}

		void Btn_TrSubSetClick(object sender, EventArgs e) {
			RemoveLastRow(translationRows, pan_TrSets);
		}

		void SaveSpecificKeySets() {
			var rows = specificKeyRows.Select((row, index) => {
				var assignment = row.Read();
				return String.Join("/", "set_" + (index + 1), assignment.Key == 0 ? "" : assignment.Key.ToString(),
					assignment.Modifiers, assignment.Layout);
			});
			MMain.MyConfs.Write("Layouts", "SpecificKeySets", specificKeyRows.Count == 0 ? "set_0" : String.Join("|", rows));
		}

		void LoadSpecKeySetsValues() {
			specificKeyRows.Clear();
			pan_KeySets.Children.Clear();
			activeSpecificKeys.Clear();
			foreach (var fields in ReadSettingsRows(MMain.MyConfs.Read("Layouts", "SpecificKeySets"), 4)) {
				int key;
				Int32.TryParse(fields[1], out key);
				string layout = fields[3];
				if (layout == Languages.English[Languages.Element.SwitchBetween] || layout == Languages.Russian[Languages.Element.SwitchBetween])
					layout = MMain.Lang[Languages.Element.SwitchBetween];
				var assignment = new SpecificKey { Key = key, Modifiers = fields[2], Layout = layout };
				activeSpecificKeys.Add(assignment);
				AddSpecificKey(assignment);
			}
			RefreshDynamicCounts();
		}

		void AddSpecificKey(SpecificKey assignment) {
			var row = new SpecificKeyRow { Key = assignment.Key, Modifiers = assignment.Modifiers, OriginalLayout = assignment.Layout };
			FormatLayoutName(row.Layout);
			row.Win.IsOn = assignment.Modifiers.Contains("Win");
			row.Shortcut.Text = HotkeyReadable(assignment.Modifiers, (Keys)assignment.Key, true);
			row.Shortcut.PreviewKeyDown += (_, e) => {
				if (SettingsControls.IsTabNavigation(e)) return;
				var key = SettingsControls.CaptureKey(e);
				if (key.KeyCode == Keys.Back && key.Modifiers == Keys.None) {
					row.Key = 0;
					row.Modifiers = row.Shortcut.Text = "";
				} else {
					row.Key = (int)key.KeyCode;
					row.Modifiers = key.Modifiers.ToString().Replace(",", " +");
					row.Shortcut.Text = HotkeyReadable(key.Modifiers.ToString(), key.KeyCode);
				}
				e.Handled = true;
			};
			AutomationProperties.SetLabeledBy(row.Shortcut, lbl_KeysType);
			AutomationProperties.SetLabeledBy(row.Layout, lbl_LayoutNum1);
			specificKeyRows.Add(row);
			FillKeyOptions(row);
			pan_KeySets.Children.Add(Row(new TextBlock { Text = specificKeyRows.Count.ToString() },
				row.Shortcut, row.Win, new TextBlock { Text = "→" }, row.Layout));
		}

		void FillKeyOptions(SpecificKeyRow row) {
			row.OriginalLayout = row.LayoutName;
			row.Layout.Items.Clear();
			row.Layout.Items.Add(MMain.Lang[Languages.Element.SwitchBetween]);
			SettingsControls.AddItems(row.Layout, MMain.lcnmid);
			row.Layout.SelectedIndex = row.Layout.Items.IndexOf(row.OriginalLayout);
		}

		void RefreshSpecificKeyOptions() {
			foreach (var row in specificKeyRows) FillKeyOptions(row);
		}

		void Btn_AddSetClick(object sender, EventArgs e) {
			if (specificKeyRows.Count >= 99) return;
			AddSpecificKey(new SpecificKey { Modifiers = "", Layout = "" });
			RefreshDynamicCounts();
		}

		void Btn_SubSetClick(object sender, EventArgs e) {
			RemoveLastRow(specificKeyRows, pan_KeySets);
		}

		void RemoveLastRow<T>(List<T> rows, StackPanel panel) {
			if (rows.Count == 0) return;
			int index = rows.Count - 1;
			rows.RemoveAt(index);
			panel.Children.RemoveAt(index);
			RefreshDynamicCounts();
		}

		void RefreshDynamicCounts() {
			lbl_NCRCount.Text = "#" + ruleRows.Count;
			lbl_TrSetsCount.Text = "#" + translationRows.Count;
			lbl_SetsCount.Text = "#" + specificKeyRows.Count;
		}

		void Cbb_SpecKeysTypeSelectedIndexChanged(object sender, EventArgs e) {
			bool legacy = cbb_SpecKeysType.SelectedIndex == 0;
			var old = legacy ? Visibility.Visible : Visibility.Collapsed;
			var modern = legacy ? Visibility.Collapsed : Visibility.Visible;
			lbl_Arrow1.Visibility = lbl_Arrow2.Visibility = lbl_Arrow3.Visibility = lbl_Arrow4.Visibility =
				grb_Layouts.Visibility = grb_Keys.Visibility = old;
			lbl_SetsCount.Visibility = pan_KeySets.Visibility = btn_SubSet.Visibility = btn_AddSet.Visibility = modern;
		}
	}
}
