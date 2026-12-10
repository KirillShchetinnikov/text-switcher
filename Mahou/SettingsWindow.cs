using System;
using System.Drawing;
using System.Windows.Forms;

namespace Mahou {
	public partial class MahouUI {
		readonly Color settingsAccent = Color.FromArgb(0, 95, 184);
		ListBox settingsSections;
		Label sectionTitle;
		Panel pageViewport;
		Font sectionIcons;
		readonly string[] sectionGlyphs = {
			"\uE713", "\uE765", "\uE72E", "\uE790", "\uE823", "\uE8D0", "\uE8A5", "\uE895",
			"\uE92E", "\uE767", "\uE8A1", "\uE774", "\uE72C", "\uE777", "\uE946"
		};

		int SettingsPx(int value) {
			return (int)Math.Round(value * Font.Height / 15.0);
		}

		void BuildSettingsWindow() {
			SuspendLayout();
			int sidebar = SettingsPx(198);
			int margin = SettingsPx(18);
			ClientSize = new Size(sidebar + SettingsPx(646), SettingsPx(540));
			settingsSections = new ListBox {
				BorderStyle = BorderStyle.None, IntegralHeight = false, TabIndex = 0,
				DrawMode = DrawMode.OwnerDrawFixed, ItemHeight = SettingsPx(29),
				DisplayMember = "Text", AccessibleName = Text,
				Bounds = new Rectangle(SettingsPx(8), margin, sidebar - SettingsPx(16), ClientSize.Height - SettingsPx(70))
			};
			Controls.Add(settingsSections);
			sectionIcons = new Font("Segoe MDL2 Assets", 10);
			settingsSections.Disposed += delegate { sectionIcons.Dispose(); };
			sectionTitle = new Label {
				AutoEllipsis = true, Font = new Font(Font.FontFamily, 17, FontStyle.Bold),
				Location = new Point(sidebar + margin, margin), Size = new Size(SettingsPx(555), SettingsPx(39))
			};
			Controls.Add(sectionTitle);
			pageViewport = new Panel {
				TabIndex = 1, Bounds = new Rectangle(sidebar + margin, SettingsPx(66), SettingsPx(610), SettingsPx(410))
			};
			Controls.Add(pageViewport);
			pageViewport.Controls.Add(tabs);
			// Clip the native tab strip. TabPages retain keyboard traversal and selection events.
			Rectangle display = tabs.DisplayRectangle;
			tabs.SetBounds(-display.Left, -display.Top, pageViewport.Width + tabs.Width - display.Width,
				pageViewport.Height + tabs.Height - display.Height);
			// The designer page supplies controls that BuildSettingsContent moves into other sections.
			tabs.TabPages.Remove(tab_Hidden);
			foreach (TabPage page in tabs.TabPages) {
				settingsSections.Items.Add(page);
				page.TextChanged += delegate { RefreshSectionTitle(); };
			}
			settingsSections.DrawItem += DrawSection;
			settingsSections.SelectedIndexChanged += delegate {
				if (settingsSections.SelectedIndex >= 0) tabs.SelectedIndex = settingsSections.SelectedIndex;
			};
			tabs.SelectedIndexChanged += delegate { RefreshSectionTitle(); };
			RefreshSectionTitle();
			Button[] buttons = { btn_OK, btn_Cancel, btn_Apply };
			for (int i = 0; i < buttons.Length; i++) {
				Button button = buttons[i];
				button.SetBounds(ClientSize.Width - margin - SettingsPx(306 - i * 104),
					ClientSize.Height - SettingsPx(46), SettingsPx(98), SettingsPx(32));
				button.FlatStyle = FlatStyle.Flat;
				button.TabIndex = 2 + i;
			}
			lsb_Hotkeys.IntegralHeight = false;
			lsb_Hotkeys.SetBounds(0, 0, pageViewport.Width, SettingsPx(250));
			lsb_Hotkeys.DrawMode = DrawMode.OwnerDrawFixed;
			lsb_Hotkeys.ItemHeight = SettingsPx(32);
			lsb_Hotkeys.BorderStyle = BorderStyle.None;
			lsb_Hotkeys.DrawItem += DrawShortcut;
			grb_Hotkey.SetBounds(0, SettingsPx(256), pageViewport.Width, SettingsPx(146));
			chk_HotKeyEnabled.Location = new Point(margin, SettingsPx(23));
			chk_DoubleHotkey.Location = new Point(margin, SettingsPx(50));
			chk_WinInHotKey.Location = new Point(margin, SettingsPx(88));
			txt_Hotkey.SetBounds(SettingsPx(72), SettingsPx(86), SettingsPx(175), SettingsPx(26));
			lbl_HotkeyHelp.SetBounds(SettingsPx(262), SettingsPx(23), SettingsPx(283), SettingsPx(114));
			BuildSettingsContent();
			ApplySettingsColors();
			ResumeLayout(true);
		}

		void RefreshSectionTitle() {
			if (tabs.SelectedTab == null) return;
			sectionTitle.Text = tabs.SelectedTab.Text;
			settingsSections.SelectedIndex = tabs.SelectedIndex;
			settingsSections.Invalidate();
		}

		void ApplySettingsColors() {
			if (settingsSections == null) return;
			bool dark = Hchk_DARK.Checked;
			Color surface = dark ? Color.FromArgb(49, 52, 56) : SystemColors.Window;
			Color ink = dark ? Color.WhiteSmoke : SystemColors.WindowText;
			BackColor = surface;
			ForeColor = ink;
			settingsSections.BackColor = dark ? Color.FromArgb(39, 42, 46) : Color.FromArgb(243, 245, 248);
			settingsSections.ForeColor = ink;
			foreach (TabPage page in tabs.TabPages) {
				page.UseVisualStyleBackColor = false;
				page.BackColor = dark ? Color.FromArgb(38, 41, 46) : Color.FromArgb(245, 247, 250);
				page.ForeColor = ink;
				StyleSettingsChildren(page);
			}
			foreach (Button button in new [] { btn_OK, btn_Cancel, btn_Apply }) {
				button.BackColor = button == btn_OK ? settingsAccent : surface;
				button.ForeColor = button == btn_OK ? Color.White : ink;
				button.FlatAppearance.BorderColor = button == btn_OK ? settingsAccent : SystemColors.ControlDark;
			}
			Invalidate(true);
		}

		Color RowColor(bool selected, Color normal) {
			if (!selected) return normal;
			return Hchk_DARK.Checked ? Color.FromArgb(47, 74, 101) : Color.FromArgb(224, 238, 251);
		}

		void DrawSection(object sender, DrawItemEventArgs e) {
			if (e.Index < 0 || e.Index >= settingsSections.Items.Count) return;
			bool selected = e.Index == settingsSections.SelectedIndex;
			using (var fill = new SolidBrush(RowColor(selected, settingsSections.BackColor)))
				e.Graphics.FillRectangle(fill, e.Bounds);
			if (selected) {
				using (var accent = new SolidBrush(settingsAccent))
					e.Graphics.FillRectangle(accent, e.Bounds.Left, e.Bounds.Top + SettingsPx(5), SettingsPx(3), e.Bounds.Height - SettingsPx(10));
			}
			var row = Rectangle.Inflate(e.Bounds, -SettingsPx(12), 0);
			if (sectionIcons.Name == "Segoe MDL2 Assets" && e.Index < sectionGlyphs.Length) {
				TextRenderer.DrawText(e.Graphics, sectionGlyphs[e.Index], sectionIcons, row, selected ? settingsAccent : ForeColor,
					TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
				row.X += SettingsPx(24);
				row.Width -= SettingsPx(24);
			}
			TextRenderer.DrawText(e.Graphics, ((TabPage)settingsSections.Items[e.Index]).Text, Font, row, ForeColor,
				TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
			e.DrawFocusRectangle();
		}

		void DrawShortcut(object sender, DrawItemEventArgs e) {
			if (e.Index < 0 || e.Index >= lsb_Hotkeys.Items.Count) return;
			var row = e.Bounds;
			using (var fill = new SolidBrush(RowColor(e.Index == lsb_Hotkeys.SelectedIndex, lsb_Hotkeys.BackColor)))
				e.Graphics.FillRectangle(fill, row);
			e.Graphics.DrawLine(SystemPens.ControlLight, row.Left, row.Bottom - 1, row.Right, row.Bottom - 1);
			var label = Rectangle.Inflate(row, -SettingsPx(8), 0);
			label.Width -= SettingsPx(178);
			var flags = TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
			TextRenderer.DrawText(e.Graphics, lsb_Hotkeys.Items[e.Index].ToString(), Font, label, ForeColor, flags);
			ReadHotkey(e.Index, delegate(bool enabled, bool twice, string mods, int key) {
				mods = mods ?? "";
				string keys = HotkeyReadable(mods, (Keys)key, true, twice, false);
				if (mods.Contains("Win")) keys = keys.Length == 0 ? "Win" : "Win + " + keys;
				if (keys.Length == 0) keys = "—";
				int width = Math.Min(SettingsPx(170), TextRenderer.MeasureText(keys, Font).Width + SettingsPx(12));
				var badge = new Rectangle(label.Right + SettingsPx(6), row.Top + SettingsPx(4), width, row.Height - SettingsPx(9));
				e.Graphics.DrawRectangle(SystemPens.ControlDark, badge);
				TextRenderer.DrawText(e.Graphics, keys, Font, badge, enabled ? ForeColor : SystemColors.GrayText,
					flags | TextFormatFlags.HorizontalCenter);
			});
			e.DrawFocusRectangle();
		}
	}
}
