using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Data;

namespace Mahou {
	public partial class MahouUI {
		readonly List<Action> presentationUpdates = new List<Action>();

		static TextBlock SecondaryText() {
			var label = new TextBlock { FontSize = 12.5, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 6, 6) };
			label.SetResourceReference(TextBlock.ForegroundProperty, "Muted");
			return label;
		}

		TextBlock Hint(string ru, string en, Func<bool> show = null) {
			var hint = SecondaryText();
			hint.Tag = "Description";
			presentationUpdates.Add(() => {
				hint.Text = SyncText(ru, en);
				hint.Visibility = show == null || show() ? Visibility.Visible : Visibility.Collapsed;
			});
			return hint;
		}

		void RefreshPresentation() {
			if (settingsNavigation == null) return;
			searchIndex = null;
			foreach (var update in presentationUpdates) update();
			foreach (var section in settingsNavigation)
				foreach (var page in section.Pages) page.RefreshSummaries();
		}

		Grid LayoutPair() {
			chk_SwitchBetweenLayouts.FontWeight = FontWeights.SemiBold;
			chk_SwitchBetweenLayouts.FontSize = 15;
			var grid = new Grid { Margin = new Thickness(0, 8, 0, 14) };
			grid.ColumnDefinitions.Add(new ColumnDefinition());
			grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(40) });
			grid.ColumnDefinitions.Add(new ColumnDefinition());
			var arrow = new TextBlock { Text = "\uE8AB", FontFamily = new FontFamily("Segoe MDL2 Assets"),
				FontSize = 17, HorizontalAlignment = HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(0, 0, 0, 11) };
			arrow.SetResourceReference(TextBlock.ForegroundProperty, "Muted");
			Grid.SetColumn(arrow, 1);
			grid.Children.Add(arrow);
			AddLayoutPicker(grid, 0, lbl_LayoutNum1, cbb_MainLayout1);
			AddLayoutPicker(grid, 2, lbl_LayoutNum2, cbb_MainLayout2);
			return grid;
		}

		// The stored value includes the Windows layout ID. Keep it available for ambiguous names.
		sealed class LayoutLabel : IValueConverter {
			public object Convert(object value, Type targetType, object parameter, CultureInfo culture) {
				var raw = value as string;
				if (String.IsNullOrEmpty(raw)) return "";
				int index = MMain.lcnmid.IndexOf(raw);
				if (index < 0 || index >= MMain.locales.Length) return raw;
				string name = MMain.locales[index].Lang;
				return MMain.locales.Count(x => x.Lang == name) > 1 ? raw : name;
			}

			public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) {
				return Binding.DoNothing;
			}
		}

		static void FormatLayoutName(ComboBox picker) {
			var name = new FrameworkElementFactory(typeof(TextBlock));
			name.SetBinding(TextBlock.TextProperty, new Binding { Converter = new LayoutLabel() });
			name.SetBinding(FrameworkElement.ToolTipProperty, new Binding());
			name.SetValue(TextBlock.TextWrappingProperty, TextWrapping.Wrap);
			picker.ItemTemplate = new DataTemplate { VisualTree = name };
		}

		void AddLayoutPicker(Grid grid, int column, TextBlock label, ComboBox picker) {
			var panel = new StackPanel();
			Grid.SetColumn(panel, column);
			grid.Children.Add(panel);
			LabelFor(label, picker);
			label.Tag = "SearchLabel";
			label.SetResourceReference(TextBlock.ForegroundProperty, "Muted");
			label.Margin = new Thickness(0, 0, 0, 6);
			panel.Children.Add(label);
			FormatLayoutName(picker);
			picker.Width = Double.NaN;
			picker.MinHeight = 38;
			var row = new DockPanel();
			var code = new TextBlock { FontWeight = FontWeights.SemiBold, FontSize = 12 };
			code.SetResourceReference(TextBlock.ForegroundProperty, "Accent");
			var badge = new Border { Child = code, CornerRadius = new CornerRadius(4), Padding = new Thickness(7, 4, 7, 4),
				VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
			badge.SetResourceReference(Border.BackgroundProperty, "Selection");
			row.Children.Add(badge);
			row.Children.Add(picker);
			panel.Children.Add(row);
			presentationUpdates.Add(() => {
				label.Text = column == 0 ? SyncText("Первая раскладка", "First layout") : SyncText("Вторая раскладка", "Second layout");
				var index = picker.SelectedIndex;
				string shortName = "";
				if (index >= 0 && index < MMain.locales.Length) {
					try { shortName = CultureInfo.GetCultureInfo((int)(MMain.locales[index].uId & 0xffff)).TwoLetterISOLanguageName.ToUpperInvariant(); }
					catch (CultureNotFoundException) { }
				}
				code.Text = shortName;
				badge.Visibility = shortName.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
			});
		}

		static Func<bool, string> Duration(SettingsNumber field) {
			return ru => field.Value + (ru ? " мс" : " ms");
		}

		static Func<bool, string> EnabledSummary(SettingsToggle toggle) {
			return ru => toggle.IsOn ? (ru ? "Включено" : "On") : (ru ? "Отключено" : "Off");
		}

		Func<bool, string> SoundSummary(params SettingsToggle[] events) {
			return ru => !chk_EnableSnd.IsOn ? (ru ? "Звук выключен" : "Sound off") :
				(ru ? "Событий " : "Events ") + events.Count(toggle => toggle.IsOn);
		}

		string AssignmentSummary(bool ru) {
			if (!chk_SpecificLS.IsOn) return ru ? "Отключено" : "Off";
			var entries = new[] { cbb_Key1, cbb_Key2, cbb_Key3, cbb_Key4 }
				.Where(k => k.SelectedIndex > 0).Select(k => k.SelectedItem.ToString())
				.Concat(specificKeyRows.Where(x => x.Key > 0).Select(x => x.Shortcut.Text)).ToArray();
			return entries.Length == 0 ? (ru ? "Не назначены" : "Unassigned") :
				entries.Length > 2 ? (ru ? "Назначено " : "Assigned ") + entries.Length : String.Join(" · ", entries);
		}

		string HoldSummary(bool ru) {
			int count = new[] { Htxt_LayoutModifier_1, Htxt_LayoutModifier_2, Htxt_LayoutModifier_D,
				Htxt_LayoutModifier_S, txt_LCTRLLALTTempLayout }.Count(x => !String.IsNullOrWhiteSpace(x.Text) && x.Text != "0");
			return count == 0 ? (ru ? "Не задана" : "Not set") : (ru ? "Назначено " : "Assigned ") + count;
		}

		string CompatibilitySummary(bool ru) {
			var enabled = new List<string>();
			if (chk_EmulateLS.IsOn) enabled.Add(cbb_EmulateType.Text);
			if (chk_qwertz.IsOn) enabled.Add("QWERTZ");
			if (chk_GetLayoutFromJKL.IsOn) enabled.Add("JKL");
			if (chk_MCDS_support.IsOn) enabled.Add("MCDS");
			return enabled.Count == 0 ? (ru ? "По умолчанию" : "Standard") : String.Join(" · ", enabled);
		}
	}
}
