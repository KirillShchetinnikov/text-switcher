using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Mahou {
	public partial class MahouUI {
		Panel programExclusionEditor;
		Label excludedProgramsLabel;
		ListBox excludedProgramsList;
		Button selectProcessButton, selectExecutableButton, enterProgramButton, removeProgramButton;

		void InitializeProgramExclusionEditor() {
			programExclusionEditor = new Panel { Height = SettingsPx(208), TabIndex = 0 };
			excludedProgramsLabel = new Label { AutoSize = true, Dock = DockStyle.Top, TabIndex = 0 };
			excludedProgramsList = new ListBox {
				Dock = DockStyle.Fill, IntegralHeight = false, HorizontalScrollbar = true, TabIndex = 1
			};
			var buttons = new FlowLayoutPanel {
				Dock = DockStyle.Bottom, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, TabIndex = 2,
				Padding = new Padding(0, SettingsPx(6), 0, 0)
			};
			selectProcessButton = ExclusionButton(DialogResult.None);
			selectExecutableButton = ExclusionButton(DialogResult.None);
			enterProgramButton = ExclusionButton(DialogResult.None);
			removeProgramButton = ExclusionButton(DialogResult.None);
			selectExecutableButton.TabIndex = 1;
			enterProgramButton.TabIndex = 2;
			removeProgramButton.TabIndex = 3;
			removeProgramButton.Enabled = false;
			buttons.Controls.AddRange(new Control[] { selectProcessButton, selectExecutableButton, enterProgramButton, removeProgramButton });
			programExclusionEditor.Controls.AddRange(new Control[] { excludedProgramsList, buttons, excludedProgramsLabel });
			tab_excluded.Controls.Add(programExclusionEditor);

			selectProcessButton.Click += (_, __) => ChooseRunningProgram();
			selectExecutableButton.Click += (_, __) => ChooseExecutable();
			enterProgramButton.Click += (_, __) => EnterProgramName();
			removeProgramButton.Click += (_, __) => RemoveSelectedProgram();
			excludedProgramsList.SelectedIndexChanged += (_, __) => removeProgramButton.Enabled = excludedProgramsList.SelectedIndex >= 0;
			excludedProgramsList.KeyDown += (_, e) => {
				if (e.KeyData == Keys.Delete) {
					RemoveSelectedProgram();
					e.Handled = true;
					e.SuppressKeyPress = true;
				}
			};
		}

		void RefreshProgramExclusionLabels() {
			var lang = MMain.Lang;
			excludedProgramsLabel.Text = lang[Languages.Element.ExcludedPrograms];
			excludedProgramsList.AccessibleName = excludedProgramsLabel.Text;
			selectProcessButton.Text = lang[Languages.Element.ExclusionFromProcesses];
			selectExecutableButton.Text = lang[Languages.Element.ExclusionFromFile];
			enterProgramButton.Text = lang[Languages.Element.ExclusionManual];
			removeProgramButton.Text = lang[Languages.Element.ExclusionRemove];
		}

		void LoadProgramExclusions() {
			var programs = ProgramExclusions.Read(MMain.MyConfs.Read("Timings", "ExcludedPrograms"));
			KMHook.ApplyProgramExclusions(programs);
			var current = excludedProgramsList.SelectedItem as ProgramExclusions.Entry;
			excludedProgramsList.BeginUpdate();
			try {
				excludedProgramsList.Items.Clear();
				foreach (var entry in programs.Entries) {
					int index = excludedProgramsList.Items.Add(entry);
					if (current != null && entry.Matches(current.ProcessName))
						excludedProgramsList.SelectedIndex = index;
				}
			} finally { excludedProgramsList.EndUpdate(); }
		}

		void SaveProgramExclusions() {
			MMain.MyConfs.Write("Timings", "ExcludedPrograms",
				ProgramExclusions.Write(excludedProgramsList.Items.Cast<ProgramExclusions.Entry>()));
		}

		void AddProgramExclusion(ProgramExclusions.Entry entry) {
			if (entry == null)
				return;
			for (int index = 0; index < excludedProgramsList.Items.Count; index++) {
				if (((ProgramExclusions.Entry)excludedProgramsList.Items[index]).Matches(entry.ProcessName)) {
					excludedProgramsList.SelectedIndex = index;
					excludedProgramsList.Focus();
					return;
				}
			}
			excludedProgramsList.SelectedIndex = excludedProgramsList.Items.Add(entry);
			excludedProgramsList.Focus();
		}

		void RemoveSelectedProgram() {
			int index = excludedProgramsList.SelectedIndex;
			if (index < 0)
				return;
			excludedProgramsList.Items.RemoveAt(index);
			excludedProgramsList.SelectedIndex = Math.Min(index, excludedProgramsList.Items.Count - 1);
			excludedProgramsList.Focus();
		}

		void ChooseExecutable() {
			var lang = MMain.Lang;
			using (var chooser = new OpenFileDialog {
				Title = lang[Languages.Element.ExclusionFromFile],
				Filter = lang[Languages.Element.ExclusionExecutableFilter] + "|*.exe",
				DefaultExt = "exe", CheckFileExists = true, RestoreDirectory = true,
				InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles)
			}) {
				if (chooser.ShowDialog(this) != DialogResult.OK)
					return;
				if (String.Equals(Path.GetExtension(chooser.FileName), ".exe", StringComparison.OrdinalIgnoreCase))
					AddProgramExclusion(ProgramExclusions.FromExecutableName(Path.GetFileName(chooser.FileName)));
				else
					MessageBox.Show(this, lang[Languages.Element.ExclusionOnlyExecutable], chooser.Title,
						MessageBoxButtons.OK, MessageBoxIcon.Warning);
			}
		}

		sealed class RunningProgram {
			internal readonly string Name;
			internal readonly int Id;

			internal RunningProgram(string name, int id) {
				Name = name;
				Id = id;
			}

			public override string ToString() {
				return Name + ".exe  (PID " + Id + ")";
			}
		}

		static RunningProgram[] GetRunningPrograms() {
			var entries = new List<RunningProgram>();
			foreach (var process in Process.GetProcesses()) {
				using (process) {
					try {
						var name = process.ProcessName;
						if (!String.IsNullOrEmpty(name))
							entries.Add(new RunningProgram(name, process.Id));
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

		void ChooseRunningProgram() {
			var lang = MMain.Lang;
			RunningProgram[] processes;
			try { processes = GetRunningPrograms(); }
			catch (Win32Exception error) {
				Logging.Log(() => "Could not enumerate running processes: " + error.Message, 1);
				processes = new RunningProgram[0];
			}
			if (processes.Length == 0) {
				MessageBox.Show(this, lang[Languages.Element.ExclusionNoProcesses],
					lang[Languages.Element.ExclusionProcessesTitle], MessageBoxButtons.OK, MessageBoxIcon.Information);
				return;
			}
			var list = new ListBox { Dock = DockStyle.Fill, IntegralHeight = false, HorizontalScrollbar = true,
				AccessibleName = lang[Languages.Element.ExclusionProcessesTitle] };
			list.Items.AddRange(processes);
			using (var dialog = CreateExclusionDialog(lang[Languages.Element.ExclusionProcessesTitle], 430, 365, list)) {
				var add = (Button)dialog.AcceptButton;
				add.Enabled = false;
				list.SelectedIndexChanged += (_, __) => add.Enabled = list.SelectedIndex >= 0;
				list.DoubleClick += (_, __) => {
					if (list.IndexFromPoint(list.PointToClient(Cursor.Position)) >= 0)
						add.PerformClick();
				};
				dialog.ActiveControl = list;
				if (dialog.ShowDialog(this) == DialogResult.OK && list.SelectedItem is RunningProgram) {
					var name = ((RunningProgram)list.SelectedItem).Name;
					AddProgramExclusion(ProgramExclusions.FromExecutableName(name + ".exe"));
				}
			}
		}

		void EnterProgramName() {
			var lang = MMain.Lang;
			var fields = new Panel { Dock = DockStyle.Fill };
			var label = new Label { Text = lang[Languages.Element.ExclusionProgramName], AutoSize = true, Dock = DockStyle.Top };
			var name = new TextBoxCA { Dock = DockStyle.Top, AccessibleName = label.Text, TabIndex = 1 };
			fields.Controls.AddRange(new Control[] { name, label });
			using (var dialog = CreateExclusionDialog(lang[Languages.Element.ExclusionManualTitle], 410, 122, fields)) {
				var add = (Button)dialog.AcceptButton;
				add.DialogResult = DialogResult.None;
				add.Enabled = false;
				name.TextChanged += (_, __) => add.Enabled = !String.IsNullOrWhiteSpace(name.Text);
				ProgramExclusions.Entry entry = null;
				add.Click += (_, __) => {
					entry = ProgramExclusions.FromExecutableName(name.Text);
					if (entry != null) {
						dialog.DialogResult = DialogResult.OK;
					} else {
						MessageBox.Show(dialog, lang[Languages.Element.ExclusionInvalidName], dialog.Text,
							MessageBoxButtons.OK, MessageBoxIcon.Warning);
						name.Focus();
					}
				};
				dialog.ActiveControl = name;
				if (dialog.ShowDialog(this) == DialogResult.OK)
					AddProgramExclusion(entry);
			}
		}

		Button ExclusionButton(DialogResult result) {
			return new Button {
				AutoSize = true, MinimumSize = new Size(0, SettingsPx(30)),
				Margin = new Padding(0, 0, SettingsPx(8), 0), DialogResult = result
			};
		}

		Form CreateExclusionDialog(string title, int width, int height, Control content) {
			var dialog = new Form {
				Text = title, Font = Font, AutoScaleMode = AutoScaleMode.None,
				ClientSize = new Size(SettingsPx(width), SettingsPx(height)), Padding = new Padding(SettingsPx(12)),
				FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent,
				ShowInTaskbar = false, MaximizeBox = false, MinimizeBox = false, BackColor = BackColor, ForeColor = ForeColor
			};
			var buttons = new FlowLayoutPanel {
				Dock = DockStyle.Bottom, AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
				FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, SettingsPx(8), 0, 0), TabIndex = 1
			};
			var add = ExclusionButton(DialogResult.OK);
			add.Text = MMain.Lang[Languages.Element.ExclusionAdd];
			var cancel = ExclusionButton(DialogResult.Cancel);
			cancel.TabIndex = 1;
			cancel.Text = btn_Cancel.Text;
			buttons.Controls.AddRange(new Control[] { cancel, add });
			dialog.Controls.AddRange(new[] { content, buttons });
			dialog.AcceptButton = add;
			dialog.CancelButton = cancel;
			StyleSettingsChildren(dialog);
			return dialog;
		}
	}
}
