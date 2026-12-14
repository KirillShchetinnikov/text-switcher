using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Automation;

namespace Mahou {
	public partial class MahouUI {
		FrameworkElement IndicatorPreview(bool panel) {
			var label = SecondaryText();
			var sample = new TextBlock { VerticalAlignment = VerticalAlignment.Center, TextAlignment = TextAlignment.Center };
			var flag = new Image { Width = 22, Height = 16, Margin = new Thickness(3, 0, 3, 0) };
			var line = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
			line.Children.Add(flag);
			line.Children.Add(sample);
			var frame = new Border { Child = line, HorizontalAlignment = HorizontalAlignment.Center,
				VerticalAlignment = VerticalAlignment.Center, ClipToBounds = true };
			var container = new Border { Child = frame, CornerRadius = new CornerRadius(6), MinHeight = 62,
				MaxHeight = 135, Margin = new Thickness(0, 0, 0, 12), Padding = new Thickness(6), ClipToBounds = true };
			container.SetResourceReference(Border.BackgroundProperty, "Field");
			var view = new StackPanel { Children = { label, container } };
			presentationUpdates.Add(() => {
				int index = lsb_LangTTAppearenceForList.SelectedIndex;
				view.Visibility = !panel && index == 4 ? Visibility.Collapsed : Visibility.Visible;
				if (!view.IsVisible) return;
				label.Text = SyncText("Предпросмотр", "Preview");
				bool useFlag = panel ? chk_LPDisplayFlag.IsOn : index >= 2 && chk_LangTTUseFlags.IsOn;
				bool showText = panel ? chk_LPDisplayLayoutText.IsOn : !useFlag;
				bool upper = panel ? chk_LPUpperArrow.IsOn : index >= 2 && chk_LangTTUpperArrow.IsOn;
				string code = SyncText("RU", "EN");
				if (!panel && index < 2) {
					int selected = (index == 0 ? cbb_MainLayout1 : cbb_MainLayout2).SelectedIndex;
					if (selected >= 0 && selected < MMain.locales.Length) {
						try { code = System.Globalization.CultureInfo.GetCultureInfo((int)(MMain.locales[selected].uId & 0xffff))
							.TwoLetterISOLanguageName.ToUpperInvariant(); }
						catch (System.Globalization.CultureNotFoundException) { }
					}
					if (txt_LangTTText.Text.Length != 0) code = txt_LangTTText.Text;
				}
				if (useFlag && (string)flag.Tag != code) {
					flag.Source = SettingsControls.Image(code == "RU" ? Properties.Resources.ru : Properties.Resources.en);
					flag.Tag = code;
				}
				flag.Visibility = useFlag ? Visibility.Visible : Visibility.Collapsed;
				sample.Text = (showText ? code : "") + (upper ? " ↑" : "");
				var font = (panel ? btn_LPFont : btn_LangTTFont).PreviewFont;
				sample.FontFamily = new FontFamily(font.Name);
				sample.FontSize = Math.Max(1, font.SizeInPoints * 96.0 / 72);
				sample.FontWeight = font.Bold ? FontWeights.Bold : FontWeights.Normal;
				sample.FontStyle = font.Italic ? FontStyles.Italic : FontStyles.Normal;
				sample.Foreground = SettingsControls.Brush((panel ? btn_LPFore : btn_LangTTForegroundColor).SwatchColor);
				frame.Background = (panel ? chk_LPTransparentBG : chk_LangTTTransparentColor).IsOn ? Brushes.Transparent :
					SettingsControls.Brush((panel ? btn_LPBack : btn_LangTTBackgroundColor).SwatchColor);
				frame.Opacity = panel ? Math.Min(1, Math.Max(0, (double)nud_LPTransparency.Value / 100)) : 1;
				frame.BorderThickness = new Thickness(panel && !chk_LPDisableBorder.IsOn ? 1 : 0);
				frame.BorderBrush = chk_LPAeroColor.IsOn ? new SolidColorBrush(SystemParameters.WindowGlassColor) :
					SettingsControls.Brush(btn_LPBorderColor.SwatchColor);
				frame.Padding = new Thickness(panel ? (double)nud_LPBGPadding.Value : 0);
				frame.Width = panel || nud_LangTTWidth.Value <= 0 ? Double.NaN : (double)nud_LangTTWidth.Value;
				frame.Height = panel || nud_LangTTHeight.Value <= 0 ? Double.NaN : (double)nud_LangTTHeight.Value;
			});
			view.IsVisibleChanged += (_, e) => { if ((bool)e.NewValue) QueueSettingsRefresh(null, null); };
			return view;
		}

		readonly TextBlock snippetError = SecondaryText();
		SnippetHighlights snippetHighlights;

		FrameworkElement SnippetEditor() {
			var grid = new Grid();
			grid.Children.Add(txt_Snippets);
			snippetHighlights = new SnippetHighlights(txt_Snippets);
			grid.Children.Add(snippetHighlights);
			snippetError.SetResourceReference(TextBlock.ForegroundProperty, "Warning");
			AutomationProperties.SetLiveSetting(snippetError, AutomationLiveSetting.Polite);
			ShowSnippetError();
			return grid;
		}

		string snippetErrorLines = "";
		void ShowSnippetError() {
			snippetError.Text = SyncText("Проверьте границы подстановок в строках ", "Check expansion delimiters on lines ") + snippetErrorLines;
			snippetError.Visibility = snippetErrorLines.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
			if (snippetHighlights != null) snippetHighlights.MarkErrors(snippetErrorLines);
		}
	}

	// Draw only visible tokens. The existing editor keeps its text, caret, undo and keyboard commands.
	sealed class SnippetHighlights : FrameworkElement {
		static readonly Regex tokens = new Regex(@"====>|<====|->|__\w+(?=\()", RegexOptions.CultureInvariant);
		readonly TextBox editor;
		string[] errors = new string[0];

		internal SnippetHighlights(TextBox input) {
			editor = input;
			IsHitTestVisible = false;
			ClipToBounds = true;
			input.TextChanged += (_, __) => InvalidateVisual();
			input.AddHandler(ScrollViewer.ScrollChangedEvent, new ScrollChangedEventHandler((_, __) => InvalidateVisual()));
			input.IsVisibleChanged += (_, __) => InvalidateVisual();
		}

		internal void MarkErrors(string lines) {
			errors = lines.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
			InvalidateVisual();
		}

		protected override void OnRender(DrawingContext dc) {
			if (!editor.IsVisible || !editor.IsArrangeValid || editor.LineCount <= 0) return;
			int first = editor.GetFirstVisibleLineIndex(), last = editor.GetLastVisibleLineIndex();
			if (first < 0 || last < first) return;
			var border = editor.Template.FindName("PART_ContentHost", editor) as ScrollViewer;
			if (border == null) return;
			dc.PushClip(new RectangleGeometry(new Rect(border.TranslatePoint(new System.Windows.Point(), this),
				new Size(border.ViewportWidth, border.ViewportHeight))));
			var warning = TryFindResource("Warning") as Brush ?? SystemColors.WindowTextBrush;
			var accent = TryFindResource("Accent") as Brush ?? SystemColors.HighlightBrush;
			for (int line = first; line <= last && line < editor.LineCount; line++) {
				int start = editor.GetCharacterIndexFromLineIndex(line);
				if (start < 0) continue;
				if (errors.Contains((line + 1).ToString())) {
					var rect = editor.GetRectFromCharacterIndex(start);
					if (!rect.IsEmpty) dc.DrawLine(new Pen(warning, 2), new Point(0, rect.Bottom), new Point(ActualWidth, rect.Bottom));
				}
				string text = editor.GetLineText(line);
				foreach (Match token in tokens.Matches(text)) {
					var a = editor.GetRectFromCharacterIndex(start + token.Index);
					var b = editor.GetRectFromCharacterIndex(start + token.Index + token.Length - 1, true);
					if (a.IsEmpty || b.IsEmpty || b.Right < 0 || a.Left > ActualWidth) continue;
					dc.PushOpacity(token.Value.StartsWith("__", StringComparison.Ordinal) ? .13 : .24);
					dc.DrawRoundedRectangle(accent, null, Rect.Union(a, b), 2, 2);
					dc.Pop();
				}
			}
			dc.Pop();
		}
	}
}
