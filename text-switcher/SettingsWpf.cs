using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace Mahou {
	internal sealed class SettingsPage : ScrollViewer {
		readonly string russianTitle;
		readonly string englishTitle;
		internal string Text { get; private set; }
		internal readonly StackPanel Cards = new StackPanel { Margin = new Thickness(0, 0, 10, 4) };
		readonly List<Action<bool>> captions = new List<Action<bool>>();

		internal SettingsPage(string russianTitle, string englishTitle) {
			this.russianTitle = russianTitle;
			this.englishTitle = englishTitle;
			Text = englishTitle;
			Content = Cards;
			SetResourceReference(StyleProperty, typeof(ScrollViewer));
			VerticalScrollBarVisibility = ScrollBarVisibility.Auto;
			HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
		}

		protected override void OnPreviewMouseWheel(MouseWheelEventArgs e) {
			base.OnPreviewMouseWheel(e);
			// A nested editor or list scrolls first. Continue the page at its boundary.
			for (var child = e.OriginalSource as Visual; child != null && child != this;
				child = VisualTreeHelper.GetParent(child) as Visual) {
				var inner = child as ScrollViewer;
				if (inner == null) continue;
				var scroller = Template.FindName("PART_ScrollContentPresenter", this) as IScrollInfo;
				if (scroller == null) return;
				if (e.Delta > 0 && inner.VerticalOffset <= 0 && VerticalOffset > 0) {
					scroller.MouseWheelUp();
					e.Handled = true;
				} else if (e.Delta < 0 && inner.VerticalOffset >= inner.ScrollableHeight && VerticalOffset < ScrollableHeight) {
					scroller.MouseWheelDown();
					e.Handled = true;
				}
				return;
			}
		}

		internal void AddCard(string russianTitle, string englishTitle, params FrameworkElement[] rows) {
			expandableGroup = null;
			var content = new StackPanel();
			if (englishTitle != null) {
				var heading = new TextBlock { FontSize = 15, FontWeight = FontWeights.SemiBold,
					TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 0, 0, 6) };
				heading.Tag = "SearchLabel";
				content.Children.Add(heading);
				captions.Add(ru => heading.Text = ru ? russianTitle : englishTitle);
			}
			foreach (var row in rows) content.Children.Add(row);
			AddCardBorder(content);
		}

		StackPanel expandableGroup;
		readonly List<Action> summaries = new List<Action>();
		bool russian;

		internal void AddHeading(string ru, string en) {
			var label = new TextBlock { FontSize = 15, FontWeight = FontWeights.SemiBold,
				TextWrapping = TextWrapping.Wrap, Margin = new Thickness(1, 6, 0, 9) };
			captions.Add(local => label.Text = local ? ru : en);
			Cards.Children.Add(label);
			expandableGroup = null;
		}

		internal Expander AddExpandableCard(string russianTitle, string englishTitle, params FrameworkElement[] rows) {
			return AddGroup(russianTitle, englishTitle, "\uE713", null, rows);
		}

		internal Expander AddGroup(string ru, string en, string glyph, Func<bool, string> state, params FrameworkElement[] rows) {
			if (expandableGroup == null) {
				expandableGroup = new StackPanel();
				AddCardBorder(expandableGroup);
			} else {
				var divider = new Border { Height = 1 };
				divider.SetResourceReference(Border.BackgroundProperty, "Border");
				expandableGroup.Children.Add(divider);
			}
			var content = new StackPanel { Margin = new Thickness(4, 4, 4, 12) };
			foreach (var row in rows) content.Children.Add(row);
			var heading = new DockPanel();
			var icon = new TextBlock { FontFamily = new FontFamily("Segoe MDL2 Assets"), FontSize = 16,
				Text = glyph, Margin = new Thickness(0, 0, 12, 0), VerticalAlignment = VerticalAlignment.Center };
			icon.SetResourceReference(TextBlock.ForegroundProperty, "Muted");
			heading.Children.Add(icon);
			var status = new TextBlock { Margin = new Thickness(10, 0, 0, 0), TextWrapping = TextWrapping.Wrap,
				MaxWidth = 165, VerticalAlignment = VerticalAlignment.Center, FontSize = 12 };
			status.SetResourceReference(TextBlock.ForegroundProperty, "Muted");
			DockPanel.SetDock(status, Dock.Right);
			heading.Children.Add(status);
			var title = new TextBlock { TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center };
			heading.Children.Add(title);
			var expander = new Expander { Content = content, Header = heading };
			expander.SetResourceReference(StyleProperty, "SettingsExpander");
			captions.Add(local => {
				title.Text = local ? ru : en;
				AutomationProperties.SetName(expander, title.Text);
			});
			summaries.Add(() => {
				var info = state == null ? "" : state(russian);
				if (state == null) {
					int total = 0, active = 0;
					foreach (var row in rows) {
						var option = row as SettingsToggle;
						if (option == null) continue;
						total++;
						if (option.IsOn) active++;
					}
					if (total != 0) info = (russian ? "Включено " : "Enabled ") + active + " / " + total;
				}
				status.Text = info;
				status.Visibility = String.IsNullOrEmpty(info) ? Visibility.Collapsed : Visibility.Visible;
				AutomationProperties.SetHelpText(expander, info);
			});
			expandableGroup.Children.Add(expander);
			return expander;
		}

		internal void RefreshSummaries() {
			foreach (var update in summaries) update();
		}

		void AddCardBorder(UIElement content) {
			var card = new Border { Child = content };
			card.SetResourceReference(StyleProperty, "SettingsCard");
			Cards.Children.Add(card);
		}

		internal void Translate(bool russian) {
			this.russian = russian;
			Text = russian ? russianTitle : englishTitle;
			foreach (var setCaption in captions) setCaption(russian);
			AutomationProperties.SetName(this, Text);
			RefreshSummaries();
		}
	}

	public partial class MahouUI {
		static GroupBox Group(GroupBox group, params FrameworkElement[] rows) {
			var content = new StackPanel();
			foreach (var row in rows) content.Children.Add(row);
			group.Content = content;
			return group;
		}

		static WrapPanel Row(params FrameworkElement[] controls) {
			var row = new WrapPanel { Margin = new Thickness(0, 2, 0, 2) };
			foreach (var control in controls) {
				control.Margin = new Thickness(0, 2, 10, 2);
				control.VerticalAlignment = VerticalAlignment.Center;
				if (control is TextBlock) FormatLabel((TextBlock)control);
				row.Children.Add(control);
			}
			return row;
		}

		static void FormatLabel(TextBlock label) {
			label.TextWrapping = TextWrapping.Wrap;
			label.VerticalAlignment = VerticalAlignment.Center;
		}

		static void LabelFor(TextBlock label, FrameworkElement control) {
			FormatLabel(label);
			label.Tag = "SearchLabel";
			var number = control as SettingsNumber;
			if (number != null) number.LabelWith(label);
			else AutomationProperties.SetLabeledBy(control, label);
		}

		static Grid Field(TextBlock label, FrameworkElement control, bool fill = false) {
			var row = new Grid { Margin = new Thickness(0, 3, 0, 3) };
			row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(fill ? 2 : 1, GridUnitType.Star) });
			row.ColumnDefinitions.Add(new ColumnDefinition { Width = fill ? new GridLength(3, GridUnitType.Star) : GridLength.Auto });
			label.Margin = new Thickness(0, 0, 12, 0);
			LabelFor(label, control);
			row.Children.Add(label);
			Grid.SetColumn(control, 1);
			row.Children.Add(control);
			return row;
		}

		static Grid ToggleField(SettingsToggle toggle, FrameworkElement control) {
			var row = new Grid { Margin = new Thickness(0, 3, 0, 3) };
			row.ColumnDefinitions.Add(new ColumnDefinition());
			row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
			toggle.Margin = new Thickness(0, 0, 10, 0);
			AutomationProperties.SetLabeledBy(control, toggle);
			row.Children.Add(toggle);
			Grid.SetColumn(control, 1);
			row.Children.Add(control);
			return row;
		}

		static Border EditorFrame(UIElement editor) {
			return new Border { Child = editor, Padding = new Thickness(0, 4, 0, 4) };
		}

		static void SetSettingsWarning(Control control, bool warning) {
			if (warning) control.SetResourceReference(Control.ForegroundProperty, "Warning");
			else control.ClearValue(Control.ForegroundProperty);
		}
	}
}
