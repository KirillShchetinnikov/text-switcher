using System;
using System.Windows.Controls;

namespace Mahou {
	public partial class MahouUI {
		readonly TextBlock correctionModeLabel = new TextBlock();
		readonly ComboBox correctionMode = new ComboBox();
		readonly string[] correctionLabels = new string[4];

		void InitializeCorrectionSettings() {
			foreach (CorrectionMode mode in Enum.GetValues(typeof(CorrectionMode)))
				correctionMode.Items.Add(new ComboBoxItem { Tag = mode });
			correctionMode.SelectedIndex = 0;
		}

		void TranslateCorrectionSettings(bool ru) {
			correctionModeLabel.Text = ru ? "Способ вставки" : "Insertion method";
			correctionLabels[(int)CorrectionMode.Automatic] = ru ? "Автоматический" : "Automatic";
			correctionLabels[(int)CorrectionMode.Clipboard] = ru ? "Буфер обмена" : "Clipboard";
			correctionLabels[(int)CorrectionMode.Keyboard] = ru ? "Имитация клавиатуры" : "Simulated keystrokes";
			correctionLabels[(int)CorrectionMode.Unicode] = "Unicode";
			foreach (ComboBoxItem item in correctionMode.Items)
				item.Content = correctionLabels[(int)(CorrectionMode)item.Tag];
		}

		void LoadCorrectionSettings() {
			var config = MMain.MyConfs;
			var mode = CorrectionModes.Read(config.Read("AutoSwitch", "InsertMode"), config.Read("AutoSwitch", "UsePaste"));
			correctionMode.SelectedIndex = (int)mode;
			KMHook.DefaultCorrectionMode = mode;
		}

		void SaveCorrectionSettings() {
			var mode = (CorrectionMode)correctionMode.SelectedIndex;
			MMain.MyConfs.Write("AutoSwitch", "InsertMode", mode.ToString());
			// Older releases only understand the clipboard switch.
			MMain.MyConfs.Write("AutoSwitch", "UsePaste", (mode == CorrectionMode.Clipboard).ToString());
		}
	}
}
