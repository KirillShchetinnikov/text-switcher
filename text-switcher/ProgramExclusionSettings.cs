using System;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Input;
using Timer = System.Windows.Forms.Timer;

namespace Mahou {
	public partial class MahouUI {
		StackPanel programExclusionEditor;
		TextBlock excludedProgramsLabel;
		DataGrid excludedProgramsGrid;
		ProgramPickerButtons exclusionPicker;
		readonly ObservableCollection<ExclusionRow> excludedPrograms = new ObservableCollection<ExclusionRow>();
		readonly ExcludedFeatures[] exclusionColumns = {
			ExcludedFeatures.Conversion, ExcludedFeatures.Hotkeys, ExcludedFeatures.LayoutKeys, ExcludedFeatures.Snippets,
			ExcludedFeatures.AutoSwitch, ExcludedFeatures.CaretIndicator, ExcludedFeatures.Overlay
		};

		sealed class ExclusionRow {
			internal ProgramExclusions.Entry Entry { get; private set; }
			ExcludedFeatures features;

			internal ExclusionRow(ProgramExclusions.Entry entry) {
				Entry = entry;
				features = entry.Features;
			}

			public string ProgramName { get { return Entry.ToString(); } }

			public bool this[string name] {
				get { return (features & Feature(name)) != 0; }
				set {
					var flag = Feature(name);
					features = value ? features | flag : features & ~flag;
				}
			}

			static ExcludedFeatures Feature(string name) {
				return (ExcludedFeatures)Enum.Parse(typeof(ExcludedFeatures), name);
			}

			internal ProgramExclusions.Entry Read() {
				return new ProgramExclusions.Entry(Entry.ProcessName, features, Entry.LegacyFeatures);
			}
		}

		void InitializeProgramExclusionEditor() {
			excludedProgramsLabel = new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 8) };
			excludedProgramsGrid = CreateProgramGrid(excludedPrograms, "ProgramName", 235);
			foreach (var feature in exclusionColumns) {
				var checkbox = new FrameworkElementFactory(typeof(CheckBox));
				checkbox.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
				checkbox.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
				checkbox.SetBinding(System.Windows.Controls.Primitives.ToggleButton.IsCheckedProperty,
					new Binding("[" + feature + "]") { Mode = BindingMode.TwoWay, UpdateSourceTrigger = UpdateSourceTrigger.PropertyChanged });
				checkbox.SetBinding(AutomationProperties.NameProperty,
					new Binding("Column.Header.Text") { RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(DataGridCell), 1) });
				checkbox.SetBinding(FrameworkElement.ToolTipProperty,
					new Binding {
						Path = new PropertyPath("Column.Header.(0)", AutomationProperties.HelpTextProperty),
						RelativeSource = new RelativeSource(RelativeSourceMode.FindAncestor, typeof(DataGridCell), 1)
					});
				checkbox.AddHandler(UIElement.PreviewMouseLeftButtonDownEvent, new MouseButtonEventHandler(SelectExclusionCheckBox));
				excludedProgramsGrid.Columns.Add(new DataGridTemplateColumn {
					Width = new DataGridLength(1, DataGridLengthUnitType.Star), MinWidth = 66,
					CellTemplate = new DataTemplate { VisualTree = checkbox }
				});
			}
			AutomationProperties.SetLabeledBy(excludedProgramsGrid, excludedProgramsLabel);
			exclusionPicker = new ProgramPickerButtons(this, excludedProgramsGrid,
				executable => AddProgramExclusion(ProgramExclusions.FromExecutableName(executable)), RemoveSelectedProgram);
			programExclusionEditor = new StackPanel();
			programExclusionEditor.Children.Add(excludedProgramsLabel);
			programExclusionEditor.Children.Add(excludedProgramsGrid);
			programExclusionEditor.Children.Add(exclusionPicker.Panel);
		}

		static DataGrid CreateProgramGrid(System.Collections.IEnumerable programs, string nameBinding, double height) {
			var grid = new DataGrid {
				Height = height, ItemsSource = programs, AutoGenerateColumns = false, IsReadOnly = true,
				CanUserAddRows = false, CanUserDeleteRows = false, CanUserResizeRows = false, CanUserReorderColumns = false,
				CanUserSortColumns = false, HeadersVisibility = DataGridHeadersVisibility.Column, RowHeaderWidth = 0,
				SelectionMode = DataGridSelectionMode.Single, SelectionUnit = DataGridSelectionUnit.FullRow
			};
			grid.Columns.Add(new DataGridTextColumn {
				Binding = new Binding(nameBinding), Width = new DataGridLength(1, DataGridLengthUnitType.Star), MinWidth = 122
			});
			return grid;
		}

		sealed class ProgramPickerButtons {
			readonly Button fromProcesses = new Button();
			readonly Button fromFile = new Button();
			readonly Button manual = new Button();
			readonly Button remove = new Button { IsEnabled = false };
			internal readonly WrapPanel Panel;

			internal ProgramPickerButtons(MahouUI ui, DataGrid grid, Action<string> addProgram, Action removeProgram) {
				Panel = Row(fromProcesses, fromFile, manual, remove);
				fromProcesses.Click += (_, __) => addProgram(ui.PickRunningExecutable());
				fromFile.Click += (_, __) => addProgram(ui.PickExecutable());
				manual.Click += (_, __) => addProgram(ui.PickManualExecutable());
				remove.Click += (_, __) => removeProgram();
				grid.SelectionChanged += (_, __) => remove.IsEnabled = grid.SelectedItem != null;
				grid.PreviewKeyDown += (_, e) => {
					if (e.Key != Key.Delete) return;
					removeProgram();
					e.Handled = true;
				};
			}

			internal void RefreshLabels() {
				var lang = MMain.Lang;
				fromProcesses.Content = lang[Languages.Element.ExclusionFromProcesses];
				fromFile.Content = lang[Languages.Element.ExclusionFromFile];
				manual.Content = lang[Languages.Element.ExclusionManual];
				remove.Content = lang[Languages.Element.ExclusionRemove];
			}
		}

		void SelectExclusionCheckBox(object sender, MouseButtonEventArgs e) {
			excludedProgramsGrid.SelectedItem = ((CheckBox)sender).DataContext;
		}

		void RefreshProgramExclusionLabels() {
			var lang = MMain.Lang;
			excludedProgramsLabel.Text = lang[Languages.Element.ExcludedPrograms];
			var headers = new[] {
				Languages.Element.ExclusionProgramColumn, Languages.Element.ExclusionConversionColumn,
				Languages.Element.ExclusionHotkeysColumn, Languages.Element.ExclusionLayoutKeysColumn,
				Languages.Element.ExclusionSnippetsColumn, Languages.Element.ExclusionAutoSwitchColumn,
				Languages.Element.ExclusionCaretColumn, Languages.Element.ExclusionOverlayColumn
			};
			for (int index = 0; index < headers.Length; index++) {
				var header = new TextBlock { Text = lang[headers[index]], TextWrapping = TextWrapping.Wrap };
				excludedProgramsGrid.Columns[index].Header = header;
			}
			ExclusionHeaderHint(1, Languages.Element.TT_AllowConvertSWL);
			ExclusionHeaderHint(2, Languages.Element.TT_ExclusionHotkeys);
			ExclusionHeaderHint(3, Languages.Element.TT_Change1KeyLayoutInExcluded);
			ExclusionHeaderHint(6, Languages.Element.TT_ExclusionCaret);
			ExclusionHeaderHint(7, Languages.Element.TT_ExclusionOverlay);
			exclusionPicker.RefreshLabels();
		}

		void ExclusionHeaderHint(int column, Languages.Element hint) {
			SettingsControls.SetToolTip((TextBlock)excludedProgramsGrid.Columns[column].Header, MMain.Lang[hint]);
		}

		void LoadProgramExclusions() {
			var config = MMain.MyConfs;
			var previousFeatures = ProgramExclusions.DefaultFeatures;
			if (config.ReadBool("Timings", "ConvertSWLinExcl"))
				previousFeatures &= ~ExcludedFeatures.Conversion;
			if (!config.ReadBool("Timings", "ChangeLayoutInExcluded"))
				previousFeatures |= ExcludedFeatures.LayoutKeys;
			if (config.ReadBool("Timings", "ExcludeCaretLD"))
				previousFeatures |= ExcludedFeatures.CaretIndicator;
			var programs = ProgramExclusions.Read(config.Read("Timings", "ExcludedPrograms"), previousFeatures,
				config.Read("Hidden", "onlySnippetsExcluded"), config.Read("Hidden", "onlyAutoSwitchExcluded"),
				config.Read("Hidden", "OverlayExcluded"));
			KMHook.ApplyProgramExclusions(programs);
			ConfigureOverlayExclusions(programs.HasOverlay);
			var selected = excludedProgramsGrid.SelectedItem as ExclusionRow;
			excludedPrograms.Clear();
			foreach (var entry in programs.Entries) excludedPrograms.Add(new ExclusionRow(entry));
			if (selected != null) excludedProgramsGrid.SelectedItem = FindExcludedProgram(selected.Entry.ProcessName);
		}

		void SaveProgramExclusions() {
			MMain.MyConfs.Write("Timings", "ExcludedPrograms", ProgramExclusions.Write(excludedPrograms.Select(row => row.Read())));
		}

		void ConfigureOverlayExclusions(bool hasOverlays) {
			if (overlay_excluder != null) {
				overlay_excluder.Dispose();
				overlay_excluder = null;
			}
			if (!hasOverlays) {
				ResumeAfterOverlay();
				return;
			}
			overlay_excluder = new Timer { Interval = Math.Max(1, (int)Hnud_OverlayExcludedInterval.Value) };
			overlay_excluder.Tick += (_, __) => {
				bool running;
				try {
					running = KMHook.OverlayExcluded();
				} catch (Win32Exception error) {
					Logging.Log(() => "Could not check overlay processes: " + error.Message, 1);
					return;
				}
				if (running && ENABLED) {
					OVEXDisabled = true;
					ToggleMahou();
				} else if (!running) {
					ResumeAfterOverlay();
				}
			};
			overlay_excluder.Start();
		}

		void ResumeAfterOverlay() {
			if (!OVEXDisabled) return;
			OVEXDisabled = false;
			if (!ENABLED) ToggleMahou();
		}

		ExclusionRow FindExcludedProgram(string name) {
			return excludedPrograms.FirstOrDefault(row => String.Equals(row.Entry.ProcessName, name, StringComparison.OrdinalIgnoreCase));
		}

		void AddProgramExclusion(ProgramExclusions.Entry entry) {
			if (entry == null) return;
			var row = FindExcludedProgram(entry.ProcessName);
			if (row == null) {
				row = new ExclusionRow(entry);
				excludedPrograms.Add(row);
			}
			excludedProgramsGrid.SelectedItem = row;
			excludedProgramsGrid.ScrollIntoView(row);
			excludedProgramsGrid.Focus();
		}

		void RemoveSelectedProgram() {
			var row = excludedProgramsGrid.SelectedItem as ExclusionRow;
			if (row == null) return;
			int index = excludedPrograms.IndexOf(row);
			excludedPrograms.RemoveAt(index);
			if (excludedPrograms.Count > 0) excludedProgramsGrid.SelectedIndex = Math.Min(index, excludedPrograms.Count - 1);
			excludedProgramsGrid.Focus();
		}

		string PickExecutable() {
			var lang = MMain.Lang;
			var chooser = new Microsoft.Win32.OpenFileDialog {
				Title = lang[Languages.Element.ExclusionFromFile],
				Filter = lang[Languages.Element.ExclusionExecutableFilter] + "|*.exe",
				DefaultExt = "exe", CheckFileExists = true, RestoreDirectory = true,
				InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles)
			};
			if (chooser.ShowDialog(settingsWindow) != true) return null;
			if (String.Equals(Path.GetExtension(chooser.FileName), ".exe", StringComparison.OrdinalIgnoreCase))
				return Path.GetFileName(chooser.FileName);
			System.Windows.MessageBox.Show(settingsWindow, lang[Languages.Element.ExclusionOnlyExecutable], chooser.Title,
				MessageBoxButton.OK, MessageBoxImage.Warning);
			return null;
		}

		sealed class RunningProgram {
			internal readonly string Name;
			internal readonly int Id;

			internal RunningProgram(string name, int id) { Name = name; Id = id; }

			internal string ExecutableName { get { return Name + ".exe"; } }
			public override string ToString() { return ExecutableName + "  (PID " + Id + ")"; }
		}

		static RunningProgram[] GetRunningPrograms() {
			var entries = new System.Collections.Generic.List<RunningProgram>();
			foreach (var process in Process.GetProcesses()) {
				using (process) {
					try {
						var name = process.ProcessName;
						if (!String.IsNullOrEmpty(name)) entries.Add(new RunningProgram(name, process.Id));
					} catch (InvalidOperationException) {
						// A process may exit while its name is being read.
					} catch (Win32Exception) {
						// Windows may restrict information about a particular process.
					}
				}
			}
			return entries.OrderBy(entry => entry.Name, StringComparer.CurrentCultureIgnoreCase)
				.ThenBy(entry => entry.Id).ToArray();
		}

		string PickRunningExecutable() {
			var lang = MMain.Lang;
			RunningProgram[] processes;
			try { processes = GetRunningPrograms(); }
			catch (Win32Exception error) {
				Logging.Log(() => "Could not enumerate running processes: " + error.Message, 1);
				processes = new RunningProgram[0];
			}
			string title = lang[Languages.Element.ExclusionProcessesTitle];
			if (processes.Length == 0) {
				System.Windows.MessageBox.Show(settingsWindow, lang[Languages.Element.ExclusionNoProcesses], title,
					MessageBoxButton.OK, MessageBoxImage.Information);
				return null;
			}
			var searchLabel = new TextBlock { Text = lang[Languages.Element.ExclusionProcessSearch] };
			var search = new TextBox { Margin = new Thickness(0, 4, 0, 8) };
			LabelFor(searchLabel, search);
			var list = new ListBox { ItemsSource = processes };
			AutomationProperties.SetName(list, title);
			var noMatches = new TextBlock {
				Text = lang[Languages.Element.ExclusionNoMatchingProcesses], TextWrapping = TextWrapping.Wrap,
				HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center,
				Visibility = Visibility.Collapsed
			};
			var fields = new DockPanel();
			DockPanel.SetDock(searchLabel, System.Windows.Controls.Dock.Top);
			DockPanel.SetDock(search, System.Windows.Controls.Dock.Top);
			fields.Children.Add(searchLabel);
			fields.Children.Add(search);
			var results = new Grid();
			results.Children.Add(list);
			results.Children.Add(noMatches);
			fields.Children.Add(results);
			Button add;
			var dialog = CreateExclusionDialog(title, 470, 440, fields, out add);
			add.IsEnabled = false;
			add.Click += (_, __) => dialog.DialogResult = true;
			list.SelectionChanged += (_, __) => add.IsEnabled = list.SelectedIndex >= 0;
			list.MouseDoubleClick += (_, e) => {
				if (ItemsControl.ContainerFromElement(list, e.OriginalSource as DependencyObject) is ListBoxItem && add.IsEnabled)
					dialog.DialogResult = true;
			};
			search.TextChanged += (_, __) => {
				var query = search.Text.Trim();
				var matches = query.Length == 0 ? processes : processes.Where(process =>
					process.ExecutableName.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0).ToArray();
				list.ItemsSource = matches;
				list.Visibility = matches.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
				noMatches.Visibility = matches.Length > 0 ? Visibility.Collapsed : Visibility.Visible;
			};
			dialog.Loaded += (_, __) => search.Focus();
			return dialog.ShowDialog() == true && list.SelectedItem is RunningProgram
				? ((RunningProgram)list.SelectedItem).ExecutableName : null;
		}

		string PickManualExecutable() {
			var lang = MMain.Lang;
			var label = new TextBlock { Text = lang[Languages.Element.ExclusionProgramName] };
			var name = new TextBox { Margin = new Thickness(0, 5, 0, 0) };
			LabelFor(label, name);
			var fields = new StackPanel();
			fields.Children.Add(label);
			fields.Children.Add(name);
			Button add;
			var dialog = CreateExclusionDialog(lang[Languages.Element.ExclusionManualTitle], 445, 178, fields, out add);
			add.IsEnabled = false;
			name.TextChanged += (_, __) => add.IsEnabled = !String.IsNullOrWhiteSpace(name.Text);
			string processName = null;
			add.Click += (_, __) => {
				processName = ProgramExclusions.GetProcessName(name.Text);
				if (processName != null) dialog.DialogResult = true;
				else {
					System.Windows.MessageBox.Show(dialog, lang[Languages.Element.ExclusionInvalidName], dialog.Title,
						MessageBoxButton.OK, MessageBoxImage.Warning);
					name.Focus();
				}
			};
			dialog.Loaded += (_, __) => name.Focus();
			return dialog.ShowDialog() == true ? processName + ".exe" : null;
		}

		Window CreateExclusionDialog(string title, double width, double height, UIElement content, out Button add) {
			var dialog = new Window {
				Owner = settingsWindow, Title = title, Width = width, Height = height, ShowInTaskbar = false,
				ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.CenterOwner,
				FontFamily = settingsWindow.FontFamily, FontSize = settingsWindow.FontSize, UseLayoutRounding = true
			};
			dialog.Resources.MergedDictionaries.Add(settingsWindow.Resources);
			dialog.SetResourceReference(Control.BackgroundProperty, "Canvas");
			dialog.SetResourceReference(Control.ForegroundProperty, "Text");
			add = new Button { IsDefault = true, Content = MMain.Lang[Languages.Element.ExclusionAdd], MinWidth = 90 };
			add.SetResourceReference(FrameworkElement.StyleProperty, "SettingsPrimary");
			var cancel = new Button { IsCancel = true, Content = btn_Cancel.Text, MinWidth = 90, Margin = new Thickness(8, 0, 0, 0) };
			var actions = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right,
				Margin = new Thickness(0, 12, 0, 0) };
			actions.Children.Add(add);
			actions.Children.Add(cancel);
			var layout = new DockPanel { Margin = new Thickness(16) };
			DockPanel.SetDock(actions, System.Windows.Controls.Dock.Bottom);
			layout.Children.Add(actions);
			layout.Children.Add(content);
			dialog.Content = layout;
			return dialog;
		}
	}
}
