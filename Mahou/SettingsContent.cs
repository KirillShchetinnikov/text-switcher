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

		void BuildSettingsContent() {
			sectionHeadingFont = new Font(Font, FontStyle.Bold);
			Disposed += delegate { sectionHeadingFont.Dispose(); };
			foreach (TabPage page in tabs.TabPages) {
				page.AutoScroll = true;
				page.AutoScrollPosition = Point.Empty;
			}
			// Each row uses the same controls and event handlers as the original form.
			FunctionRows("Запуск и значок в трее", "Startup and tray",
				new Control[] { chk_AutoStart, lbl_LinkExist, lbl_TaskExist, lbl_AutoStartArrow, cbb_AutostartType },
				new Control[] { chk_TrayIcon }, new Control[] { lbl_TrayDislpayType, cbb_TrayDislpayType },
				new Control[] { chk_StartupUpdatesCheck }, new Control[] { chk_SilentUpdate });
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

			Card(tab_layouts, "Переключение раскладок", "Layout switching", chk_SwitchBetweenLayouts,
				chk_OneLayout, lbl_LayoutNum1, cbb_MainLayout1, lbl_LayoutNum2, cbb_MainLayout2,
				chk_EmulateLS, lbl_EmuType, cbb_EmulateType, chk_qwertz,
				lbl_LCTRLLALTTempLayout, txt_LCTRLLALTTempLayout, txt_LCtrlLAltBorder);
			Card(tab_layouts, "Назначение клавиш", "Key assignments");
			Card(tab_persistent, "Условия переключения", "Switching conditions", chk_OnlyOnWindowChange, chk_ChangeLayoutOnlyOnce);
			Card(tab_persistent, null, null);
			Card(tab_appearence, "Индикаторы и язык", "Indicators and language", chk_LDMessages, chk_MouseTTAlways,
				cbb_Language, lbl_Language, chk_LangTTDiffLayoutColors, chk_LangTTCaretOnChange,
				chk_LangTTMouseOnChange, chk_LangTooltipCaret, chk_LangTooltipMouse);
			Card(tab_appearence, null, null);
			Card(tab_timings, "Интервалы обновления", "Refresh intervals", nud_LangTTMouseRefreshRate,
				lbl_LangTTMouseRefreshRate, nud_LangTTCaretRefreshRate, lbl_LangTTCaretRefreshRate,
				nud_DoubleHK2ndPressWaitTime, lbl_DoubleHK2ndPressWaitTime, nud_TrayFlagRefreshRate,
				lbl_FlagTrayRefreshRate, nud_ScrollLockRefreshRate, lbl_ScrollLockRefreshRate,
				nud_CapsLockRefreshRate, lbl_CapsLockRefreshRate);
			Card(tab_timings, "Выделение и вставка", "Selection and paste");
			Card(tab_excluded, "Действия в исключениях", "Excluded actions", chk_Change1KeyL, chk_ConvSWL);
			Card(tab_excluded, null, null);
			Card(tab_snippets, "Подстановка текста", "Text expansion", chk_Snippets, chk_SnippetsSpaceAfter,
				chk_SnippetsSwitchToGuessLayout, lbl_SnippetExpandKey, cbb_SnippetExpandKeys);
			Card(tab_snippets, "Редактор сниппетов", "Snippet editor", txt_Snippets, lnk_SnipOpen, lbl_SnippetsCount);
			lbl_ScrollPastContentSnippets.Visible = false;
			Card(tab_snippets, null, null);
			lbl_AutoSwitchDependsOnSnippets.Dock = DockStyle.None;
			// The notice replaces the two master options when snippets are disabled.
			lbl_AutoSwitchDependsOnSnippets.Bounds = new Rectangle(chk_AutoSwitch.Left, chk_AutoSwitch.Top,
				SettingsPx(535), chk_AutoSwitch.Height);
			Card(tab_autoswitch, "Параметры замены", "Replacement options", chk_AutoSwitch,
				chk_AutoSwitchSpaceAfter, chk_AutoSwitchSwitchToGuessLayout, chk_ASUsePaste, lbl_AutoSwitchDependsOnSnippets);
			Card(tab_autoswitch, "Словарь", "Dictionary");
			lsb_Hotkeys.Width = grb_Hotkey.Width = SettingsPx(550);
			lsb_Hotkeys.Height = SettingsPx(195);
			Card(tab_hotkeys, null, null, lsb_Hotkeys);
			Card(tab_hotkeys, null, null, grb_Hotkey);
			Card(tab_sounds, null, null, chk_EnableSnd);
			Card(tab_sounds, null, null, grb_Sound1);
			Card(tab_sounds, null, null, grb_Sound2);
			Card(tab_LangPanel, null, null, chk_DisplayLangPanel);
			Card(tab_LangPanel, null, null, grb_LPConfig);
			Card(tab_translator, null, null, chk_TrEnable, lbl_TrMethod, cbb_TrMethod);
			Card(tab_translator, null, null, grb_TrConfs);
			Card(tab_sync, "Подключение", "Connection", lbl_PDApiKey, txt_PDApiKey, lnk_PixelDrain, lnk_PixelDrainAPIKeyHowto);
			Card(tab_sync, null, null, grb_backup);
			Card(tab_sync, null, null, grb_restore);
			btn_CheckForUpdates.Dock = DockStyle.None;
			Card(tab_updates, null, null, btn_CheckForUpdates, lbl_UpdateChannel, cbb_UpdatesChannel);
			Card(tab_updates, null, null, grb_MahouReleaseTitle, grb_DownloadUpdate, grb_ProxyConfig);
			Card(tab_about, null, null, txt_Help);
			Card(tab_about, "Ссылки и диагностика", "Links and diagnostics");
			Hlbl_scrollpastcontent.Visible = false;
			Card(tab_Hidden, "Буфер обмена и выделение", "Clipboard and selection", Hchk___selection, Hchk___selection_nomouse,
				Hchk_ClipBackOnlyText, Hchk_LibrePasteFixCASV, Hlbl___pasteKeyPressDelay, Hnud___pasteKeyPressDelay,
				Hlbl___pasteRestoreDelay, Hnud___pasteRestoreDelay);
			Card(tab_Hidden, "Правила автозамены", "Auto-switch rules", Hlbl_OnlyAutoSwitchExcluded, Htxt_OAutoSwitchExcluded,
				Hlbl_AutoSwitchHotkey, Htxt_AutoSwitchHotkeyStr, Hlbl_AutoSwitchIngoreRules, Htxt_AutoSwitchIngoreRules,
				Hchk_ASIgnoreBack, Hchk_ASIgnoreDel, Hchk_ASIgnoreLS, Hlbl_ASIgnoreTimeout, Hnud_ASIgnoreTimeout,
				Hlbl_ASEndSymbols, Htxt_ASEndSymbols);
			Card(tab_Hidden, "Модификаторы раскладки", "Layout modifiers", Hlbl_LayoutModifier_1, Htxt_LayoutModifier_1,
				Hlbl_LayoutModifier_2, Htxt_LayoutModifier_2, Hlbl_LayoutModifier_D, Htxt_LayoutModifier_D,
				Hlbl_LayoutModifier_S, Htxt_LayoutModifier_S, Htxt_LayoutModifier_S_LAYOUT);
			Card(tab_Hidden, "Другие параметры", "Other options");

			foreach (var panel in new [] { pan_KeySets, pan_TrSets, pan_NoConvertRules })
				panel.ControlAdded += delegate(object sender, ControlEventArgs e) { StyleSettingsControl(e.Control); };
			RefreshContentHeadings();
		}

		void FunctionRows(string russian, string english, params Control[][] rows) {
			var controls = new List<Control>();
			int y = 0;
			foreach (var row in rows) {
				int x = 0;
				foreach (Control c in row) {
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
			Card(tab_functions, russian, english, controls.ToArray());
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
					c == txt_ExcludedPrograms || c == lsb_Hotkeys || c == grb_Hotkey)
					c.Width = card.ClientSize.Width - c.Left - inset;
			}
			card.Height = contentBottom + inset;
		}

		Font sectionHeadingFont;
		void RefreshContentHeadings() {
			if (settingsSections == null) return;
			foreach (TabPage page in tabs.TabPages)
				foreach (Control child in page.Controls) {
					var card = child as SettingsCard;
					if (card != null && card.Heading != null)
						card.Heading.Text = MMain.Lang == Languages.Russian ? card.Russian : card.English;
				}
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
