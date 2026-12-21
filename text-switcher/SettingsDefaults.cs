using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;

namespace Mahou {
	public partial class MahouUI {
		readonly Dictionary<FrameworkElement, Action> resetActions = new Dictionary<FrameworkElement, Action>();
		readonly ContextMenu resetMenu = new ContextMenu();

		void ResetMenu(FrameworkElement target, Action reset) {
			resetActions.Add(target, reset);
			target.ContextMenu = resetMenu;
		}

		void DefaultFor(SettingsToggle toggle, string section, string key) {
			ResetMenu(toggle, () => toggle.IsOn = Boolean.Parse(MMain.MyConfs.DefaultValue(section, key)));
		}

		void DefaultFor(SettingsNumber number, string section, string key) {
			ResetMenu(number, () => number.Value = Decimal.Parse(MMain.MyConfs.DefaultValue(section, key)));
		}

		void InstallDefaults() {
			var item = new MenuItem();
			resetMenu.Items.Add(item);
			resetMenu.Opened += (_, __) => {
				item.Header = SyncText("Вернуть значение по умолчанию", "Restore default");
				resetMenu.Background = (System.Windows.Media.Brush)settingsWindow.FindResource("Surface");
				resetMenu.Foreground = (System.Windows.Media.Brush)settingsWindow.FindResource("Text");
			};
			item.Click += (_, __) => {
				var target = resetMenu.PlacementTarget as FrameworkElement;
				Action reset;
				if (target == null || !target.IsEnabled || !resetActions.TryGetValue(target, out reset)) return;
				reset();
				QueueSettingsRefresh(null, null);
			};

			DefaultFor(chk_TrayIcon, "Functions", "TrayIconVisible");
			DefaultFor(chk_CSLayoutSwitching, "Functions", "ConvertSelectionLayoutSwitching");
			DefaultFor(chk_ReSelect, "Functions", "ReSelect");
			DefaultFor(chk_RePress, "Functions", "RePress");
			DefaultFor(chk_AddOneSpace, "Functions", "AddOneSpaceToLastWord");
			DefaultFor(chk_Add1NL, "Functions", "AddOneEnterToLastWord");
			DefaultFor(chk_CSLayoutSwitchingPlus, "Functions", "ConvertSelectionLayoutSwitchingPlus");
			DefaultFor(chk_HighlightScroll, "Functions", "ScrollTip");
			if (!MMain.IsDevelopment) DefaultFor(showSettingsOnStartup, "Functions", "ShowSettingsOnStartup");
			DefaultFor(chk_StartupUpdatesCheck, "Updates", "CheckAtStartup");
			DefaultFor(chk_Logging, "Functions", "Logging");
			DefaultFor(chk_CapsLockDTimer, "Functions", "CapsLockTimer");
			DefaultFor(chk_BlockHKWithCtrl, "Functions", "BlockMahouHotkeysWithCtrl");
			DefaultFor(chk_OneLayoutWholeWord, "Functions", "OneLayoutWholeWord");
			DefaultFor(chk_MouseTTAlways, "Appearence", "MouseLTAlways");
			DefaultFor(chk_GuessKeyCodeFix, "Functions", "GuessKeyCodeFix");
			DefaultFor(chk_RemapCapsLockAsF18, "Functions", "RemapCapslockAsF18");
			DefaultFor(chk_GetLayoutFromJKL, "Functions", "UseJKL");
			DefaultFor(chk_ReadOnlyNA, "Functions", "ReadOnlyNA");
			DefaultFor(chk_WriteInputHistory, "Functions", "WriteInputHistory");
			DefaultFor(chk_SwitchBetweenLayouts, "Layouts", "SwitchBetweenLayouts");
			DefaultFor(chk_EmulateLS, "Layouts", "EmulateLayoutSwitch");
			DefaultFor(chk_SpecificLS, "Layouts", "ChangeToSpecificLayoutByKey");
			DefaultFor(chk_OneLayout, "Layouts", "OneLayout");
			DefaultFor(chk_qwertz, "Layouts", "QWERTZfix");
			DefaultFor(chk_OnlyOnWindowChange, "PersistentLayout", "OnlyOnWindowChange");
			DefaultFor(chk_ChangeLayoutOnlyOnce, "PersistentLayout", "ChangeOnlyOnce");
			DefaultFor(chk_PersistentLayout1Active, "PersistentLayout", "ActivateForLayout1");
			DefaultFor(chk_PersistentLayout2Active, "PersistentLayout", "ActivateForLayout2");
			DefaultFor(nud_PersistentLayout1Interval, "PersistentLayout", "Layout1CheckInterval");
			DefaultFor(nud_PersistentLayout2Interval, "PersistentLayout", "Layout2CheckInterval");
			DefaultFor(chk_LangTooltipMouse, "Appearence", "DisplayLangTooltipForMouse");
			DefaultFor(chk_LangTooltipCaret, "Appearence", "DisplayLangTooltipForCaret");
			DefaultFor(chk_LangTTMouseOnChange, "Appearence", "DisplayLangTooltipForMouseOnChange");
			DefaultFor(chk_LangTTCaretOnChange, "Appearence", "DisplayLangTooltipForCaretOnChange");
			DefaultFor(chk_LangTTDiffLayoutColors, "Appearence", "DifferentColorsForLayouts");
			DefaultFor(chk_LDMessages, "Appearence", "WindowsMessages");
			DefaultFor(chk_CSUsePaste, "Timings", "UsePasteInCS");
			DefaultFor(nud_LangTTCaretRefreshRate, "Timings", "LangTooltipForCaretRefreshRate");
			DefaultFor(nud_DoubleHK2ndPressWaitTime, "Timings", "DoubleHotkey2ndPressWait");
			DefaultFor(nud_TrayFlagRefreshRate, "Timings", "FlagsInTrayRefreshRate");
			DefaultFor(nud_ScrollLockRefreshRate, "Timings", "ScrollLockStateRefreshRate");
			DefaultFor(nud_CapsLockRefreshRate, "Timings", "CapsLockDisableRefreshRate");
			DefaultFor(chk_SelectedTextGetMoreTries, "Timings", "SelectedTextGetMoreTries");
			DefaultFor(nud_SelectedTextGetTriesCount, "Timings", "SelectedTextGetMoreTriesCount");
			DefaultFor(nud_DelayAfterBackspaces, "Timings", "DelayAfterBackspaces");
			DefaultFor(chk_UseDelayAfterBackspaces, "Timings", "UseDelayAfterBackspaces");
			DefaultFor(chk_Snippets, "Snippets", "SnippetsEnabled");
			DefaultFor(chk_SnippetsSpaceAfter, "Snippets", "SpaceAfter");
			DefaultFor(chk_SnippetsSwitchToGuessLayout, "Snippets", "SwitchToGuessLayout");
			DefaultFor(chk_AutoSwitch, "AutoSwitch", "Enabled");
			DefaultFor(autoSwitchOnEnter, "AutoSwitch", "OnEnter");
			DefaultFor(chk_AutoSwitchSpaceAfter, "AutoSwitch", "SpaceAfter");
			DefaultFor(chk_AutoSwitchSwitchToGuessLayout, "AutoSwitch", "SwitchToGuessLayout");
			ResetMenu(correctionMode, () => correctionMode.SelectedIndex = (int)CorrectionMode.Automatic);
			DefaultFor(keepPunctuation, "Functions", "SymbolIgnoreModeEnabled");
			ResetMenu(ignoredSymbols, () => ignoredSymbols.Text = Configs.DefaultIgnoredSymbols);
			DefaultFor(chk_DisplayLangPanel, "LangPanel", "Display");
			DefaultFor(nud_LPRefreshRate, "LangPanel", "RefreshRate");
			DefaultFor(nud_LPTransparency, "LangPanel", "Transparency");
			DefaultFor(chk_LPAeroColor, "LangPanel", "BorderAeroColor");
			DefaultFor(chk_LPUpperArrow, "LangPanel", "UpperArrow");
			DefaultFor(chk_LPDisplayFlag, "LangPanel", "Flag");
			DefaultFor(chk_LPDisplayLayoutText, "LangPanel", "LayoutText");
			DefaultFor(chk_LPDisableBorder, "LangPanel", "NoBorder");
			DefaultFor(chk_LPTransparentBG, "LangPanel", "TransparentBG");
			DefaultFor(nud_LPBGPadding, "LangPanel", "BGPadding");
			DefaultFor(chk_TrEnable, "TranslatePanel", "Enabled");
			DefaultFor(nud_TrTransparency, "TranslatePanel", "Transparency");
			DefaultFor(chk_TrOnDoubleClick, "TranslatePanel", "OnDoubleClick");
			DefaultFor(chk_TrUseAccent, "TranslatePanel", "BorderAero");
			DefaultFor(chk_TrTranscription, "TranslatePanel", "Transcription");
			DefaultFor(chk_TrSrc, "TranslatePanel", "SourceText");
			DefaultFor(chk_EnableSnd, "Sounds", "Enabled");
			DefaultFor(chk_SndAutoSwitch, "Sounds", "OnAutoSwitch");
			DefaultFor(chk_SndSnippets, "Sounds", "OnSnippets");
			DefaultFor(chk_SndLast, "Sounds", "OnConvertLast");
			DefaultFor(chk_SndLayoutSwitch, "Sounds", "OnLayoutSwitch");
			DefaultFor(chk_UseCustomSnd, "Sounds", "UseCustomSound");
			DefaultFor(chk_SndAutoSwitch2, "Sounds", "OnAutoSwitch2");
			DefaultFor(chk_SndSnippets2, "Sounds", "OnSnippets2");
			DefaultFor(chk_SndLast2, "Sounds", "OnConvertLast2");
			DefaultFor(chk_SndLayoutSwitch2, "Sounds", "OnLayoutSwitch2");
			DefaultFor(chk_UseCustomSnd2, "Sounds", "UseCustomSound2");
			DefaultFor(Hchk_cmdbackfix, "Hidden", "cmdbackfix");
			DefaultFor(Hchk_DARK, "Hidden", "DARKTHEME");
			DefaultFor(Hchk_LMBTrayLayoutChange, "Hidden", "ChangeLayoutOnTrayLMB");
			DefaultFor(Hchk_LMBTrayToggleEnabled, "Hidden", "ToggleEnabledOnTrayLMB");
			DefaultFor(Hchk_DisableMemFlush, "Hidden", "DisableMemoryFlush");
			DefaultFor(Hchk_LibrePasteFixCASV, "Hidden", "LibreCtrlAltShiftV");
			DefaultFor(Hchk_CycleCaseReset, "Hidden", "CycleCaseReset");
			DefaultFor(Hchk___selection, "Hidden", "__selection");
			DefaultFor(Hchk___selection_nomouse, "Hidden", "__selection_nomouse");
			DefaultFor(Hnud_OverlayExcludedInterval, "Hidden", "OverlayExcludedInterval");
			DefaultFor(Hchk_ASIgnoreBack, "Hidden", "AS_IngoreBack");
			DefaultFor(Hchk_ASIgnoreDel, "Hidden", "AS_IngoreDel");
			DefaultFor(Hchk_ASIgnoreLS, "Hidden", "AS_IngoreLS");
			DefaultFor(Hnud_ASIgnoreTimeout, "Hidden", "AS_IngoreLSTimeout");
			DefaultFor(Hchk_NCStray, "Hidden", "NCS_tray");
			DefaultFor(Hnud_AutoRestartMins, "Hidden", "AutoRestartMins");
			DefaultFor(Hchk___setlayoutForce, "Hidden", "__setlayout_FORCED");
			DefaultFor(Hchk___setlayoutOnlyWM, "Hidden", "__setlayout_ONLYWM");
			DefaultFor(Hnud_TrayHoverMM, "Hidden", "TrayHoverMahouMM");
			DefaultFor(Hchk_ClipBackOnlyText, "Hidden", "ClipBackOnlyText");
			DefaultFor(Hchk_SaveBase, "Hidden", "CycleCaseSaveBase");
			DefaultFor(Hchk_DontToggleMWexe, "Hidden", "IGNORE_exe_launch_show_window");
			DefaultFor(Hnud___pasteKeyPressDelay, "Hidden", "__pasteKeyPressDelay");
			DefaultFor(Hnud___pasteRestoreDelay, "Hidden", "__pasteRestoreDelay");
			ResetMenu(nud_LangTTMouseRefreshRate, () =>
				nud_LangTTMouseRefreshRate.Value = Decimal.Parse(MMain.MyConfs.DefaultValue("Timings",
					LDUseWindowsMessages ? "LangTooltipForMouseSkipMessages" : "LangTooltipForMouseRefreshRate")));
			ResetMenu(Htxt_CycleCaseOrder, () => Htxt_CycleCaseOrder.Text = "TULSR");
			ResetMenu(Htxt_ReselectCustoms, () => Htxt_ReselectCustoms.Text = "tTRSULCN");
			ResetMenu(Htxt_AutoSwitchIngoreRules, () => Htxt_AutoSwitchIngoreRules.Text = "SWMCLT");
			foreach (var toggle in new[] { showTrayClipboard, showTrayQuickToggle, showTrayEnable, showTrayLayout,
				showTrayKeepAwake, showTrayRestart }) ResetMenu(toggle, () => toggle.IsOn = true);
			ResetMenu(keepSleepDisplayOn, () => keepSleepDisplayOn.IsOn = false);
			ResetMenu(keepAwakeOnStartup, () => keepAwakeOnStartup.IsOn = false);
			ResetMenu(sleepMode, () => sleepMode.SelectedIndex = 0);
		}
	}
}
