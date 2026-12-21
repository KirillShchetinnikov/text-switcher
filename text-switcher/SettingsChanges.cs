using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Threading;

namespace Mahou {
	public partial class MahouUI {
		readonly TextBlock pendingNotice = new TextBlock {
			VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap, FontSize = 12.5
		};
		object[] savedSettings;
		bool passwordEdited, refreshPending;

		// Traverse page content even when WPF has not created a visual for a collapsed group.
		static IEnumerable<FrameworkElement> SettingsElements(FrameworkElement node) {
			yield return node;
			if (node is ItemsControl || node is TextBox || node is TextBlock ||
				node is SettingsChoices || node is PasswordBox || node is SettingsNumber) yield break;
			foreach (var child in LogicalTreeHelper.GetChildren(node).OfType<FrameworkElement>())
				foreach (var element in SettingsElements(child)) yield return element;
		}

		IEnumerable<object> SettingsValues() {
			foreach (var section in settingsNavigation)
			foreach (var page in section.Pages) {
				// Connections and automatic backups have their own immediate save actions.
				if (page == tab_backup || page == tab_drive || page == tab_samba) continue;
				foreach (var item in SettingsElements(page.Cards)) {
					if (item == chk_HotKeyEnabled || item == chk_DoubleHotkey || item == chk_WinInHotKey ||
						item == txt_Hotkey || item == txt_LangTTText || item == chk_LangTTTransparentColor ||
						item == chk_LangTTUpperArrow || item == chk_LangTTUseFlags || item == btn_LangTTForegroundColor ||
						item == btn_LangTTBackgroundColor || item == btn_LangTTFont || item == nud_LangTTWidth ||
						item == nud_LangTTHeight || item == nud_LangTTPositionX || item == nud_LangTTPositionY ||
						item == txt_backupId || item == txt_restoreId || item == txt_backupStatus || item == txt_restoreStatus ||
						item == txt_Help || item == txt_UpdateDetails || transientFields.Contains(item)) continue;
					// The shortcut saves immediately, even while other settings have pending edits.
					if (item == keepPunctuation) {
						yield return keepPunctuation.IsOn != SymIgnEnabled;
						continue;
					}
					// Downloaded dictionaries are already saved. Track only edits to the current file.
					if (item == txt_AutoSwitchDictionary) {
						yield return DictionaryEdited;
						continue;
					}
					if (item is CheckBox) yield return ((CheckBox)item).IsChecked;
					if (item is ComboBox) yield return ((ComboBox)item).SelectedIndex;
					if (item is TextBox) yield return ((TextBox)item).Text;
					if (item is SettingsNumber) yield return ((SettingsNumber)item).Value;
					if (item is SettingsChoices) yield return ((SettingsChoices)item).Text;
					var button = item as SettingsButton;
					if (button != null && !(button is SettingsLink)) {
						yield return button.SwatchColor;
						yield return button.PreviewFont;
					}
				}
			}
			yield return ProgramExclusions.Write(excludedPrograms.Select(row => row.Read()));
			yield return SaveCorrectionPrograms();
			yield return String.Join(" ", protectedWords);
			yield return persistentLayout1Programs.Save();
			yield return persistentLayout2Programs.Save();
			yield return ReadSnippetExpansionKey();
			for (int index = 0; index < shortcutBadges.Length; index++) {
				string shortcut = null;
				ReadHotkey(index, (enabled, twice, mods, key) => shortcut = String.Join("|", enabled, twice, mods, key));
				yield return shortcut;
			}
			foreach (var value in new object[] {
				Layout1Fore_temp, Layout1Back_temp, Layout1TransparentBack_temp, Layout1Font_temp, Layout1X_Pos_temp,
				Layout1Y_Pos_temp, Layout1Width_temp, Layout1Height_temp, Layout1TText,
				Layout2Fore_temp, Layout2Back_temp, Layout2TransparentBack_temp, Layout2Font_temp, Layout2X_Pos_temp,
				Layout2Y_Pos_temp, Layout2Width_temp, Layout2Height_temp, Layout2TText,
				LDMouseFore_temp, LDMouseBack_temp, LDMouseTransparentBack_temp, LDMouseFont_temp, LDMouseX_Pos_temp,
				LDMouseY_Pos_temp, LDMouseWidth_temp, LDMouseHeight_temp, LDMouseUseFlags_temp, mouseLTUpperArrow,
				LDCaretFore_temp, LDCaretBack_temp, LDCaretTransparentBack_temp, LDCaretFont_temp, LDCaretX_Pos_temp,
				LDCaretY_Pos_temp, LDCaretWidth_temp, LDCaretHeight_temp, LDCaretUseFlags_temp, caretLTUpperArrow,
				MCDS_Xpos_temp, MCDS_Ypos_temp, MCDS_TopIndent_temp, MCDS_BottomIndent_temp
			}) yield return value;
		}

		readonly HashSet<FrameworkElement> transientFields = new HashSet<FrameworkElement>();

		void ObserveSettings() {
			pendingNotice.SetResourceReference(TextBlock.ForegroundProperty, "Muted");
			settingsWindow.AddHandler(TextBoxBase.TextChangedEvent, new TextChangedEventHandler(QueueSettingsRefresh), true);
			settingsWindow.AddHandler(Selector.SelectionChangedEvent, new SelectionChangedEventHandler(QueueSettingsRefresh), true);
			settingsWindow.AddHandler(ButtonBase.ClickEvent, new RoutedEventHandler(QueueSettingsRefresh), true);
			foreach (var password in new[] { txt_ProxyPassword, txt_PDApiKey })
				password.PasswordChanged += (_, e) => {
					if (configs_loading) return;
					passwordEdited = true;
					QueueSettingsRefresh(null, e);
				};
			foreach (var choices in new[] { Htxt_CycleCaseOrder, Htxt_AutoSwitchIngoreRules, Htxt_ReselectCustoms })
				choices.Changed += (_, __) => QueueSettingsRefresh(null, null);
			excludedPrograms.CollectionChanged += (_, __) => QueueSettingsRefresh(null, null);
			correctionPrograms.CollectionChanged += (_, __) => QueueSettingsRefresh(null, null);
			protectedWords.CollectionChanged += (_, __) => QueueSettingsRefresh(null, null);
			RememberSettings();
		}

		void RememberSettings() {
			if (settingsWindow == null) return;
			CloseSettingsSearch();
			shortcutQuery.Clear();
			savedSettings = SettingsValues().ToArray();
			passwordEdited = false;
			pendingNotice.Text = "";
			RefreshPresentation();
		}

		void QueueSettingsRefresh(object sender, RoutedEventArgs e) {
			if (configs_loading || refreshPending || settingsWindow == null || disposingSettingsWindow) return;
			if (e != null && transientFields.Contains(e.OriginalSource as FrameworkElement)) return;
			refreshPending = true;
			settingsWindow.Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(() => {
				try {
					if (disposingSettingsWindow || configs_loading) return;
					RefreshPresentation();
					pendingNotice.Text = passwordEdited || !SettingsValues().SequenceEqual(savedSettings)
						? SyncText("●  Есть несохранённые изменения", "●  Unsaved changes") : "";
				} finally { refreshPending = false; }
			}));
		}
	}
}
