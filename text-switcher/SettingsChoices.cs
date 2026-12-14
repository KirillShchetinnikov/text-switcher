using System;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;

namespace Mahou {
	// Keep the INI string intact until the user actually edits a choice.
	internal sealed class SettingsChoices : StackPanel {
		readonly string keys;
		readonly bool ordered;
		readonly string[] russian, english;
		string value = "";
		bool ru;
		internal event EventHandler Changed;

		internal SettingsChoices(string keys, string russian, string english, bool ordered = false) {
			this.keys = keys;
			this.ordered = ordered;
			this.russian = russian.Split('|');
			this.english = english.Split('|');
		}

		internal string Text {
			get { return value; }
			set {
				this.value = value ?? "";
				Rebuild(-1);
			}
		}

		internal void Translate(bool russianLabels) {
			ru = russianLabels;
			Rebuild(-1);
		}

		void Rebuild(int focus) {
			Children.Clear();
			var current = ordered ? value.ToUpperInvariant() : value;
			// Existing profiles may repeat a step or contain codes from a newer version.
			var rows = ordered ? current + new string(keys.Where(c => !current.Contains(c)).ToArray()) : keys;
			for (int i = 0; i < rows.Length; i++) {
				int index = i;
				char code = rows[i];
				int label = keys.IndexOf(code);
				if (label < 0) continue;
				bool active = ordered ? index < value.Length : value.Contains(code);
				string name = (ru ? russian : english)[label];
				var check = new CheckBox {
					IsChecked = active, Margin = new Thickness(0, 3, 0, 3),
					MinHeight = 28, VerticalContentAlignment = VerticalAlignment.Center,
					Content = name
				};
				AutomationProperties.SetName(check, name);
				var row = new DockPanel();
				if (ordered && active) {
					// CycleCase reads the next character directly. Never allow an empty cycle.
					check.IsEnabled = current.Count(c => keys.Contains(c)) > 1;
					AddMove(row, index, 1, name);
					AddMove(row, index, -1, name);
				}
				check.Click += (_, __) => {
					string next = !active ? value + code : ordered ? value.Remove(index, 1) : value.Replace(code.ToString(), "");
					Commit(next, ordered && !active ? next.Length - 1 : index);
				};
				row.Children.Add(check);
				Children.Add(row);
				if (index == focus) check.Dispatcher.BeginInvoke(System.Windows.Threading.DispatcherPriority.Input,
					new Action(() => { if (check.IsVisible && !IsKeyboardFocusWithin) check.Focus(); }));
			}
		}

		void AddMove(DockPanel row, int index, int delta, string name) {
			int target = index + delta;
			var move = new SettingsButton { Text = delta < 0 ? "↑" : "↓", Margin = new Thickness(4, 1, 0, 1),
				IsEnabled = target >= 0 && target < value.Length, MinWidth = 36 };
			string caption = name + (delta < 0 ? (ru ? " — выше" : " — move up") : (ru ? " — ниже" : " — move down"));
			AutomationProperties.SetName(move, caption);
			SettingsControls.SetToolTip(move, caption);
			move.Click += (_, __) => Commit(value.Remove(index, 1).Insert(target, value[index].ToString()), target);
			DockPanel.SetDock(move, Dock.Right);
			row.Children.Add(move);
		}

		void Commit(string next, int focus) {
			value = next;
			Rebuild(focus);
			var handler = Changed;
			if (handler != null) handler(this, EventArgs.Empty);
		}
	}

	public partial class MahouUI {
		static StackPanel ChoiceGroup(TextBlock heading, SettingsChoices choices) {
			heading.FontWeight = FontWeights.SemiBold;
			heading.Margin = new Thickness(0, 12, 0, 4);
			LabelFor(heading, choices);
			return new StackPanel { Children = { heading, choices } };
		}

		void RefreshChoiceLabels(bool ru) {
			Hlbl_CycleCaseOrder.Text = ru ? "Порядок смены регистра" : "Case order";
			Hlbl_ReselectCustoms.Text = ru ? "Оставлять текст выделенным после" : "Keep the text selected after";
			Hlbl_AutoSwitchIngoreRules.Text = ru ? "Когда возобновлять автоисправление" : "Resume auto-correction";
			Hchk_SaveBase.Text = ru ? "Запоминать исходный текст для восстановления" : "Remember the original text for restoration";
			Htxt_CycleCaseOrder.Translate(ru);
			Htxt_ReselectCustoms.Translate(ru);
			Htxt_AutoSwitchIngoreRules.Translate(ru);
		}
	}
}
