using System;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace Mahou {
	internal static class SettingsControls {
		internal static Brush Brush(Drawing.Color color) {
			var brush = new SolidColorBrush(Color.FromArgb(color.A, color.R, color.G, color.B));
			brush.Freeze();
			return brush;
		}

		internal static void SetToolTip(FrameworkElement element, string text) {
			element.ToolTip = String.IsNullOrEmpty(text) ? null : new TextBlock {
				Text = text, TextWrapping = TextWrapping.Wrap, MaxWidth = 460
			};
			AutomationProperties.SetHelpText(element, text ?? "");
			ToolTipService.SetShowOnDisabled(element, true);
			ToolTipService.SetShowDuration(element, 20000);
		}

		internal static string GetToolTip(FrameworkElement element) {
			return AutomationProperties.GetHelpText(element);
		}

		internal static Forms.KeyEventArgs CaptureKey(KeyEventArgs e) {
			Key key = e.Key == Key.System ? e.SystemKey : e.Key;
			var data = (Forms.Keys)KeyInterop.VirtualKeyFromKey(key);
			var modifiers = Keyboard.Modifiers;
			if ((modifiers & ModifierKeys.Control) != 0) data |= Forms.Keys.Control;
			if ((modifiers & ModifierKeys.Alt) != 0) data |= Forms.Keys.Alt;
			if ((modifiers & ModifierKeys.Shift) != 0) data |= Forms.Keys.Shift;
			return new Forms.KeyEventArgs(data);
		}

		internal static bool IsTabNavigation(KeyEventArgs e) {
			return e.Key == Key.Tab && (Keyboard.Modifiers & ~ModifierKeys.Shift) == 0;
		}

		internal static void AddItems(ItemsControl control, System.Collections.IEnumerable values) {
			foreach (object value in values) control.Items.Add(value);
		}

		internal static ImageSource Image(Drawing.Image image) {
			using (var stream = new MemoryStream()) {
				image.Save(stream, Drawing.Imaging.ImageFormat.Png);
				stream.Position = 0;
				var source = new BitmapImage();
				source.BeginInit();
				source.CacheOption = BitmapCacheOption.OnLoad;
				source.StreamSource = stream;
				source.EndInit();
				source.Freeze();
				return source;
			}
		}
	}

	internal sealed class SettingsToggle : CheckBox {
		internal SettingsToggle() {
			SetResourceReference(StyleProperty, "SettingsToggle");
		}

		internal bool IsOn {
			get { return IsChecked == true; }
			set { IsChecked = value; }
		}

		internal string Text {
			get { return Content as string ?? ""; }
			set { Content = value; }
		}
	}

	internal class SettingsButton : Button {
		readonly Border swatch;
		Drawing.Color swatchColor;

		internal SettingsButton() {
			SetResourceReference(StyleProperty, "SettingsButton");
		}

		internal SettingsButton(bool showSwatch) : this() {
			if (!showSwatch) return;
			swatch = new Border { Width = 36, Height = 14, CornerRadius = new CornerRadius(3),
				BorderThickness = new Thickness(1) };
			swatch.SetResourceReference(Border.BorderBrushProperty, "Outline");
			Content = swatch;
		}

		internal string Text {
			get { return Content as string ?? ""; }
			set { Content = value; }
		}

		internal Drawing.Color SwatchColor {
			get { return swatchColor; }
			set {
				swatchColor = value;
				swatch.Background = SettingsControls.Brush(value);
			}
		}

		Drawing.Font previewFont = Drawing.SystemFonts.MessageBoxFont;
		internal Drawing.Font PreviewFont {
			get { return previewFont; }
			set {
				previewFont = value;
				FontFamily = new FontFamily(value.Name);
				FontWeight = value.Bold ? FontWeights.Bold : FontWeights.Normal;
				FontStyle = value.Italic ? FontStyles.Italic : FontStyles.Normal;
			}
		}

		internal void SetImage(Drawing.Image image) {
			Content = new Image { Source = SettingsControls.Image(image), Width = 16, Height = 16 };
		}
	}

	internal sealed class SettingsLink : SettingsButton {
		internal SettingsLink() {
			SetResourceReference(StyleProperty, "SettingsLink");
		}

		internal event EventHandler<Forms.LinkLabelLinkClickedEventArgs> LinkClicked;

		protected override void OnClick() {
			base.OnClick();
			Open(Forms.MouseButtons.Left);
		}

		protected override void OnMouseRightButtonUp(MouseButtonEventArgs e) {
			base.OnMouseRightButtonUp(e);
			Open(Forms.MouseButtons.Right);
			e.Handled = true;
		}

		void Open(Forms.MouseButtons button) {
			var handler = LinkClicked;
			if (handler != null) handler(this, new Forms.LinkLabelLinkClickedEventArgs(null, button));
		}
	}

	internal sealed class SettingsNumber : Grid {
		readonly TextBox editor;
		decimal minimum, maximum = 100, value;
		internal decimal Increment = 1;
		internal event EventHandler ValueChanged;

		internal SettingsNumber() {
			Width = 106;
			ColumnDefinitions.Add(new ColumnDefinition());
			ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(23) });
			editor = new TextBox { Text = "0", VerticalContentAlignment = VerticalAlignment.Center };
			Children.Add(editor);
			var buttons = new Grid { Margin = new Thickness(3, 0, 0, 0) };
			buttons.RowDefinitions.Add(new RowDefinition());
			buttons.RowDefinitions.Add(new RowDefinition());
			for (int index = 0; index < 2; index++) {
				int direction = index == 0 ? 1 : -1;
				var button = new RepeatButton { Content = index == 0 ? "▴" : "▾",
					Focusable = false, IsTabStop = false };
				button.SetResourceReference(StyleProperty, "SettingsStep");
				button.Click += (_, __) => Value += direction * Increment;
				SetRow(button, index);
				buttons.Children.Add(button);
			}
			SetColumn(buttons, 1);
			Children.Add(buttons);
			editor.LostKeyboardFocus += (_, __) => {
				var committed = Value;
				Value = committed;
			};
			editor.PreviewKeyDown += (_, e) => {
				if (e.Key != Key.Up && e.Key != Key.Down) return;
				Value += e.Key == Key.Up ? Increment : -Increment;
				e.Handled = true;
			};
			editor.TextChanged += (_, __) => {
				decimal parsed;
				if (Decimal.TryParse(editor.Text, NumberStyles.Integer, CultureInfo.CurrentCulture, out parsed)
					&& parsed >= minimum && parsed <= maximum) SetValue(parsed);
			};
		}

		internal void LabelWith(TextBlock label) {
			AutomationProperties.SetLabeledBy(editor, label);
		}

		internal decimal Minimum {
			get { return minimum; }
			set { minimum = value; if (maximum < value) maximum = value; Value = this.value; }
		}

		internal decimal Maximum {
			get { return maximum; }
			set { maximum = value; if (minimum > value) minimum = value; Value = this.value; }
		}

		internal decimal Value {
			get {
				decimal parsed;
				return Decimal.TryParse(editor.Text, NumberStyles.Integer, CultureInfo.CurrentCulture, out parsed)
					? Clamp(parsed) : value;
			}
			set {
				var next = Clamp(value);
				SetValue(next);
				string text = next.ToString(CultureInfo.CurrentCulture);
				if (editor.Text != text) editor.Text = text;
			}
		}

		decimal Clamp(decimal number) { return Math.Min(maximum, Math.Max(minimum, number)); }

		void SetValue(decimal next) {
			if (value == next) return;
			value = next;
			var handler = ValueChanged;
			if (handler != null) handler(this, EventArgs.Empty);
		}
	}
}
