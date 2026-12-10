using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace Mahou {
	public partial class MahouUI {
		sealed class SettingsGroup : GroupBox {
			public Font HeadingFont;
			protected override void OnPaint(PaintEventArgs e) {
				if (Text.Length == 0) return;
				Font heading = HeadingFont ?? Font;
				var title = TextRenderer.MeasureText(Text, heading);
				var ink = Enabled ? ForeColor : SystemColors.GrayText;
				TextRenderer.DrawText(e.Graphics, Text, heading, new Point(4, 0), ink);
				int start = title.Width + 10;
				if (start < Width - 4)
					e.Graphics.DrawLine(SystemPens.ControlLight, start, Font.Height / 2, Width - 4, Font.Height / 2);
			}
		}

		sealed class SettingsCard : Panel {
			public string English, Russian;
			public Label Heading;
			protected override void OnPaint(PaintEventArgs e) {
				base.OnPaint(e);
				ControlPaint.DrawBorder(e.Graphics, ClientRectangle,
					BackColor.GetBrightness() > .5 ? Color.FromArgb(218, 224, 231) : Color.FromArgb(76, 80, 85),
					ButtonBorderStyle.Solid);
			}
		}

		readonly Label layoutModifierTargetLabel = new Label { AutoSize = true };

		void BuildSettingsContent() {
			sectionHeadingFont = new Font(Font, FontStyle.Bold);
			Disposed += delegate { sectionHeadingFont.Dispose(); };
			RefreshAdvancedSettingsLabels();
			foreach (TabPage page in tabs.TabPages) {
				page.AutoScroll = true;
				page.AutoScrollPosition = Point.Empty;
			}
			// Each row uses the same controls and event handlers as the original form.
			FunctionRows("Запуск и значок в трее", "Startup and tray",
				new Control[] { chk_AutoStart, lbl_LinkExist, lbl_TaskExist, lbl_AutoStartArrow, cbb_AutostartType },
				new Control[] { chk_TrayIcon }, new Control[] { lbl_TrayDislpayType, cbb_TrayDislpayType },
				new Control[] { chk_StartupUpdatesCheck });
			FunctionRows("Преобразование текста", "Text conversion",
				new Control[] { chk_CSLayoutSwitching }, new Control[] { chk_CSLayoutSwitchingPlus },
				new Control[] { chk_OneLayoutWholeWord }, new Control[] { chk_ReSelect },
				new Control[] { chk_RePress }, new Control[] { chk_AddOneSpace }, new Control[] { chk_Add1NL });
			FunctionRows("Клавиатура и раскладка", "Keyboard and layout",
				new Control[] { chk_BlockHKWithCtrl }, new Control[] { chk_CapsLockDTimer },
				new Control[] { chk_RemapCapsLockAsF18 }, new Control[] { chk_HighlightScroll },
				new Control[] { chk_GuessKeyCodeFix }, new Control[] { chk_GetLayoutFromJKL },
				new Control[] { chk_MCDS_support, lnk_plugin });
			FunctionRows("Файлы и история", "Files and history",
				new Control[] { chk_AppDataConfigs, lnk_OpenConfig }, new Control[] { chk_ReadOnlyNA },
				new Control[] { chk_WriteInputHistory, lnk_OpenHistory },
				new Control[] { lbl_BackSpaceType, cbb_BackSpaceType }, new Control[] { chk_Logging, lnk_OpenLogs });
			FunctionRows("Действия значка в трее", "Tray icon actions",
				new Control[] { Hchk_LMBTrayToggleEnabled }, new Control[] { Hchk_LMBTrayLayoutChange },
				new Control[] { Hchk_LMBTrayLayoutChangeDC }, new Control[] { Hlbl_TrayHoverMM, Hnud_TrayHoverMM });
			FunctionRows("Совместимость и обслуживание", "Compatibility and maintenance",
				new Control[] { Hchk_DontToggleMWexe }, new Control[] { Hchk_cmdbackfix }, new Control[] { Hchk_DisableMemFlush },
				new Control[] { Hlbl_AutoRestartMins, Hnud_AutoRestartMins });
			FunctionRows("Границы текста", "Text boundaries", new Control[] { Hlbl_SymbolClear, Htxt_SymbolClear });

			Card(tab_layouts, "Переключение раскладок", "Layout switching", chk_SwitchBetweenLayouts,
				chk_OneLayout, lbl_LayoutNum1, cbb_MainLayout1, lbl_LayoutNum2, cbb_MainLayout2,
				chk_EmulateLS, lbl_EmuType, cbb_EmulateType, chk_qwertz,
				lbl_LCTRLLALTTempLayout, txt_LCTRLLALTTempLayout, txt_LCtrlLAltBorder);
			Card(tab_layouts, "Назначение клавиш", "Key assignments");
			SettingsRows(tab_layouts, "Раскладка при удержании клавиши", "Layout while holding a key",
				new Control[] { Hlbl_LayoutModifier_1, Htxt_LayoutModifier_1 },
				new Control[] { Hlbl_LayoutModifier_2, Htxt_LayoutModifier_2 },
				new Control[] { Hlbl_LayoutModifier_D, Htxt_LayoutModifier_D },
				new Control[] { Hlbl_LayoutModifier_S, Htxt_LayoutModifier_S },
				new Control[] { layoutModifierTargetLabel, Htxt_LayoutModifier_S_LAYOUT });
			SettingsRows(tab_layouts, "Переназначение клавиш", "Key remapping",
				new Control[] { Hlbl_Redefines, Htxt_Redefines });
			Card(tab_persistent, "Условия переключения", "Switching conditions", chk_OnlyOnWindowChange, chk_ChangeLayoutOnlyOnce);
			Card(tab_persistent, null, null);
			SettingsRows(tab_appearence, "Оформление", "Theme", new Control[] { Hchk_DARK });
			Card(tab_appearence, "Индикаторы и язык", "Indicators and language", chk_LDMessages, chk_MouseTTAlways,
				cbb_Language, lbl_Language, chk_LangTTDiffLayoutColors, chk_LangTTCaretOnChange,
				chk_LangTTMouseOnChange, chk_LangTooltipCaret, chk_LangTooltipMouse);
			Card(tab_appearence, null, null);
			SettingsRows(tab_appearence, "Индикаторы в трее", "Tray indicators", new Control[] { Hchk_NCStray },
				new Control[] { Hlbl_NCS, Htxt_NCS });
			Card(tab_timings, "Интервалы обновления", "Refresh intervals", nud_LangTTMouseRefreshRate,
				lbl_LangTTMouseRefreshRate, nud_LangTTCaretRefreshRate, lbl_LangTTCaretRefreshRate,
				nud_DoubleHK2ndPressWaitTime, lbl_DoubleHK2ndPressWaitTime, nud_TrayFlagRefreshRate,
				lbl_FlagTrayRefreshRate, nud_ScrollLockRefreshRate, lbl_ScrollLockRefreshRate,
				nud_CapsLockRefreshRate, lbl_CapsLockRefreshRate);
			Card(tab_timings, "Выделение и вставка", "Selection and paste");
			SettingsRows(tab_timings, "Буфер обмена и задержки вставки", "Clipboard and paste delays",
				new Control[] { Hchk_ClipBackOnlyText }, new Control[] { Hchk_LibrePasteFixCASV },
				new Control[] { Hlbl___pasteKeyPressDelay, Hnud___pasteKeyPressDelay },
				new Control[] { Hlbl___pasteRestoreDelay, Hnud___pasteRestoreDelay });
			Card(tab_excluded, "Действия в исключениях", "Excluded actions", chk_Change1KeyL, chk_ConvSWL);
			Card(tab_excluded, null, null, programExclusionEditor);
			SettingsRows(tab_excluded, "Исключения для отдельных функций", "Feature-specific exclusions",
				new Control[] { Hlbl_OnlySnippetsExcluded, Htxt_OSnippetsExcluded },
				new Control[] { Hlbl_OnlyAutoSwitchExcluded, Htxt_OAutoSwitchExcluded });
			SettingsRows(tab_excluded, "Оверлеи", "Overlays", new Control[] { Hlbl_OverlayExcludedInterval, Hnud_OverlayExcludedInterval },
				new Control[] { Hlbl_OverlayExcluded, Htxt_OverlayExcluded });
			Card(tab_snippets, "Подстановка текста", "Text expansion", chk_Snippets, chk_SnippetsSpaceAfter,
				chk_SnippetsSwitchToGuessLayout, lbl_SnippetExpandKey, cbb_SnippetExpandKeys);
			Card(tab_snippets, "Редактор сниппетов", "Snippet editor", txt_Snippets, lnk_SnipOpen, lbl_SnippetsCount);
			lbl_ScrollPastContentSnippets.Visible = false;
			Card(tab_snippets, null, null);
			SettingsRows(tab_snippets, "Команды сниппетов", "Snippet commands",
				new Control[] { Hchk___selection }, new Control[] { Hchk___selection_nomouse },
				new Control[] { Hchk___setlayoutForce }, new Control[] { Hchk___setlayoutOnlyWM });
			lbl_AutoSwitchDependsOnSnippets.Dock = DockStyle.None;
			// The notice replaces the two master options when snippets are disabled.
			lbl_AutoSwitchDependsOnSnippets.Bounds = new Rectangle(chk_AutoSwitch.Left, chk_AutoSwitch.Top,
				SettingsPx(535), chk_AutoSwitch.Height);
			Card(tab_autoswitch, "Параметры замены", "Replacement options", chk_AutoSwitch,
				chk_AutoSwitchSpaceAfter, chk_AutoSwitchSwitchToGuessLayout, chk_ASUsePaste, lbl_AutoSwitchDependsOnSnippets);
			Card(tab_autoswitch, "Словарь", "Dictionary");
			SettingsRows(tab_autoswitch, "Дополнительные правила", "Advanced rules",
				new Control[] { Hlbl_ASEndSymbols, Htxt_ASEndSymbols },
				new Control[] { Hlbl_AutoSwitchHotkey, Htxt_AutoSwitchHotkeyStr },
				new Control[] { Hchk_ASIgnoreBack }, new Control[] { Hchk_ASIgnoreDel }, new Control[] { Hchk_ASIgnoreLS },
				new Control[] { Hlbl_AutoSwitchIngoreRules, Htxt_AutoSwitchIngoreRules },
				new Control[] { Hlbl_ASIgnoreTimeout, Hnud_ASIgnoreTimeout });
			lsb_Hotkeys.Width = grb_Hotkey.Width = SettingsPx(550);
			lsb_Hotkeys.Height = SettingsPx(195);
			Card(tab_hotkeys, null, null, lsb_Hotkeys);
			Card(tab_hotkeys, null, null, grb_Hotkey);
			SettingsRows(tab_hotkeys, "Смена регистра", "Cycle case", new Control[] { Hlbl_CycleCaseOrder, Htxt_CycleCaseOrder },
				new Control[] { Hchk_SaveBase }, new Control[] { Hchk_CycleCaseReset });
			SettingsRows(tab_hotkeys, "Повторное выделение", "Reselect converted text",
				new Control[] { Hlbl_ReselectCustoms, Htxt_ReselectCustoms });
			Card(tab_sounds, null, null, chk_EnableSnd);
			Card(tab_sounds, null, null, grb_Sound1);
			Card(tab_sounds, null, null, grb_Sound2);
			Card(tab_LangPanel, null, null, chk_DisplayLangPanel);
			Card(tab_LangPanel, null, null, grb_LPConfig);
			Card(tab_translator, null, null, chk_TrEnable, lbl_TrMethod, cbb_TrMethod);
			Card(tab_translator, null, null, grb_TrConfs);
			SettingsRows(tab_translator, "Копирование перевода", "Copy translation",
				new Control[] { Hlbl_AutoCopyTranslation, Htxt_AutoCopyTranslation });
			Card(tab_sync, "Подключение", "Connection", lbl_PDApiKey, txt_PDApiKey, lnk_PixelDrain, lnk_PixelDrainAPIKeyHowto);
			Card(tab_sync, null, null, grb_backup);
			Card(tab_sync, null, null, grb_restore);
			btn_CheckForUpdates.Dock = DockStyle.None;
			Card(tab_updates, null, null, btn_CheckForUpdates);
			Card(tab_updates, null, null, grb_MahouReleaseTitle, grb_DownloadUpdate, grb_ProxyConfig);
			Card(tab_about, null, null, txt_Help);
			Card(tab_about, "Ссылки и диагностика", "Links and diagnostics");
			tab_Hidden.Dispose();

			foreach (var panel in new [] { pan_KeySets, pan_TrSets, pan_NoConvertRules })
				panel.ControlAdded += delegate(object sender, ControlEventArgs e) { StyleSettingsControl(e.Control); };
			RefreshContentHeadings();
		}

		void FunctionRows(string russian, string english, params Control[][] rows) {
			SettingsRows(tab_functions, russian, english, rows);
		}

		void SettingsRows(TabPage page, string russian, string english, params Control[][] rows) {
			var controls = new List<Control>();
			int y = 0;
			foreach (var row in rows) {
				int x = 0;
				foreach (Control c in row) {
					if (c.Parent != page) {
						page.Controls.Add(c);
						c.TabIndex = controls.Count;
					}
					c.Location = new Point(x, y);
					x += c.Width + SettingsPx(8);
					controls.Add(c);
				}
				// Localized captions can change after the form has been built.
				Control[] siblings = row;
				for (int i = 0; i + 1 < siblings.Length; i++)
					siblings[i].SizeChanged += delegate {
						for (int j = 1; j < siblings.Length; j++)
							siblings[j].Left = siblings[j-1].Right + SettingsPx(8);
					};
				y += SettingsPx(30);
			}
			Card(page, russian, english, controls.ToArray());
		}

		void ResizeSettingsEditor(TextBox editor, int height) {
			int delta = height - editor.Height;
			if (delta == 0) return;
			var card = editor.Parent as SettingsCard;
			if (card == null) {
				editor.Height = height;
				return;
			}
			var page = (TabPage)card.Parent;
			int previousBottom = editor.Bottom;
			page.SuspendLayout();
			foreach (Control sibling in card.Controls)
				if (sibling.Top >= previousBottom) sibling.Top += delta;
			foreach (Control other in page.Controls)
				if (other.Top >= card.Bottom) other.Top += delta;
			editor.Height = height;
			card.Height += delta;
			page.ResumeLayout(true);
		}

		// Keep designer-defined horizontal relationships (including mutually exclusive controls).
		// Collapse unused vertical gaps when extracting several related rows from a longer page.
		void Card(TabPage page, string russian, string english, params Control[] members) {
			var controls = new List<Control>();
			int top = SettingsPx(6);
			foreach (Control c in page.Controls) {
				if (c is SettingsCard) top = Math.Max(top, c.Bottom + SettingsPx(9));
				else if (members.Length == 0 || Array.IndexOf(members, c) >= 0) controls.Add(c);
			}
			int inset = SettingsPx(12);
			var card = new SettingsCard {
				Russian = russian, English = english, Left = SettingsPx(4), Top = top,
				Width = pageViewport.Width - SystemInformation.VerticalScrollBarWidth - SettingsPx(8),
				TabIndex = top
			};
			page.Controls.Add(card);
			int y = inset;
			if (english != null) {
				card.Heading = new Label { AutoSize = true, Left = inset, Top = y, Font = sectionHeadingFont };
				card.Controls.Add(card.Heading);
				y += sectionHeadingFont.Height + SettingsPx(9);
			}
			var ordered = new List<Control>(controls);
			ordered.Sort(delegate(Control a, Control b) { return a.Top.CompareTo(b.Top); });
			int left = int.MaxValue;
			foreach (Control c in controls) left = Math.Min(left, c.Left);
			var locations = new Dictionary<Control, Point>();
			int lastBottom = 0, offset = 0, contentBottom = y;
			foreach (Control c in ordered) {
				if (locations.Count == 0) offset = y - c.Top;
				else if (c.Top >= lastBottom) {
					int gap = Math.Min(SettingsPx(12), Math.Max(SettingsPx(6), c.Top - lastBottom));
					offset = contentBottom + gap - c.Top;
				}
				var pos = new Point(inset + c.Left - left, c.Top + offset);
				locations.Add(c, pos);
				contentBottom = Math.Max(contentBottom, pos.Y + c.Height);
				lastBottom = Math.Max(lastBottom, c.Bottom);
			}
			foreach (Control c in controls) {
				card.Controls.Add(c);
				c.Location = locations[c];
				if (c == txt_Help || c == txt_Snippets || c == txt_AutoSwitchDictionary ||
					c == programExclusionEditor || c == lsb_Hotkeys || c == grb_Hotkey)
					c.Width = card.ClientSize.Width - c.Left - inset;
			}
			card.Height = contentBottom + inset;
		}

		Font sectionHeadingFont;
		void RefreshContentHeadings() {
			if (settingsSections == null) return;
			RefreshAdvancedSettingsLabels();
			foreach (TabPage page in tabs.TabPages)
				foreach (Control child in page.Controls) {
					var card = child as SettingsCard;
					if (card != null && card.Heading != null)
						card.Heading.Text = MMain.Lang == Languages.Russian ? card.Russian : card.English;
				}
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
			Hlbl_OnlySnippetsExcluded.Text = ru ? "Отключить сниппеты в процессах ( | )" : "Disable snippets in these processes ( | )";
			Hlbl_OnlyAutoSwitchExcluded.Text = ru ? "Отключить автозамену в процессах ( | )" : "Disable auto switch in these processes ( | )";
			Hlbl_OverlayExcluded.Text = ru ? "Оверлеи, отключающие переключатель ( | )" : "Overlays that disable the switcher ( | )";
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
			HelpMeUnderstand.SetToolTip(Hlbl_AutoSwitchIngoreRules, ru
				? "S — пробел, W — смена окна, M — клик мышью, C — перемещение курсора, L — смена раскладки, T — таймер."
				: "S — Space, W — window change, M — mouse click, C — caret movement, L — layout change, T — timer.");
			HelpMeUnderstand.SetToolTip(Hlbl_CycleCaseOrder, ru
				? "T — начальные заглавные, U — верхний, L — нижний, S — инверсия, R — случайный регистр, B — исходный текст."
				: "T — title, U — upper, L — lower, S — swap, R — random, B — original text.");
		}

		void StyleSettingsChildren(Control parent) {
			foreach (Control child in parent.Controls) StyleSettingsControl(child);
		}

		void StyleSettingsControl(Control control) {
			bool dark = Hchk_DARK.Checked;
			var paper = dark ? Color.FromArgb(51, 55, 60) : SystemColors.Window;
			var ink = dark ? Color.WhiteSmoke : SystemColors.WindowText;
			var field = dark ? Color.FromArgb(39, 43, 48) : Color.FromArgb(249, 250, 252);
			var button = control as Button;
			var link = control as LinkLabel;
			var box = control as TextBoxBase;
			var combo = control as ComboBox;
			if (control is SettingsGroup) ((SettingsGroup)control).HeadingFont = sectionHeadingFont;
			if (control is SettingsCard || control is GroupBox) {
				control.BackColor = paper;
				control.ForeColor = ink;
			} else if (button != null) {
				button.FlatStyle = FlatStyle.Flat;
				button.FlatAppearance.BorderColor = dark ? SystemColors.ControlDark : Color.FromArgb(185, 196, 209);
				if (button != btn_LPFore && button != btn_LPBack && button != btn_LPBorderColor &&
					button != btn_TrFG && button != btn_TrBG && button != btn_TrBorderC &&
					button != btn_LangTTForegroundColor && button != btn_LangTTBackgroundColor)
					button.BackColor = field;
			} else if (link != null) {
				link.LinkColor = dark ? Color.LightSkyBlue : settingsAccent;
				link.LinkBehavior = LinkBehavior.HoverUnderline;
			} else if (box != null || combo != null || control is ListBox || control is NumericUpDown) {
				if (control != txt_LCtrlLAltBorder && control.BackColor != Color.LightCoral) control.BackColor = field;
				control.ForeColor = ink;
				if (box != null && box.BorderStyle != BorderStyle.None) box.BorderStyle = BorderStyle.FixedSingle;
				if (combo != null) combo.FlatStyle = FlatStyle.Flat;
				if (control is NumericUpDown) ((NumericUpDown)control).BorderStyle = BorderStyle.FixedSingle;
			} else if (control.Name.StartsWith("H", StringComparison.Ordinal)) {
				control.BackColor = paper;
				control.ForeColor = ink;
			}
			if (control is Panel || control is GroupBox) StyleSettingsChildren(control);
		}
	}
}
