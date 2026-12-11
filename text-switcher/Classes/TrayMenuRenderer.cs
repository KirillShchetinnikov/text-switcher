using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Mahou {
	internal sealed class TrayMenuRenderer : ToolStripProfessionalRenderer {
		readonly MahouUI.SettingsPalette palette;

		internal TrayMenuRenderer(MahouUI.SettingsPalette palette) {
			this.palette = palette;
			RoundedEdges = false;
		}

		protected override void OnRenderToolStripBackground(ToolStripRenderEventArgs e) {
			using (var fill = new SolidBrush(palette.Surface))
				e.Graphics.FillRectangle(fill, e.AffectedBounds);
		}

		protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e) {
			var bounds = e.ToolStrip.ClientRectangle;
			using (var border = new Pen(palette.Border))
				e.Graphics.DrawRectangle(border, bounds.X, bounds.Y, bounds.Width - 1, bounds.Height - 1);
		}

		protected override void OnRenderImageMargin(ToolStripRenderEventArgs e) { }

		protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e) {
			if (!e.Item.Enabled || (!e.Item.Selected && !e.Item.Pressed)) return;

			float scale = e.Graphics.DpiX / 96f;
			var bounds = new RectangleF(4 * scale, scale,
				e.Item.Width - 8 * scale, e.Item.Height - 2 * scale);
			float diameter = Math.Min(10 * scale, Math.Min(bounds.Width, bounds.Height));
			if (diameter <= 0) return;

			var state = e.Graphics.Save();
			try {
				e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
				using (var fill = new SolidBrush(e.Item.Pressed ? palette.Pressed : palette.Selection))
				using (var shape = new GraphicsPath()) {
					shape.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
					shape.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
					shape.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
					shape.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
					shape.CloseFigure();
					e.Graphics.FillPath(fill, shape);
				}
			} finally {
				e.Graphics.Restore(state);
			}
		}

		protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e) {
			e.TextColor = e.Item.Enabled ? palette.Text : palette.Muted;
			base.OnRenderItemText(e);
		}

		protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e) {
			e.ArrowColor = e.Item.Enabled ? palette.Text : palette.Muted;
			base.OnRenderArrow(e);
		}

		protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e) {
			var bounds = e.ImageRectangle;
			float unit = Math.Min(bounds.Width, bounds.Height) / 16f;
			if (unit <= 0) return;

			float x = bounds.Left + bounds.Width / 2f;
			float y = bounds.Top + bounds.Height / 2f;
			var state = e.Graphics.Save();
			try {
				e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
				using (var pen = new Pen(e.Item.Enabled ? palette.Accent : palette.Muted, 2 * unit)) {
					pen.StartCap = pen.EndCap = LineCap.Round;
					pen.LineJoin = LineJoin.Round;
					e.Graphics.DrawLines(pen, new[] {
						new PointF(x - 4 * unit, y),
						new PointF(x - unit, y + 3 * unit),
						new PointF(x + 5 * unit, y - 3 * unit)
					});
				}
			} finally {
				e.Graphics.Restore(state);
			}
		}

		protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e) {
			int inset = (int)Math.Round(9 * e.Graphics.DpiX / 96f);
			int y = e.Item.Height / 2;
			using (var line = new Pen(palette.Border))
				e.Graphics.DrawLine(line, inset, y, e.Item.Width - inset, y);
		}
	}
}
