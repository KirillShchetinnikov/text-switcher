using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;

namespace Mahou {
	public partial class MahouUI {
		readonly TextBlock layoutModifierTargetLabel = new TextBlock();
		readonly SettingsToggle showSettingsOnStartup = new SettingsToggle();
		readonly SettingsToggle autoSwitchOnEnter = new SettingsToggle();
		readonly SettingsToggle keepPunctuation = new SettingsToggle();
		readonly TextBlock ignoredSymbolsLabel = new TextBlock();
		readonly TextBox ignoredSymbols = new TextBox();
		readonly SettingsLink originalProjectLink = new SettingsLink();
		PersistentLayoutProgramList persistentLayout1Programs, persistentLayout2Programs;
		const string TrayMenuSection = "TrayMenu";
		readonly SettingsToggle showTrayClipboard = new SettingsToggle();
		readonly SettingsToggle showTrayQuickToggle = new SettingsToggle();
		readonly SettingsToggle showTrayEnable = new SettingsToggle();
		readonly SettingsToggle showTrayLayout = new SettingsToggle();
		readonly SettingsToggle showTrayKeepAwake = new SettingsToggle();
		readonly SettingsToggle showTrayRestart = new SettingsToggle();

		sealed class PersistentLayoutProgramList {
			readonly ObservableCollection<string> programs = new ObservableCollection<string>();
			readonly DataGrid grid;
			readonly ProgramPickerButtons buttons;
			internal readonly StackPanel Editor = new StackPanel();

			internal PersistentLayoutProgramList(MahouUI ui, GroupBox layout) {
				grid = CreateProgramGrid(programs, ".", 160);
				AutomationProperties.SetLabeledBy(grid, layout);
				buttons = new ProgramPickerButtons(ui, grid, AddProgram, RemoveProgram);
				Editor.Children.Add(grid);
				Editor.Children.Add(buttons.Panel);
			}

			internal void RefreshLabels() {
				grid.Columns[0].Header = MMain.Lang[Languages.Element.ExclusionProgramColumn];
				buttons.RefreshLabels();
			}

			internal HashSet<string> Load(string text) {
				var selected = grid.SelectedItem;
				programs.Clear();
				var applied = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
				foreach (var program in text.Replace("^cr^lf", "\n").Split(new[] { ' ', '\r', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries))
					if (applied.Add(program)) programs.Add(program);
				grid.SelectedItem = selected;
				return applied;
			}

			internal string Save() {
				return String.Join("^cr^lf", programs);
			}

			void AddProgram(string executable) {
				if (executable == null) return;
				// The persistent-layout matcher expects spaces in executable names to be written as underscores.
				var name = executable.Replace(' ', '_');
				var row = programs.FirstOrDefault(program => String.Equals(program, name, StringComparison.OrdinalIgnoreCase));
				if (row == null) {
					row = name;
					programs.Add(row);
				}
				grid.SelectedItem = row;
				grid.ScrollIntoView(row);
				grid.Focus();
			}

			void RemoveProgram() {
				int index = grid.SelectedIndex;
				if (index < 0) return;
				programs.RemoveAt(index);
				grid.SelectedIndex = Math.Min(index, programs.Count - 1);
				grid.Focus();
			}
		}

		void BuildSettingsContent() {
			tab_layouts.AddCard(null, null, chk_SwitchBetweenLayouts, LayoutPair(),
				Hint("Включите переключение между выбранными раскладками, чтобы изменить пару.",
					"Turn on switching between selected layouts to edit the pair.", () => !chk_SwitchBetweenLayouts.IsOn),
				chk_OneLayout, Hint("При переходе в другое окно язык ввода останется прежним.", "Keep the input language when switching windows."));
			tab_layouts.AddHeading("Клавиши и совместимость", "Keys and compatibility");
			tab_layouts.AddGroup("Клавиши для выбора раскладки", "Keys for choosing a layout", "\uE765", AssignmentSummary, chk_SpecificLS,
				Hint("Выберите, какие назначения редактировать. Оба набора работают одновременно.",
					"Choose which assignments to edit. Both sets remain active.", () => chk_SpecificLS.IsOn),
				Field(lbl_KeysType, cbb_SpecKeysType), BuildLegacyLayoutKeys(),
				Row(btn_AddSet, btn_SubSet, lbl_SetsCount), DynamicList(pan_KeySets));
			tab_layouts.AddGroup("Раскладка при удержании клавиши", "Layout while holding a key", "\uE7C9", HoldSummary,
				Field(Hlbl_LayoutModifier_1, Htxt_LayoutModifier_1), Field(Hlbl_LayoutModifier_2, Htxt_LayoutModifier_2),
				Field(Hlbl_LayoutModifier_D, Htxt_LayoutModifier_D), Field(Hlbl_LayoutModifier_S, Htxt_LayoutModifier_S),
				Field(layoutModifierTargetLabel, Htxt_LayoutModifier_S_LAYOUT),
				Field(lbl_LCTRLLALTTempLayout, txt_LCTRLLALTTempLayout));
			tab_layouts.AddGroup("Переназначение клавиш", "Key remapping", "\uE8AB", ru => chk_RemapCapsLockAsF18.IsOn ? "Caps Lock → F18" : String.IsNullOrWhiteSpace(Htxt_Redefines.Text) ? (ru ? "Нет замен" : "No mappings") : (ru ? "Свои правила" : "Custom rules"), chk_RemapCapsLockAsF18,
				Hlbl_Redefines, EditorFrame(Htxt_Redefines));
			LabelFor(Hlbl_Redefines, Htxt_Redefines);
			tab_layouts.AddGroup("Caps Lock и Scroll Lock", "Caps Lock and Scroll Lock", "\uE765", ru => String.Join(" · ", new[] { chk_CapsLockDTimer.IsOn ? "Caps Lock" : "", chk_HighlightScroll.IsOn ? "Scroll Lock" : "" }.Where(x => x != "").DefaultIfEmpty(ru ? "Отключены" : "Off")),
				chk_CapsLockDTimer, Field(lbl_CapsLockRefreshRate, nud_CapsLockRefreshRate),
				chk_HighlightScroll, Field(lbl_ScrollLockRefreshRate, nud_ScrollLockRefreshRate));
			tab_layouts.AddGroup("Совместимость раскладок", "Layout compatibility", "\uE90F", CompatibilitySummary,
				chk_EmulateLS, Field(lbl_EmuType, cbb_EmulateType), chk_qwertz, chk_GetLayoutFromJKL,
				Hint("В Dev отслеживание через JKL отключено.", "JKL tracking is unavailable in Dev.", () => MMain.IsDevelopment),
				Row(chk_MCDS_support, lnk_plugin),
				Hint("Поддержка MCDS недоступна в этой версии.", "MCDS support is unavailable in this version.", () => !chk_MCDS_support.IsEnabled));

			BuildShortcutEditor();
			tab_hotkeys.AddGroup("Двойное нажатие и модификаторы", "Double press and modifiers", "\uE823",
				Duration(nud_DoubleHK2ndPressWaitTime),
				Field(lbl_DoubleHK2ndPressWaitTime, nud_DoubleHK2ndPressWaitTime), chk_BlockHKWithCtrl, chk_RePress);

			tab_correction.AddCard("Обработка текста", "Text processing",
				keepPunctuation, Field(ignoredSymbolsLabel, ignoredSymbols, true),
				Field(Hlbl_SymbolClear, Htxt_SymbolClear));
			tab_correction.AddCard("Ввод и совместимость", "Typing and compatibility",
				ToggleField(chk_UseDelayAfterBackspaces, nud_DelayAfterBackspaces), chk_GuessKeyCodeFix,
				Hint("Может помочь в виртуальных машинах. Результат зависит от активной раскладки.",
					"May help in virtual machines. The result depends on the active layout."),
				Hchk_ClipBackOnlyText, Hchk_LibrePasteFixCASV);
			tab_correction.AddGroup("Правила для подстановок и автоисправления", "Snippet and correction rules", "\uE71C",
				ru => (ru ? "Правил " : "Rules ") + ruleRows.Count,
				Row(lbl_NCR, btn_NCRAdd, btn_NCR_Sub, lbl_NCRCount), DynamicList(pan_NoConvertRules));

			tab_manual.AddCard("Выделенный текст", "Selected text",
				chk_CSLayoutSwitching, chk_CSLayoutSwitchingPlus,
				Hint("Включите смену раскладки при исправлении и отключите определение раскладки по словам.",
					"Enable layout switching and turn off per-word detection to use character detection.", () => !chk_CSLayoutSwitchingPlus.IsEnabled),
				chk_OneLayoutWholeWord, chk_ReSelect,
				Hint("Ниже можно выбрать, после каких действий сохранять выделение.", "Choose which actions keep text selected below."));
			tab_manual.AddCard("Последнее слово и строка", "Last word and line", chk_AddOneSpace, chk_Add1NL);
			tab_manual.AddGroup("Смена регистра и повторное выделение", "Change case and reselect", "\uE8D2",
				ru => (ru ? "Шагов " : "Steps ") + Htxt_CycleCaseOrder.Text.Length,
				ChoiceGroup(Hlbl_CycleCaseOrder, Htxt_CycleCaseOrder), Hchk_SaveBase,
				Hint("Для восстановления исходного текста включите его запоминание.", "Enable remembering the original text to restore it.",
					() => Htxt_CycleCaseOrder.Text.ToUpperInvariant().Contains("B") && !Hchk_SaveBase.IsOn),
				Hchk_CycleCaseReset,
				ChoiceGroup(Hlbl_ReselectCustoms, Htxt_ReselectCustoms));
			tab_manual.AddGroup("Вставка и совместимость", "Paste and compatibility", "\uE77F",
				ru => chk_CSUsePaste.IsOn ? (ru ? "Буфер обмена" : "Clipboard") : (ru ? "Ввод текста" : "Typing"),
				ToggleField(chk_SelectedTextGetMoreTries, nud_SelectedTextGetTriesCount), chk_CSUsePaste, Hchk_cmdbackfix);

			dictionaryStatus.DownloadButton = btn_UpdateAutoSwitchDictionary;
			tab_autoswitch.IsVisibleChanged += (_, __) => {
				if (tab_autoswitch.IsVisible) {
					RefreshDictionaryControls();
					RefreshInactiveDictionaryCount();
				}
			};
			tab_autoswitch.AddCard(null, null,
				UpdateHeader("Основной словарь", "Main dictionary", lbl_AutoSwitchWordsCount, btn_UpdateAutoSwitchDictionary),
				Hint("Обновление заменит основной словарь вместе с вашими правками. Личный словарь сохранится.",
					"Updating replaces the main dictionary, including your edits. Your personal dictionary is kept."),
				dictionaryStatus, DictionaryEditor());
			AutomationProperties.SetLabeledBy(txt_AutoSwitchDictionary, dictionaryEditorButton);
			tab_autoswitch.AddCard(null, null, chk_AutoSwitch,
				Hint("Слова проверяются по словарю. Например, ghbdtn → привет.", "Checks words against the dictionary. For example, ghbdtn → привет."));
			tab_autoswitch.AddGroup("Личный словарь", "Personal dictionary", "\uE8F1",
				ru => (ru ? "Слов: " : "Words: ") + protectedWords.Count,
				Hint("Введите слова на том языке, на котором их нужно сохранить. Автоисправление пропускает их независимо от регистра.",
					"Enter words in the language you want to keep. Auto-correction skips them regardless of capitalization."),
				ProtectedWordsEditor());
			tab_autoswitch.AddGroup("Параметры автоисправления", "Auto-correction options", "\uE713",
				EnabledSummary(chk_AutoSwitch), autoSwitchOnEnter, chk_AutoSwitchSpaceAfter, chk_AutoSwitchSwitchToGuessLayout,
				Field(correctionModeLabel, correctionMode, true),
				Hint("В автоматическом режиме текст до " + CorrectionModes.UnicodeLimit + " символов включительно вводится через Unicode, более длинный — через буфер обмена.",
					"Automatic uses Unicode for up to " + CorrectionModes.UnicodeLimit + " characters and the clipboard for longer text."));
			tab_autoswitch.AddGroup("Способ вставки для программ", "Insertion by application", "\uE7F4",
				ru => (ru ? "Программ: " : "Applications: ") + correctionPrograms.Count,
				Hint("Выберите способ для каждой программы. Удалите строку, чтобы вернуться к общему способу. Исключения имеют приоритет.",
					"Choose a method for each application. Remove its row to use the global method. Exclusions take priority."),
				correctionGrid, correctionPicker.Panel);
			tab_autoswitch.AddGroup("Паузы и условия срабатывания", "Pauses and activation rules", "\uE769",
				null,
				Field(Hlbl_ASEndSymbols, Htxt_ASEndSymbols), Field(Hlbl_AutoSwitchHotkey, Htxt_AutoSwitchHotkeyStr),
				Hchk_ASIgnoreBack, Hchk_ASIgnoreDel, Hchk_ASIgnoreLS, ChoiceGroup(Hlbl_AutoSwitchIngoreRules, Htxt_AutoSwitchIngoreRules),
				Field(Hlbl_ASIgnoreTimeout, Hnud_ASIgnoreTimeout),
				Hint("Таймер работает при паузе после смены раскладки, если выбраны повторная смена раскладки и таймер.",
					"The timer requires pausing on layout change and both the next layout change and timeout options."));

			tab_snippets.AddCard("Подстановка текста", "Text expansion", chk_Snippets,
				Hint("Наберите сокращение и нажмите выбранную клавишу, чтобы вставить заготовленный текст.",
					"Type an abbreviation and press the expansion key to insert the saved text."), chk_SnippetsSpaceAfter,
				chk_SnippetsSwitchToGuessLayout, Field(lbl_SnippetExpandKey, cbb_SnippetExpandKeys));
			tab_snippets.AddCard("Редактор подстановок", "Snippet editor", Row(lnk_SnipOpen, lbl_SnippetsCount),
				Hint("Пример подстановки   ->сокращение====>текст<====", "Expansion example   ->shortcut====>text<===="),
				EditorFrame(SnippetEditor()), snippetError);
			tab_snippets.AddGroup("Команды подстановок", "Snippet commands", "\uE943",
				null,
				Hchk___selection, Hchk___selection_nomouse, Hchk___setlayoutForce, Hchk___setlayoutOnlyWM,
				Field(Hlbl___pasteKeyPressDelay, Hnud___pasteKeyPressDelay), Field(Hlbl___pasteRestoreDelay, Hnud___pasteRestoreDelay));
			AutomationProperties.SetLabeledBy(txt_Snippets, chk_Snippets);

			tab_translator.AddCard("Переводчик", "Translator", chk_TrEnable,
				Hint("Перевод выполняет Google Переводчик. Выделенный текст отправляется в Google напрямую или через веб-скрипт в зависимости от выбранного способа.",
					"Google Translate provides the translation. The selected text is sent to Google directly or via a web script, depending on the selected method."),
				Hint("Чтобы выбрать языки и оформить окно перевода, включите переводчик.",
					"Enable translation to choose languages and customize the translation window.", () => !chk_TrEnable.IsOn),
				Field(lbl_TrMethod, cbb_TrMethod),
				Group(grb_TrConfs, chk_TrOnDoubleClick,
					Row(lbl_TrLanguages, btn_TrAddSet, btn_TrSubSet, lbl_TrSetsCount), DynamicList(pan_TrSets)));
			tab_translator.AddCard("Копирование перевода", "Copy translation", Field(Hlbl_AutoCopyTranslation, Htxt_AutoCopyTranslation));
			var translationAppearance = tab_translator.AddGroup("Окно перевода", "Translation window", "\uE8A7",
				EnabledSummary(chk_TrEnable),
				chk_TrUseAccent, Field(lbl_TrBorderC, btn_TrBorderC), Field(lbl_TrTransparency, nud_TrTransparency),
				Field(lbl_TrFG, btn_TrFG), Field(lbl_TrBG, btn_TrBG), chk_TrTranscription, chk_TrSrc,
				Field(lbl_TrTextFont, btn_TrTextFont), Field(lbl_TrTitleFont, btn_TrTitleFont));
			((FrameworkElement)translationAppearance.Content).SetBinding(UIElement.IsEnabledProperty,
				new Binding("IsEnabled") { Source = grb_TrConfs });

			tab_excluded.AddCard(null, null, programExclusionEditor,
				Hint("«Пауза для всех окон» приостанавливает Text Switcher на всё время работы программы, даже в фоне.",
					"Pause in all windows stops Text Switcher while the app runs, even in the background."));
			tab_excluded.AddGroup("Пауза во всех окнах", "Pause in all windows", "\uE769",
				Duration(Hnud_OverlayExcludedInterval),
				Field(Hlbl_OverlayExcludedInterval, Hnud_OverlayExcludedInterval));

			tab_persistent.AddCard("Условия переключения", "Switching conditions",
				chk_OnlyOnWindowChange, chk_ChangeLayoutOnlyOnce,
				Hint("Для однократной установки включите смену раскладки при переходе в другое окно.",
					"Enable switching on window change to apply the layout once per window.", () => !chk_OnlyOnWindowChange.IsOn));
			tab_persistent.AddCard(null, null, Group(grb_PersistentLayout1, chk_PersistentLayout1Active,
				persistentLayout1Programs.Editor, Field(lbl_PersistentLayout1Interval, nud_PersistentLayout1Interval)));
			tab_persistent.AddCard(null, null, Group(grb_PersistentLayout2, chk_PersistentLayout2Active,
				persistentLayout2Programs.Editor, Field(lbl_PersistentLayout2Interval, nud_PersistentLayout2Interval)));

			tab_indicators.AddCard("Индикатор раскладки", "Layout indicator", chk_LangTooltipMouse, chk_LangTooltipCaret);
			tab_indicators.AddCard("Языковая панель", "Language panel", chk_DisplayLangPanel);
			tab_indicators.AddGroup("Показ и частота обновления", "Visibility and refresh rate", "\uE890",
				ru => chk_LDMessages.IsOn ? (ru ? "События Windows" : "Windows events") : (ru ? "Таймер" : "Timer"),
				chk_LangTTMouseOnChange, chk_MouseTTAlways, chk_LangTTCaretOnChange,
				Hint("Сначала включите нужный индикатор вверху страницы. Для мыши выберите постоянный показ или показ при смене раскладки.",
					"Enable the indicator above first. For the mouse, choose either always visible or only on layout change.",
					() => !chk_LangTooltipMouse.IsOn || !chk_LangTooltipCaret.IsOn || chk_MouseTTAlways.IsOn || chk_LangTTMouseOnChange.IsOn), chk_LangTTDiffLayoutColors, chk_LDMessages,
				Field(lbl_LangTTMouseRefreshRate, nud_LangTTMouseRefreshRate), Field(lbl_LangTTCaretRefreshRate, nud_LangTTCaretRefreshRate));
			tab_indicators.AddGroup("Оформление индикаторов", "Indicator appearance", "\uE790",
				ru => chk_LangTTDiffLayoutColors.IsOn ? (ru ? "Для каждой раскладки" : "Per layout") : (ru ? "Общее" : "Shared"), Group(grb_LangTTAppearence, lsb_LangTTAppearenceForList, IndicatorPreview(false),
				Field(lbl_LangTTForegroundColor, btn_LangTTForegroundColor), Field(lbl_LangTTBackgroundColor, btn_LangTTBackgroundColor),
				chk_LangTTTransparentColor, Row(btn_LangTTFont), Field(lbl_LangTTText, txt_LangTTText),
				chk_LangTTUpperArrow, chk_LangTTUseFlags,
				Group(grb_LangTTSize, Field(lbl_LangTTHeight, nud_LangTTHeight), Field(lbl_LangTTWidth, nud_LangTTWidth)),
				Group(grb_LangTTPositon, Field(lbl_LangTTPositionX, nud_LangTTPositionX), Field(lbl_LangTTPositionY, nud_LangTTPositionY))));
			tab_indicators.AddGroup("Оформление языковой панели", "Language panel appearance", "\uE8D3",
				EnabledSummary(chk_DisplayLangPanel), Hint("Включите языковую панель, чтобы изменить её оформление.", "Enable the language panel to edit its appearance.", () => !chk_DisplayLangPanel.IsOn),
				IndicatorPreview(true), Group(grb_LPConfig,
				Field(lbl_LPRefreshRate, nud_LPRefreshRate), Field(lbl_LPTrasparency, nud_LPTransparency),
				Field(lbl_LPFore, btn_LPFore), Field(lbl_LPBack, btn_LPBack), chk_LPTransparentBG,
				Field(lbl_LPBorderColor, btn_LPBorderColor), chk_LPAeroColor, chk_LPDisableBorder,
				Field(lbl_LPBGPadding, nud_LPBGPadding), Field(lbl_LPFont, btn_LPFont),
				chk_LPUpperArrow, chk_LPDisplayFlag, chk_LPDisplayLayoutText));

			tab_tray.AddCard("Значок в трее", "Tray icon",
				chk_TrayIcon, Field(lbl_TrayDislpayType, cbb_TrayDislpayType));
			tab_tray.AddGroup("Индикация в трее", "Tray indicators", "\uE7F4",
				EnabledSummary(Hchk_NCStray),
				Hchk_NCStray, Field(Hlbl_NCS, Htxt_NCS), Field(lbl_FlagTrayRefreshRate, nud_TrayFlagRefreshRate));
			tab_tray.AddGroup("Действия значка", "Tray icon actions", "\uE962",
				null,
				Hchk_LMBTrayToggleEnabled, Hchk_LMBTrayLayoutChange, Hchk_LMBTrayLayoutChangeDC,
				Field(Hlbl_TrayHoverMM, Hnud_TrayHoverMM));
			tab_tray.AddGroup("Пункты меню трея", "Tray menu items", "\uE700",
				null,
				showTrayClipboard, showTrayQuickToggle, showTrayEnable,
				showTrayLayout, showTrayKeepAwake, showTrayRestart);

			tab_sounds.AddCard("Звуковые сигналы", "Sound notifications", chk_EnableSnd,
				Hint("Включите звук, чтобы назначить события. Для каждого события можно выбрать только один сигнал.",
					"Enable sound to assign events. Each event can use only one sound."));
			tab_sounds.AddGroup("Звук 1", "Sound 1", "\uE767",
				SoundSummary(chk_SndAutoSwitch, chk_SndLast, chk_SndSnippets, chk_SndLayoutSwitch), Group(grb_Sound1, chk_SndAutoSwitch, chk_SndLast, chk_SndSnippets, chk_SndLayoutSwitch,
				chk_UseCustomSnd, BrowseRow(txt_CustomSound, btn_SelectSnd, btn_SoundTest)));
			tab_sounds.AddGroup("Звук 2", "Sound 2", "\uE995",
				SoundSummary(chk_SndAutoSwitch2, chk_SndLast2, chk_SndSnippets2, chk_SndLayoutSwitch2), Group(grb_Sound2, chk_SndAutoSwitch2, chk_SndLast2, chk_SndSnippets2, chk_SndLayoutSwitch2,
				chk_UseCustomSnd2, BrowseRow(txt_CustomSound2, btn_SelectSnd2, btn_Sound2Test)));
			AutomationProperties.SetLabeledBy(txt_CustomSound, chk_UseCustomSnd);
			AutomationProperties.SetLabeledBy(txt_CustomSound2, chk_UseCustomSnd2);

			lbl_AutoStartArrow.Text = "→";
			tab_general.AddCard("Запуск", "Startup",
				Row(chk_AutoStart, lbl_LinkExist, lbl_TaskExist, lbl_AutoStartArrow, cbb_AutostartType),
				Hint("В Dev автозапуск отключён.", "Windows autostart is disabled in Dev.", () => MMain.IsDevelopment),
				showSettingsOnStartup);
			AutomationProperties.SetLabeledBy(cbb_AutostartType, chk_AutoStart);
			tab_general.AddCard("Интерфейс", "Interface", Field(lbl_Language, cbb_Language), Hchk_DARK);
			tab_general.AddGroup("Файлы и история ввода", "Files and input history", "\uE8B7",
				ru => chk_AppDataConfigs.IsOn ? "AppData" : (MMain.C_SWITCH ? (ru ? "Свой профиль" : "Custom profile") : (ru ? "Папка программы" : "App folder")),
				Row(chk_AppDataConfigs, lnk_OpenConfig),
				Hint("При переходе на существующий профиль загрузятся его настройки. Сначала сохраните остальные изменения.",
					"Switching to an existing profile loads its settings. Save other edits first.", () => chk_AppDataConfigs.IsEnabled),
				chk_ReadOnlyNA, Row(chk_WriteInputHistory, lnk_OpenHistory),
				Hint("Файл history.txt может содержать личные данные.", "The history.txt file may contain private information.",
					() => chk_WriteInputHistory.IsOn),
				Field(lbl_BackSpaceType, cbb_BackSpaceType));
			tab_general.AddGroup("Диагностика и обслуживание", "Diagnostics and maintenance", "\uE9D9",
				ru => chk_Logging.IsOn ? (ru ? "Журнал включён" : "Logging on") : (ru ? "Журнал выключен" : "Logging off"),
				Row(chk_Logging, lnk_OpenLogs),
				Hint("Журнал может содержать введённый текст. После диагностики отключите запись.",
					"Logs may include typed text. Turn off logging after troubleshooting.", () => chk_Logging.IsOn),
				Row(btn_DebugInfo),
				Hchk_DontToggleMWexe, Hchk_DisableMemFlush, Field(Hlbl_AutoRestartMins, Hnud_AutoRestartMins));

			BuildSleepSettings();

			releaseDownloadStatus.DownloadButton = btn_DownloadUpdate;
			tab_updates.IsVisibleChanged += async (_, __) => {
				if (tab_updates.IsVisible && !MMain.IsDevelopment && !updateBusy)
					await CheckForRelease(false);
			};
			tab_updates.AddCard(null, null,
				UpdateHeader("Text Switcher", "Text Switcher",
					Hint("Установлена версия " + Program.DisplayVersion, "Installed version " + Program.DisplayVersion), btn_DownloadUpdate),
				Hint("Обновление доступно только в стабильной версии.", "Updates are available in the stable version only.", () => MMain.IsDevelopment),
				releaseSummary, releaseDownloadStatus, Group(grb_MahouReleaseTitle, EditorFrame(txt_UpdateDetails)));
			tab_updates.AddCard(null, null, chk_StartupUpdatesCheck);
			tab_updates.AddGroup("Прокси", "Proxy", "\uE774",
				ru => String.IsNullOrWhiteSpace(txt_ProxyServerPort.Text) ? (ru ? "Не задан" : "Not set") : (ru ? "Задан" : "Configured"), Group(grb_ProxyConfig, Field(lbl_ProxyServerPort, txt_ProxyServerPort),
				Field(lbl_ProxyLogin, txt_ProxyLogin), Field(lbl_ProxyPassword, txt_ProxyPassword)));

			originalProjectLink.LinkClicked += (_, e) =>
				__lopen("https://gitea.com/BladeMight/Mahou", "http", false, e.Button == System.Windows.Forms.MouseButtons.Right);
			tab_updates.AddGroup("О проекте и лицензия", "Project and license", "\uE946",
				ru => "", EditorFrame(txt_Help), Row(originalProjectLink),
				Row(lnk_Repository, lnk_Readme, lnk_License, lnk_Releases, lnk_Issues));

			BuildGoogleDriveCard();
			BuildSambaCard();
			BuildArchiveCard();
			tab_pixeldrain.AddCard("Подключение", "Connection", Field(lbl_PDApiKey, txt_PDApiKey, true),
				Row(lnk_PixelDrainAPIKeyHowto, lnk_PixelDrain));
			foreach (var toggle in new[] { chk_Mini, chk_andPROXY, chk_Stxt, chk_Htxt, chk_Ttxt, chk_Mmm, chk_ZxZ,
				chk_rMini, chk_andPROXY2, chk_rStxt, chk_rHtxt, chk_rTtxt, chk_rMmm })
				toggle.SetResourceReference(FrameworkElement.StyleProperty, typeof(CheckBox));
			tab_pixeldrain.AddGroup("Создать резервную копию", "Create a backup", "\uE898",
				null, Group(grb_backup,
				Row(chk_Mini, chk_andPROXY, chk_Stxt, chk_Htxt, chk_Ttxt, chk_Mmm, chk_ZxZ),
				Field(lbl_backupId, BrowseRow(txt_backupId, pctBkpCopy, btn_backup), true), EditorFrame(txt_backupStatus)));
			tab_pixeldrain.AddGroup("Восстановить из копии", "Restore from backup", "\uE896",
				null, Group(grb_restore,
				Row(chk_rMini, chk_andPROXY2, chk_rStxt, chk_rHtxt, chk_rTtxt, chk_rMmm),
				Field(lbl_restoreId, BrowseRow(txt_restoreId, pctResPaste, btn_restore), true), EditorFrame(txt_restoreStatus)));
			LabelFor(lbl_backupId, txt_backupId);
			LabelFor(lbl_restoreId, txt_restoreId);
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
				FormatLayoutName(layouts[index]);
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

		Grid UpdateHeader(string ru, string en, TextBlock detail, SettingsButton button) {
			var title = new TextBlock { FontSize = 18, FontWeight = FontWeights.SemiBold,
				Tag = "SearchLabel", TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 8, 4) };
			presentationUpdates.Add(() => title.Text = SyncText(ru, en));
			var info = new StackPanel();
			info.Children.Add(title);
			info.Children.Add(detail);
			button.SetResourceReference(FrameworkElement.StyleProperty, "SettingsPrimary");
			button.VerticalAlignment = VerticalAlignment.Center;
			button.MaxWidth = 210;
			return BrowseRow(info, button);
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
			ShowSnippetError();
			TranslateSleepSettings(ru);
			TranslateCorrectionSettings(ru);
			showSettingsOnStartup.Text = ru ? "Запускать в открытом состоянии" : "Open settings on startup";
			showTrayClipboard.Text = ru ? "Буфер обмена" : "Clipboard";
			showTrayQuickToggle.Text = ru ? "Быстрое переключение" : "Quick toggle";
			showTrayEnable.Text = ru ? "Включение и выключение Text Switcher" : "Enable or disable Text Switcher";
			showTrayLayout.Text = ru ? "Переключить раскладку" : "Switch layout";
			showTrayKeepAwake.Text = ru ? "Предотвращение сна" : "Keep awake";
			showTrayRestart.Text = ru ? "Перезапустить" : "Restart";
			autoSwitchOnEnter.Text = ru ? "Автоисправление при нажатии Enter" : "Auto-correct on Enter";
			keepPunctuation.Text = ru ? "Не менять знаки препинания при исправлении раскладки" : "Keep punctuation when correcting the keyboard layout";
			ignoredSymbolsLabel.Text = ru ? "Какие знаки сохранять" : "Symbols to keep";
			SettingsControls.SetToolTip(keepPunctuation, MMain.Lang[Languages.Element.TT_SymbolIgnore]);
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
			Hlbl_AutoRestartMins.Text = ru ? "Перезапускать программу каждые N минут (0 — отключить, вступает в силу после перезапуска)" : "Auto-restart (min, 0 = off, requires restart)";
			Hlbl_SymbolClear.Text = ru ? "После каких символов забывать последнее слово или строку" : "Characters that clear the last word or line";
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
			Hlbl_OverlayExcludedInterval.Text = ru ? "Интервал проверки запущенных программ (мс)" : "Overlay check interval (ms)";
			Hchk___selection.Text = ru ? "Разрешить __selection() для вставки выделенного текста в подстановку" : "Allow __selection() to insert selected text into a snippet";
			Hchk___selection_nomouse.Text = ru ? "Не захватывать выделение мышью для __selection()" : "Do not capture mouse selections for __selection()";
			Hchk___setlayoutForce.Text = ru ? "В __setlayout() использовать заданную раскладку вместо угадывания" : "In __setlayout(), use the specified layout instead of guessing";
			Hchk___setlayoutOnlyWM.Text = ru ? "В __setlayout() переключать раскладку сообщением окну" : "In __setlayout(), switch layout through window messages only";
			Hlbl_ASEndSymbols.Text = ru ? "Символы конца слова (пусто — выкл.)" : "End-of-word characters (blank = off)";
			Hlbl_AutoSwitchHotkey.Text = ru ? "Клавиши включения автоисправления (например, alt+ctrl|k)" : "Toggle auto switch (for example, alt+ctrl|k)";
			Hchk_ASIgnoreBack.Text = ru ? "Приостанавливать после Backspace" : "Pause after Backspace";
			Hchk_ASIgnoreDel.Text = ru ? "Приостанавливать после Delete" : "Pause after Delete";
			Hchk_ASIgnoreLS.Text = ru ? "Приостанавливать после ручной смены раскладки" : "Pause after manually switching layout";
			Hlbl_ASIgnoreTimeout.Text = ru ? "Пауза после смены раскладки (мс)" : "Pause after switching layout (ms)";
			Hchk_CycleCaseReset.Text = ru ? "Сбрасывать цикл при перемещении курсора или смене окна" : "Reset the cycle when the caret moves or the window changes";
			Hlbl_AutoCopyTranslation.Text = ru ? "Копировать перевод на язык (код, например ja)" : "Copy translations into the clipboard for language (e.g. ja)";
			RefreshChoiceLabels(ru);
		}
	}
}
