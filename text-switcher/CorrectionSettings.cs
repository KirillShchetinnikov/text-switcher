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
		readonly TextBlock correctionModeLabel = new TextBlock();
		readonly ComboBox correctionMode = new ComboBox();
		readonly string[] correctionLabels = new string[4];

		readonly ObservableCollection<CorrectionProgram> correctionPrograms = new ObservableCollection<CorrectionProgram>();
		DataGrid correctionGrid;
		ProgramPickerButtons correctionPicker;

		sealed class CorrectionProgram {
			internal string Name;
			public string ProgramName { get { return Name + ".exe"; } }
			public int ModeIndex { get; set; }
		}

		void InitializeCorrectionSettings() {
			foreach (CorrectionMode mode in Enum.GetValues(typeof(CorrectionMode)))
				correctionMode.Items.Add(new ComboBoxItem { Tag = mode });
			correctionMode.SelectedIndex = 0;
			correctionGrid = CreateProgramGrid(correctionPrograms, "ProgramName", 210);
			correctionGrid.RowHeight = Double.NaN;
			correctionGrid.MinRowHeight = 42;
			correctionPicker = new ProgramPickerButtons(this, correctionGrid, AddCorrectionProgram, RemoveCorrectionProgram);
		}

		void AddCorrectionProgram(string executable) {
			var name = ProgramExclusions.GetProcessName(executable);
			if (name == null) return;
			var row = FindCorrectionProgram(name);
			if (row == null) {
				row = new CorrectionProgram { Name = name, ModeIndex = correctionMode.SelectedIndex };
				correctionPrograms.Add(row);
			}
			correctionGrid.SelectedItem = row;
			correctionGrid.ScrollIntoView(row);
			correctionGrid.Focus();
		}

		CorrectionProgram FindCorrectionProgram(string name) {
			return correctionPrograms.FirstOrDefault(row => String.Equals(row.Name, name, StringComparison.OrdinalIgnoreCase));
		}

		void RemoveCorrectionProgram() {
			int index = correctionGrid.SelectedIndex;
			if (index < 0) return;
			correctionPrograms.RemoveAt(index);
			correctionGrid.SelectedIndex = Math.Min(index, correctionPrograms.Count - 1);
			correctionGrid.Focus();
		}

		void TranslateCorrectionSettings(bool ru) {
			correctionModeLabel.Text = ru ? "Способ вставки" : "Insertion method";
			correctionLabels[(int)CorrectionMode.Automatic] = ru ? "Автоматический" : "Automatic";
			correctionLabels[(int)CorrectionMode.Clipboard] = ru ? "Буфер обмена" : "Clipboard";
			correctionLabels[(int)CorrectionMode.Keyboard] = ru ? "Имитация клавиатуры" : "Simulated keystrokes";
			correctionLabels[(int)CorrectionMode.Unicode] = "Unicode";
			foreach (ComboBoxItem item in correctionMode.Items)
				item.Content = correctionLabels[(int)(CorrectionMode)item.Tag];

			correctionPicker.RefreshLabels();
			AutomationProperties.SetName(correctionGrid, ru ? "Способ вставки для программ" : "Insertion by application");
			correctionGrid.Columns[0].Header = MMain.Lang[Languages.Element.ExclusionProgramColumn];
			var selector = new FrameworkElementFactory(typeof(ComboBox));
			selector.SetValue(ComboBox.ItemsSourceProperty, correctionLabels.ToArray());
			selector.SetValue(ComboBox.IsSynchronizedWithCurrentItemProperty, false);
			selector.AddHandler(UIElement.GotKeyboardFocusEvent, new System.Windows.Input.KeyboardFocusChangedEventHandler(
				(sender, _) => correctionGrid.SelectedItem = ((ComboBox)sender).DataContext));
			selector.SetBinding(AutomationProperties.NameProperty, new Binding("ProgramName"));
			selector.SetBinding(ComboBox.SelectedIndexProperty, new Binding("ModeIndex") {
				Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged
			});
			if (correctionGrid.Columns.Count > 1) correctionGrid.Columns.RemoveAt(1);
			correctionGrid.Columns.Add(new DataGridTemplateColumn {
				Header = correctionModeLabel.Text, CellTemplate = new DataTemplate { VisualTree = selector },
				Width = new DataGridLength(1, DataGridLengthUnitType.Star), MinWidth = 210
			});
		}

		void LoadCorrectionSettings() {
			var config = MMain.MyConfs;
			var mode = CorrectionModes.Read(config.Read("AutoSwitch", "InsertMode"), config.Read("AutoSwitch", "UsePaste"));
			correctionMode.SelectedIndex = (int)mode;
			KMHook.DefaultCorrectionMode = mode;
			var selected = correctionGrid.SelectedItem as CorrectionProgram;
			var rules = CorrectionModes.ReadPrograms(config.Read("AutoSwitch", "ProgramInsertModes"));
			KMHook.ProgramCorrectionModes = rules;
			correctionPrograms.Clear();
			foreach (var pair in rules)
				correctionPrograms.Add(new CorrectionProgram { Name = pair.Key, ModeIndex = (int)pair.Value });
			if (selected != null) correctionGrid.SelectedItem = FindCorrectionProgram(selected.Name);
		}

		string SaveCorrectionPrograms() {
			return CorrectionModes.WritePrograms(correctionPrograms.Select(row =>
				new KeyValuePair<string, CorrectionMode>(row.Name, (CorrectionMode)row.ModeIndex)));
		}

		void SaveCorrectionSettings() {
			var mode = (CorrectionMode)correctionMode.SelectedIndex;
			MMain.MyConfs.Write("AutoSwitch", "InsertMode", mode.ToString());
			MMain.MyConfs.Write("AutoSwitch", "ProgramInsertModes", SaveCorrectionPrograms());
			// Older releases only understand the clipboard switch.
			MMain.MyConfs.Write("AutoSwitch", "UsePaste", (mode == CorrectionMode.Clipboard).ToString());
		}
	}
}
