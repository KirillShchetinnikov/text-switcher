using System;
using System.Drawing;
using System.Windows.Forms;

namespace Mahou {
	public partial class MahouUI {
		internal sealed class SettingsPalette {
			public readonly bool HighContrast = SystemInformation.HighContrast;
			public readonly Color Canvas, Sidebar, Surface, Field, Border, Outline, Text, Muted;
			public readonly Color Accent, OnAccent, Selection, Hover, Pressed, Warning;

			public SettingsPalette(bool dark) {
				if (HighContrast) {
					Canvas = Sidebar = Surface = Field = SystemColors.Window;
					Border = Outline = Text = SystemColors.WindowText;
					Muted = SystemColors.GrayText;
					Accent = Selection = Hover = Pressed = SystemColors.Highlight;
					OnAccent = SystemColors.HighlightText;
					Warning = Text;
					return;
				}
				Canvas = Shade(dark, 0xF5F7FB, 0x1C2027);
				Sidebar = Shade(dark, 0xEDF1F7, 0x171B21);
				Surface = Shade(dark, 0xFFFFFF, 0x252A33);
				Field = Shade(dark, 0xF8FAFD, 0x1D222B);
				Border = Shade(dark, 0xDCE3ED, 0x394251);
				Outline = Shade(dark, 0x778497, 0x8190A5);
				Text = Shade(dark, 0x182338, 0xF1F4F9);
				Muted = Shade(dark, 0x54637A, 0xA7B3C5);
				Accent = Shade(dark, 0x005CB9, 0x83B9FC);
				OnAccent = Shade(dark, 0xFFFFFF, 0x101A29);
				Selection = Shade(dark, 0xDDEBFC, 0x2C405B);
				Hover = Shade(dark, 0xECF3FC, 0x313B4A);
				Pressed = Shade(dark, 0xDCE8F7, 0x3C4B62);
				Warning = Shade(dark, 0xB42318, 0xFF9A92);
			}

			static Color Shade(bool dark, int light, int night) {
				return Color.FromArgb(unchecked((int)0xFF000000) | (dark ? night : light));
			}
		}
	}
}
