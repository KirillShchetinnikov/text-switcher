using System;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace Mahou {
	public partial class MahouUI {
		readonly TextBlock layoutModifierTargetLabel = new TextBlock();
		readonly SettingsLink originalProjectLink = new SettingsLink();
		const string TrayMenuSection = "TrayMenu";
		readonly SettingsToggle showTrayClipboard = new SettingsToggle();
		readonly SettingsToggle showTrayQuickToggle = new SettingsToggle();
		readonly SettingsToggle showTrayEnable = new SettingsToggle();
		readonly SettingsToggle showTrayLayout = new SettingsToggle();
		readonly SettingsToggle showTrayKeepAwake = new SettingsToggle();
		readonly SettingsToggle showTrayRestart = new SettingsToggle();

		void BuildSettingsContent() {
			lbl_AutoStartArrow.Text = "→";
			tab_functions.AddCard("Запуск и значок в трее", "Startup and tray",
				Row(chk_AutoStart, lbl_LinkExist, lbl_TaskExist, lbl_AutoStartArrow, cbb_AutostartType),
				chk_TrayIcon, Field(lbl_TrayDislpayType, cbb_TrayDislpayType), chk_StartupUpdatesCheck);
			AutomationProperties.SetLabeledBy(cbb_AutostartType, chk_AutoStart);
			tab_functions.AddCard("Меню трея", "Tray menu",
				showTrayClipboard, showTrayQuickToggle, showTrayEnable,
				showTrayLayout, showTrayKeepAwake, showTrayRestart);
			tab_functions.AddCard("Преобразование текста", "Text conversion",
				chk_CSLayoutSwitching, chk_CSLayoutSwitchingPlus, chk_OneLayoutWholeWord, chk_ReSelect,
				chk_RePress, chk_AddOneSpace, chk_Add1NL);
			tab_functions.AddCard("Клавиатура и раскладка", "Keyboard and layout",
				chk_BlockHKWithCtrl, chk_CapsLockDTimer, chk_RemapCapsLockAsF18, chk_HighlightScroll,
				chk_GuessKeyCodeFix, chk_GetLayoutFromJKL, Row(chk_MCDS_support, lnk_plugin));
			tab_functions.AddCard("Файлы и история", "Files and history",
				Row(chk_AppDataConfigs, lnk_OpenConfig), chk_ReadOnlyNA, Row(chk_WriteInputHistory, lnk_OpenHistory),
				Field(lbl_BackSpaceType, cbb_BackSpaceType), Row(chk_Logging, lnk_OpenLogs));
			tab_functions.AddCard("Действия значка в трее", "Tray icon actions",
				Hchk_LMBTrayToggleEnabled, Hchk_LMBTrayLayoutChange, Hchk_LMBTrayLayoutChangeDC,
				Field(Hlbl_TrayHoverMM, Hnud_TrayHoverMM));
			tab_functions.AddCard("Совместимость и обслуживание", "Compatibility and maintenance",
				Hchk_DontToggleMWexe, Hchk_cmdbackfix, Hchk_DisableMemFlush, Field(Hlbl_AutoRestartMins, Hnud_AutoRestartMins));
			tab_functions.AddCard("Границы текста", "Text boundaries", Field(Hlbl_SymbolClear, Htxt_SymbolClear));

			tab_layouts.AddCard("Переключение раскладок", "Layout switching",
				chk_SwitchBetweenLayouts, chk_OneLayout, Field(lbl_LayoutNum1, cbb_MainLayout1),
				Field(lbl_LayoutNum2, cbb_MainLayout2), chk_EmulateLS, Field(lbl_EmuType, cbb_EmulateType),
				chk_qwertz, Field(lbl_LCTRLLALTTempLayout, txt_LCTRLLALTTempLayout));
			tab_layouts.AddCard("Назначение клавиш", "Key assignments", chk_SpecificLS,
				Field(lbl_KeysType, cbb_SpecKeysType), BuildLegacyLayoutKeys(),
				Row(btn_AddSet, btn_SubSet, lbl_SetsCount), DynamicList(pan_KeySets));
			tab_layouts.AddCard("Раскладка при удержании клавиши", "Layout while holding a key",
				Field(Hlbl_LayoutModifier_1, Htxt_LayoutModifier_1), Field(Hlbl_LayoutModifier_2, Htxt_LayoutModifier_2),
				Field(Hlbl_LayoutModifier_D, Htxt_LayoutModifier_D), Field(Hlbl_LayoutModifier_S, Htxt_LayoutModifier_S),
				Field(layoutModifierTargetLabel, Htxt_LayoutModifier_S_LAYOUT));
			tab_layouts.AddCard("Переназначение клавиш", "Key remapping", Hlbl_Redefines, EditorFrame(Htxt_Redefines));
			LabelFor(Hlbl_Redefines, Htxt_Redefines);

			tab_persistent.AddCard("Условия переключения", "Switching conditions",
				chk_OnlyOnWindowChange, chk_ChangeLayoutOnlyOnce);
			tab_persistent.AddCard(null, null, Group(grb_PersistentLayout1, chk_PersistentLayout1Active,
				EditorFrame(txt_PersistentLayout1Processes), Field(lbl_PersistentLayout1Interval, nud_PersistentLayout1Interval)));
			tab_persistent.AddCard(null, null, Group(grb_PersistentLayout2, chk_PersistentLayout2Active,
				EditorFrame(txt_PersistentLayout2Processes), Field(lbl_PersistentLayout2Interval, nud_PersistentLayout2Interval)));
			AutomationProperties.SetLabeledBy(txt_PersistentLayout1Processes, grb_PersistentLayout1);
			AutomationProperties.SetLabeledBy(txt_PersistentLayout2Processes, grb_PersistentLayout2);

			tab_appearence.AddCard("Оформление", "Theme", Hchk_DARK);
			tab_appearence.AddCard("Индикаторы и язык", "Indicators and language",
				chk_LangTooltipMouse, chk_LangTTMouseOnChange, chk_MouseTTAlways,
				chk_LangTooltipCaret, chk_LangTTCaretOnChange, chk_LangTTDiffLayoutColors, chk_LDMessages,
				Field(lbl_Language, cbb_Language));
			tab_appearence.AddCard(null, null, Group(grb_LangTTAppearence, lsb_LangTTAppearenceForList,
				Field(lbl_LangTTForegroundColor, btn_LangTTForegroundColor), Field(lbl_LangTTBackgroundColor, btn_LangTTBackgroundColor),
				chk_LangTTTransparentColor, Row(btn_LangTTFont), Field(lbl_LangTTText, txt_LangTTText),
				chk_LangTTUpperArrow, chk_LangTTUseFlags,
				Group(grb_LangTTSize, Field(lbl_LangTTHeight, nud_LangTTHeight), Field(lbl_LangTTWidth, nud_LangTTWidth)),
				Group(grb_LangTTPositon, Field(lbl_LangTTPositionX, nud_LangTTPositionX), Field(lbl_LangTTPositionY, nud_LangTTPositionY))));
			tab_appearence.AddCard("Индикаторы в трее", "Tray indicators", Hchk_NCStray, Field(Hlbl_NCS, Htxt_NCS));

			tab_timings.AddCard("Интервалы обновления", "Refresh intervals",
				Field(lbl_LangTTMouseRefreshRate, nud_LangTTMouseRefreshRate), Field(lbl_LangTTCaretRefreshRate, nud_LangTTCaretRefreshRate),
				Field(lbl_DoubleHK2ndPressWaitTime, nud_DoubleHK2ndPressWaitTime), Field(lbl_FlagTrayRefreshRate, nud_TrayFlagRefreshRate),
				Field(lbl_ScrollLockRefreshRate, nud_ScrollLockRefreshRate), Field(lbl_CapsLockRefreshRate, nud_CapsLockRefreshRate));
			tab_timings.AddCard("Выделение и вставка", "Selection and paste",
				ToggleField(chk_SelectedTextGetMoreTries, nud_SelectedTextGetTriesCount),
				ToggleField(chk_UseDelayAfterBackspaces, nud_DelayAfterBackspaces), chk_CSUsePaste);
			tab_timings.AddCard("Буфер обмена и задержки вставки", "Clipboard and paste delays",
				Hchk_ClipBackOnlyText, Hchk_LibrePasteFixCASV, Field(Hlbl___pasteKeyPressDelay, Hnud___pasteKeyPressDelay),
				Field(Hlbl___pasteRestoreDelay, Hnud___pasteRestoreDelay));

			tab_excluded.AddCard(null, null, programExclusionEditor);
			tab_excluded.AddCard("Оверлеи", "Overlays", Field(Hlbl_OverlayExcludedInterval, Hnud_OverlayExcludedInterval));

			tab_snippets.AddCard("Подстановка текста", "Text expansion", chk_Snippets, chk_SnippetsSpaceAfter,
				chk_SnippetsSwitchToGuessLayout, Field(lbl_SnippetExpandKey, cbb_SnippetExpandKeys));
			tab_snippets.AddCard("Редактор сниппетов", "Snippet editor", Row(lnk_SnipOpen, lbl_SnippetsCount),
				EditorFrame(txt_Snippets));
			tab_snippets.AddCard(null, null, Row(lbl_NCR, btn_NCRAdd, btn_NCR_Sub, lbl_NCRCount), DynamicList(pan_NoConvertRules));
			tab_snippets.AddCard("Команды сниппетов", "Snippet commands",
				Hchk___selection, Hchk___selection_nomouse, Hchk___setlayoutForce, Hchk___setlayoutOnlyWM);
			AutomationProperties.SetLabeledBy(txt_Snippets, chk_Snippets);

			tab_autoswitch.AddCard("Параметры замены", "Replacement options", lbl_AutoSwitchDependsOnSnippets,
				chk_AutoSwitch, chk_AutoSwitchSpaceAfter, chk_AutoSwitchSwitchToGuessLayout, chk_ASUsePaste);
			FormatLabel(lbl_AutoSwitchDependsOnSnippets);
			tab_autoswitch.AddCard("Словарь", "Dictionary", Row(btn_UpdateAutoSwitchDictionary, lbl_AutoSwitchWordsCount),
				EditorFrame(txt_AutoSwitchDictionary));
			AutomationProperties.SetLabeledBy(txt_AutoSwitchDictionary, chk_AutoSwitch);
			tab_autoswitch.AddCard("Дополнительные правила", "Advanced rules",
				Field(Hlbl_ASEndSymbols, Htxt_ASEndSymbols), Field(Hlbl_AutoSwitchHotkey, Htxt_AutoSwitchHotkeyStr),
				Hchk_ASIgnoreBack, Hchk_ASIgnoreDel, Hchk_ASIgnoreLS, Field(Hlbl_AutoSwitchIngoreRules, Htxt_AutoSwitchIngoreRules),
				Field(Hlbl_ASIgnoreTimeout, Hnud_ASIgnoreTimeout));

			tab_hotkeys.AddCard(null, null, lsb_Hotkeys);
			tab_hotkeys.AddCard(null, null, Group(grb_Hotkey, chk_HotKeyEnabled, chk_DoubleHotkey, Row(chk_WinInHotKey, txt_Hotkey),
				Row(lbl_HotkeyHelp)));
			AutomationProperties.SetLabeledBy(txt_Hotkey, grb_Hotkey);
			tab_hotkeys.AddCard("Смена регистра", "Cycle case", Field(Hlbl_CycleCaseOrder, Htxt_CycleCaseOrder),
				Hchk_SaveBase, Hchk_CycleCaseReset);
			tab_hotkeys.AddCard("Повторное выделение", "Reselect converted text", Field(Hlbl_ReselectCustoms, Htxt_ReselectCustoms));

			tab_sounds.AddCard(null, null, chk_EnableSnd);
			tab_sounds.AddCard(null, null, Group(grb_Sound1, chk_SndAutoSwitch, chk_SndLast, chk_SndSnippets, chk_SndLayoutSwitch,
				chk_UseCustomSnd, BrowseRow(txt_CustomSound, btn_SelectSnd, btn_SoundTest)));
			tab_sounds.AddCard(null, null, Group(grb_Sound2, chk_SndAutoSwitch2, chk_SndLast2, chk_SndSnippets2, chk_SndLayoutSwitch2,
				chk_UseCustomSnd2, BrowseRow(txt_CustomSound2, btn_SelectSnd2, btn_Sound2Test)));
			AutomationProperties.SetLabeledBy(txt_CustomSound, chk_UseCustomSnd);
			AutomationProperties.SetLabeledBy(txt_CustomSound2, chk_UseCustomSnd2);

			tab_LangPanel.AddCard(null, null, chk_DisplayLangPanel);
			tab_LangPanel.AddCard(null, null, Group(grb_LPConfig,
				Field(lbl_LPRefreshRate, nud_LPRefreshRate), Field(lbl_LPTrasparency, nud_LPTransparency),
				Field(lbl_LPFore, btn_LPFore), Field(lbl_LPBack, btn_LPBack), chk_LPTransparentBG,
				Field(lbl_LPBorderColor, btn_LPBorderColor), chk_LPAeroColor, chk_LPDisableBorder,
				Field(lbl_LPBGPadding, nud_LPBGPadding), Field(lbl_LPFont, btn_LPFont),
				chk_LPUpperArrow, chk_LPDisplayFlag, chk_LPDisplayLayoutText));

			tab_translator.AddCard(null, null, chk_TrEnable, Field(lbl_TrMethod, cbb_TrMethod));
			tab_translator.AddCard(null, null, Group(grb_TrConfs, chk_TrOnDoubleClick, chk_TrUseAccent,
				Field(lbl_TrBorderC, btn_TrBorderC), Field(lbl_TrTransparency, nud_TrTransparency),
				Field(lbl_TrFG, btn_TrFG), Field(lbl_TrBG, btn_TrBG), chk_TrTranscription, chk_TrSrc,
				Field(lbl_TrTextFont, btn_TrTextFont), Field(lbl_TrTitleFont, btn_TrTitleFont),
				Row(lbl_TrLanguages, btn_TrAddSet, btn_TrSubSet, lbl_TrSetsCount), DynamicList(pan_TrSets)));
			tab_translator.AddCard("Копирование перевода", "Copy translation", Field(Hlbl_AutoCopyTranslation, Htxt_AutoCopyTranslation));

			BuildGoogleDriveCard();
			tab_sync.AddCard("PixelDrain", "PixelDrain", Field(lbl_PDApiKey, txt_PDApiKey, true),
				Row(lnk_PixelDrainAPIKeyHowto, lnk_PixelDrain));
			foreach (var toggle in new[] { chk_Mini, chk_andPROXY, chk_Stxt, chk_Htxt, chk_Ttxt, chk_Mmm, chk_ZxZ,
				chk_rMini, chk_andPROXY2, chk_rStxt, chk_rHtxt, chk_rTtxt, chk_rMmm })
				toggle.SetResourceReference(FrameworkElement.StyleProperty, typeof(CheckBox));
			tab_sync.AddCard(null, null, Group(grb_backup, Row(chk_Mini, chk_andPROXY, chk_Stxt, chk_Htxt, chk_Ttxt, chk_Mmm, chk_ZxZ),
				Field(lbl_backupId, BrowseRow(txt_backupId, pctBkpCopy, btn_backup), true), EditorFrame(txt_backupStatus)));
			tab_sync.AddCard(null, null, Group(grb_restore, Row(chk_rMini, chk_andPROXY2, chk_rStxt, chk_rHtxt, chk_rTtxt, chk_rMmm),
				Field(lbl_restoreId, BrowseRow(txt_restoreId, pctResPaste, btn_restore), true), EditorFrame(txt_restoreStatus)));
			LabelFor(lbl_backupId, txt_backupId);
			LabelFor(lbl_restoreId, txt_restoreId);

			tab_updates.AddCard(null, null, Row(btn_CheckForUpdates));
			tab_updates.AddCard(null, null, Group(grb_MahouReleaseTitle, EditorFrame(txt_UpdateDetails)));
			tab_updates.AddCard(null, null, Group(grb_DownloadUpdate, Row(btn_DownloadUpdate), prb_UpdateDownloadProgress));
			tab_updates.AddCard(null, null, Group(grb_ProxyConfig, Field(lbl_ProxyServerPort, txt_ProxyServerPort),
				Field(lbl_ProxyLogin, txt_ProxyLogin), Field(lbl_ProxyPassword, txt_ProxyPassword)));

			BuildSleepSettings();

			originalProjectLink.LinkClicked += (_, e) =>
				__lopen("https://gitea.com/BladeMight/Mahou", "http", false, e.Button == System.Windows.Forms.MouseButtons.Right);
			tab_about.AddCard(null, null, EditorFrame(txt_Help), Row(originalProjectLink));
			tab_about.AddCard("Ссылки и диагностика", "Links and diagnostics",
				Row(lnk_Repository, lnk_Readme, lnk_License, lnk_Releases, lnk_Issues), Row(btn_DebugInfo));
		}

		Grid BuildLegacyLayoutKeys() {
			var grid = new Grid();
			grid.ColumnDefinitions.Add(new ColumnDefinition());
			grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(35) });
			grid.ColumnDefinitions.Add(new ColumnDefinition());
			var keys = new[] { cbb_Key1, cbb_Key2, cbb_Key3, cbb_Key4 };
			var layouts = new[] { cbb_Layout1, cbb_Layout2, cbb_Layout3, cbb_Layout4 };
			var arrows = new[] { lbl_Arrow1, lbl_Arrow2, lbl_Arrow3, lbl_Arrow4 };
			var arrowColumn = new StackPanel { VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 3) };
			for (int index = 0; index < keys.Length; index++) {
				foreach (var combo in new[] { keys[index], layouts[index] }) {
					combo.Width = Double.NaN;
					combo.Height = 34;
					combo.Margin = new Thickness(0, 2, 0, 2);
				}
				var arrow = arrows[index];
				arrow.Text = "→";
				arrow.LineHeight = 38;
				arrow.LineStackingStrategy = LineStackingStrategy.BlockLineHeight;
				arrow.TextAlignment = TextAlignment.Center;
				arrowColumn.Children.Add(arrow);
				AutomationProperties.SetLabeledBy(keys[index], grb_Keys);
				AutomationProperties.SetLabeledBy(layouts[index], grb_Layouts);
			}
			grid.Children.Add(Group(grb_Keys, keys));
			Grid.SetColumn(arrowColumn, 1);
			grid.Children.Add(arrowColumn);
			Grid.SetColumn(grb_Layouts, 2);
			grid.Children.Add(Group(grb_Layouts, layouts));
			return grid;
		}

		static Grid BrowseRow(FrameworkElement field, params SettingsButton[] buttons) {
			var row = new Grid { Margin = new Thickness(0, 3, 0, 3) };
			row.ColumnDefinitions.Add(new ColumnDefinition());
			row.Children.Add(field);
			foreach (var button in buttons) {
				Grid.SetColumn(button, row.ColumnDefinitions.Count);
				row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
				button.Margin = new Thickness(7, 0, 0, 0);
				row.Children.Add(button);
			}
			return row;
		}

		static ScrollViewer DynamicList(StackPanel panel) {
			var scroll = new ScrollViewer { Content = panel, MaxHeight = 220,
				VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
				HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
			scroll.SetBinding(UIElement.VisibilityProperty, new System.Windows.Data.Binding("Visibility") { Source = panel });
			return scroll;
		}

		void LoadTrayMenuSettings() {
			showTrayClipboard.IsOn = ReadTrayMenuSetting("Clipboard");
			showTrayQuickToggle.IsOn = ReadTrayMenuSetting("QuickToggle");
			showTrayEnable.IsOn = ReadTrayMenuSetting("ToggleEnabled");
			showTrayLayout.IsOn = ReadTrayMenuSetting("SwitchLayout");
			showTrayKeepAwake.IsOn = ReadTrayMenuSetting("KeepAwake");
			showTrayRestart.IsOn = ReadTrayMenuSetting("Restart");
			icon.SetMenuVisibility(showTrayClipboard.IsOn, showTrayQuickToggle.IsOn, showTrayEnable.IsOn,
				showTrayLayout.IsOn, showTrayKeepAwake.IsOn, showTrayRestart.IsOn);
		}

		static bool ReadTrayMenuSetting(string key) {
			bool visible;
			return !Boolean.TryParse(MMain.MyConfs.Read(TrayMenuSection, key), out visible) || visible;
		}

		void SaveTrayMenuSettings() {
			var config = MMain.MyConfs;
			config.Write(TrayMenuSection, "Clipboard", showTrayClipboard.IsOn.ToString());
			config.Write(TrayMenuSection, "QuickToggle", showTrayQuickToggle.IsOn.ToString());
			config.Write(TrayMenuSection, "ToggleEnabled", showTrayEnable.IsOn.ToString());
			config.Write(TrayMenuSection, "SwitchLayout", showTrayLayout.IsOn.ToString());
			config.Write(TrayMenuSection, "KeepAwake", showTrayKeepAwake.IsOn.ToString());
			config.Write(TrayMenuSection, "Restart", showTrayRestart.IsOn.ToString());
		}

		void RefreshContentHeadings() {
			bool ru = MMain.Lang == Languages.Russian;
			RefreshAdvancedSettingsLabels();
			TranslateSleepSettings(ru);
			showTrayClipboard.Text = ru ? "Буфер обмена" : "Clipboard";
			showTrayQuickToggle.Text = ru ? "Быстрое переключение" : "Quick toggle";
			showTrayEnable.Text = ru ? "Включение и выключение Text Switcher" : "Enable or disable Text Switcher";
			showTrayLayout.Text = ru ? "Переключить раскладку" : "Switch layout";
			showTrayKeepAwake.Text = ru ? "Удержание сна" : "Keep awake";
			showTrayRestart.Text = ru ? "Перезапустить" : "Restart";
			originalProjectLink.Text = ru ? "Оригинальный проект — Mahou от BladeMight" : "Original project — Mahou by BladeMight";
			SetActionLabel(pctBkpCopy, ru ? "Копировать ID" : "Copy ID");
			SetActionLabel(pctResPaste, ru ? "Вставить ID" : "Paste ID");
			SetActionLabel(btn_SoundTest, ru ? "Воспроизвести звук № 1" : "Play sound 1");
			SetActionLabel(btn_Sound2Test, ru ? "Воспроизвести звук № 2" : "Play sound 2");
			SetActionLabel(btn_AddSet, ru ? "Добавить назначение" : "Add key assignment");
			SetActionLabel(btn_SubSet, ru ? "Убрать последнее назначение" : "Remove last key assignment");
			SetActionLabel(btn_TrAddSet, ru ? "Добавить пару языков" : "Add language pair");
			SetActionLabel(btn_TrSubSet, ru ? "Убрать последнюю пару языков" : "Remove last language pair");
			SetActionLabel(btn_NCRAdd, ru ? "Добавить правило" : "Add rule");
			SetActionLabel(btn_NCR_Sub, ru ? "Убрать последнее правило" : "Remove last rule");
			RefreshSettingsNavigation(ru);
		}

		static void SetActionLabel(SettingsButton button, string name) {
			AutomationProperties.SetName(button, name);
			SettingsControls.SetToolTip(button, name);
		}
		void RefreshAdvancedSettingsLabels() {
			bool ru = MMain.Lang == Languages.Russian;
			Hchk_DARK.Text = ru ? "Тёмная тема" : "Dark theme";
			Hchk_NCStray.Text = ru ? "Показывать состояние клавиш в трее" : "Show lock indicators in the tray";
			Hlbl_NCS.Text = ru ? "Индикаторы (N — Num, C — Caps, S — Scroll Lock)" : "Indicators (N — Num, C — Caps, S — Scroll Lock)";
			Hchk_LMBTrayToggleEnabled.Text = ru ? "Левый клик по значку включает или выключает Text Switcher" : "Left-click the tray icon to enable or disable Text Switcher";
			Hchk_LMBTrayLayoutChange.Text = ru ? "Левый клик по значку переключает раскладку" : "Left-click the tray icon to switch layout";
			Hchk_LMBTrayLayoutChangeDC.Text = ru ? "Двойной клик открывает или закрывает окно при включённом переключении раскладки" : "Double-click to toggle the window when switching layout by click";
			Hlbl_TrayHoverMM.Text = ru ? "Открывать своё меню при наведении (мс, 0 — выкл.)" : "Open the custom menu on hover (ms, 0 = off)";
			Hchk_DontToggleMWexe.Text = ru ? "Игнорировать повторный запуск программы" : "Ignore repeated launches";
			Hchk_cmdbackfix.Text = ru ? "Исправлять удаление символов при конвертации по Pause в cmd.exe" : "Fix backspacing when converting with Pause in cmd.exe";
			Hchk_DisableMemFlush.Text = ru ? "Отключить очистку рабочей памяти процесса" : "Do not trim the process working set";
			Hlbl_AutoRestartMins.Text = ru ? "Автоперезапуск (мин, 0 — выкл., требует перезапуска)" : "Auto-restart (min, 0 = off, requires restart)";
			Hlbl_SymbolClear.Text = ru ? "Символы сброса слова или строки" : "Characters that clear the last word or line";
			Hlbl_LayoutModifier_1.Text = ru ? "Клавиша для раскладки 1" : "Key for layout 1";
			Hlbl_LayoutModifier_2.Text = ru ? "Клавиша для раскладки 2" : "Key for layout 2";
			Hlbl_LayoutModifier_D.Text = ru ? "Клавиша для другой основной раскладки (1 ↔ 2)" : "Key for the other main layout (1 ↔ 2)";
			Hlbl_LayoutModifier_S.Text = ru ? "Клавиша для заданной раскладки" : "Key for a specific layout";
			layoutModifierTargetLabel.Text = ru ? "Числовой код заданной раскладки" : "Numeric ID of that layout";
			Hlbl_Redefines.Text = ru ? "Правила (например, CapsLock>F18<all)" : "Rules (for example, CapsLock>F18<all)";
			Hchk_ClipBackOnlyText.Text = ru ? "Сохранять и восстанавливать только текст из буфера обмена" : "Back up and restore only text from the clipboard";
			Hchk_LibrePasteFixCASV.Text = ru ? "Вставлять в LibreOffice через Ctrl+Alt+Shift+V" : "Paste into LibreOffice with Ctrl+Alt+Shift+V";
			Hlbl___pasteKeyPressDelay.Text = ru ? "Задержка перед Ctrl+V в __paste() (мс)" : "Delay before Ctrl+V in __paste() (ms)";
			Hlbl___pasteRestoreDelay.Text = ru ? "Задержка восстановления буфера после Ctrl+V (мс)" : "Delay before restoring the clipboard after Ctrl+V (ms)";
			Hlbl_OverlayExcludedInterval.Text = ru ? "Интервал проверки оверлеев (мс)" : "Overlay check interval (ms)";
			Hchk___selection.Text = ru ? "Разрешить __selection() для вставки выделенного текста в сниппет" : "Allow __selection() to insert selected text into a snippet";
			Hchk___selection_nomouse.Text = ru ? "Не захватывать выделение мышью для __selection()" : "Do not capture mouse selections for __selection()";
			Hchk___setlayoutForce.Text = ru ? "В __setlayout() использовать заданную раскладку вместо угадывания" : "In __setlayout(), use the specified layout instead of guessing";
			Hchk___setlayoutOnlyWM.Text = ru ? "В __setlayout() переключать раскладку сообщением окну" : "In __setlayout(), switch layout through window messages only";
			Hlbl_ASEndSymbols.Text = ru ? "Символы конца слова (пусто — выкл.)" : "End-of-word characters (blank = off)";
			Hlbl_AutoSwitchHotkey.Text = ru ? "Вкл./выкл. автозамену (например, alt+ctrl|k)" : "Toggle auto switch (for example, alt+ctrl|k)";
			Hchk_ASIgnoreBack.Text = ru ? "Приостанавливать после Backspace" : "Pause after Backspace";
			Hchk_ASIgnoreDel.Text = ru ? "Приостанавливать после Delete" : "Pause after Delete";
			Hchk_ASIgnoreLS.Text = ru ? "Приостанавливать после ручной смены раскладки" : "Pause after manually switching layout";
			Hlbl_AutoSwitchIngoreRules.Text = ru ? "Когда возобновлять автозамену (S/W/M/C/L/T)" : "When to resume auto switch (S/W/M/C/L/T)";
			Hlbl_ASIgnoreTimeout.Text = ru ? "Пауза после смены раскладки (мс)" : "Pause after switching layout (ms)";
			Hlbl_CycleCaseOrder.Text = ru ? "Порядок смены регистра (T/U/L/S/R/B)" : "Cycle case order (T/U/L/S/R/B)";
			Hchk_SaveBase.Text = ru ? "Запоминать исходный текст для восстановления (B)" : "Save original text so it can be restored (B)";
			Hchk_CycleCaseReset.Text = ru ? "Сбрасывать цикл при перемещении курсора или смене окна" : "Reset the cycle when the caret moves or the window changes";
			Hlbl_ReselectCustoms.Text = ru ? "Коды горячих клавиш (например, tTRSULCN)" : "Hotkey codes (for example, tTRSULCN)";
			Hlbl_AutoCopyTranslation.Text = ru ? "Копировать перевод на язык (код, например ja)" : "Copy translations into the clipboard for language (e.g. ja)";
			SettingsControls.SetToolTip(Hlbl_AutoSwitchIngoreRules, ru
				? "S — пробел, W — смена окна, M — клик мышью, C — перемещение курсора, L — смена раскладки, T — таймер."
				: "S — Space, W — window change, M — mouse click, C — caret movement, L — layout change, T — timer.");
			SettingsControls.SetToolTip(Hlbl_CycleCaseOrder, ru
				? "T — начальные заглавные, U — верхний, L — нижний, S — инверсия, R — случайный регистр, B — исходный текст."
				: "T — title, U — upper, L — lower, S — swap, R — random, B — original text.");
		}
	}
}
