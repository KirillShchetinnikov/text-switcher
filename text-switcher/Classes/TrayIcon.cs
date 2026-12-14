using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Mahou {
    public class TrayIcon : IDisposable {
        static readonly Lazy<Icon> devImage = new Lazy<Icon>(() => {
            using (var stream = typeof(TrayIcon).Assembly.GetManifestResourceStream("Mahou.TextSwitcher.Dev.ico"))
                return new Icon(stream);
        });
        static readonly Lazy<Icon> devSymbolIgnoreImage = new Lazy<Icon>(() => {
            using (var bitmap = devImage.Value.ToBitmap()) {
                DrawMarker(bitmap, Color.Orange, Color.FromArgb(53, 32, 113));
                return CreateIcon(bitmap);
            }
        });
        internal static Icon DefaultImage { get { return Program.IsDevelopment ? devImage.Value : Properties.Resources.MahouTrayHD; } }
        internal static Icon WindowImage { get { return Program.IsDevelopment ? devImage.Value : Properties.Resources.Mahou; } }
        internal static Icon SymbolIgnoreImage { get { return Program.IsDevelopment ? devSymbolIgnoreImage.Value : Properties.Resources.MahouSymbolIgnoreMode; } }

        Icon layoutImage;
        internal Icon Image {
            get { return trIcon.Icon; }
            set {
                trIcon.Icon = value;
                if (layoutImage != null && layoutImage != value) {
                    layoutImage.Dispose();
                    layoutImage = null;
                }
            }
        }

        internal void SetLayoutImage(Bitmap bitmap) {
            if (Program.IsDevelopment)
                DrawMarker(bitmap, Color.FromArgb(104, 60, 211), Color.White);
            var next = CreateIcon(bitmap);
            Image = next;
            layoutImage = next;
        }

        static void DrawMarker(Bitmap bitmap, Color fill, Color outline) {
            float scale = Math.Min(bitmap.Width, bitmap.Height) / 16f;
            float size = scale * 5.5f;
            using (var graphics = Graphics.FromImage(bitmap))
            using (var border = new SolidBrush(outline))
            using (var marker = new SolidBrush(fill)) {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                graphics.FillEllipse(border, bitmap.Width - size, bitmap.Height - size, size, size);
                graphics.FillEllipse(marker, bitmap.Width - size + scale, bitmap.Height - size + scale,
                    size - 2 * scale, size - 2 * scale);
            }
        }

        internal static Icon CreateIcon(Bitmap bitmap) {
            var handle = bitmap.GetHicon();
            try {
                using (var borrowed = Icon.FromHandle(handle))
                    return (Icon)borrowed.Clone();
            } finally { WinAPI.DestroyIcon(handle); }
        }
        public event EventHandler<EventArgs> Exit, EnaDisable,
       		ShowHide, Restart, ConvertClip, TransliClip, ChangeLt, MLBAct, SwitchBL,
       		TTMouse, TTCaret, EnableSound;
        public NotifyIcon trIcon;
        ContextMenuStrip cMenu;
        readonly Font menuFont = new Font("Segoe UI", Math.Max(10f, SystemFonts.MenuFont.SizeInPoints));
        ToolStripMenuItem Exi, ShHi, EnDis, Resta, ChLa, QuTo, keepAwake;
        internal event EventHandler KeepAwakeToggled;
        // Switch Between Layouts, Tooltip on mouse
        // Tooltip on caret, Enable sounds
        public ToolStripMenuItem SwBe, TTOM, TTOC, EnSo; 
        /// <summary> Clipboard menu item. </summary>
		ToolStripMenuItem Clip, CConvert, CTransli, CLast;
        /// <summary>Initializes new tray icon.</summary>
        /// <param name="visible">State of tray icon's visibility on initialize.</param>
        public TrayIcon(bool visible) {
            trIcon = new NotifyIcon();
            trIcon.Visible = visible;
            cMenu = new ContextMenuStrip();
            trIcon.Icon = DefaultImage;
            CConvert = new ToolStripMenuItem("Convert",null,ConvertClipHandler);
            CTransli = new ToolStripMenuItem("Transliterate",null,TransliClipHandler);
            CLast = new ToolStripMenuItem("Latest: (not implemented)"); // Dynamically add the last later
            Clip = new ToolStripMenuItem("Clipboard"); Clip.DropDownItems.AddRange(new []{CConvert, CTransli, CLast});
            Exi = new ToolStripMenuItem("Exit",null,ExitHandler);
            ShHi = new ToolStripMenuItem("Show",null,ShowHideHandler);
            EnDis = new ToolStripMenuItem("Enable",null,EnaDisableHandler);
            keepAwake = new ToolStripMenuItem("Turn keep awake on", null, (_, e) => {
                if (KeepAwakeToggled != null) KeepAwakeToggled(this, e);
            });
            Resta = new ToolStripMenuItem("Restart",null,RestartHandler);
            ChLa = new ToolStripMenuItem("Change layout",null,ChangeLayout);
            SwBe = new ToolStripMenuItem("Switch between layouts",null,SwitchBetweenToggle);
            TTOM = new ToolStripMenuItem("Tooltip mouse",null,TooltipOnMouseToggle);
            TTOC = new ToolStripMenuItem("Tooltip caret",null,TooltipOnCaretToggle);
            EnSo = new ToolStripMenuItem("Enable sounds",null,EnableSoundsToggle);
            QuTo = new ToolStripMenuItem("Extra"); QuTo.DropDownItems.AddRange(new []{SwBe, TTOM, TTOC, EnSo});
            EnDis.Checked = true;
            cMenu.Items.Add(ShHi);
            cMenu.Items.Add(Clip);
            cMenu.Items.Add(QuTo);
            cMenu.Items.Add(EnDis);
            cMenu.Items.Add(ChLa);
            cMenu.Items.Add(keepAwake);
            cMenu.Items.Add(new ToolStripSeparator());
            cMenu.Items.Add(Resta);
            cMenu.Items.Add(Exi);
            trIcon.Text = Program.DisplayName;
            trIcon.ContextMenuStrip = cMenu;
            trIcon.MouseClick += (_,__) => { if (__.Button == MouseButtons.Left) MLBAction(_,__); };
            trIcon.MouseDoubleClick += (_,__) => { if (__.Button == MouseButtons.Left) MLBAction(_,__); };
        }
        public void Dispose() {
            trIcon.Dispose();
            cMenu.Dispose();
            menuFont.Dispose();
            if (layoutImage != null) {
                layoutImage.Dispose();
                layoutImage = null;
            }
        }
        public void CheckShHi(bool shhi) {
        	ShHi.Checked = shhi;
        }
        public void CheckEnDis(bool endis) {
        	EnDis.Checked = endis;
        }
        internal void SetKeepAwake(bool enabled, string text) {
            keepAwake.Checked = enabled;
            keepAwake.Text = text;
        }
        internal void SetMenuVisibility(bool clipboard, bool quickToggle, bool toggleEnabled,
                                        bool switchLayout, bool showKeepAwake, bool restart) {
            Clip.Available = clipboard;
            QuTo.Available = quickToggle;
            EnDis.Available = toggleEnabled;
            ChLa.Available = switchLayout;
            keepAwake.Available = showKeepAwake;
            Resta.Available = restart;
        }
        internal void SetMenuTheme(MahouUI.SettingsPalette palette) {
            var renderer = palette.HighContrast ? null : new TrayMenuRenderer(palette);
            foreach (var menu in new ToolStripDropDown[] { cMenu, Clip.DropDown, QuTo.DropDown }) {
                if (palette.HighContrast) {
                    menu.RenderMode = ToolStripRenderMode.System;
                    menu.ResetBackColor();
                    menu.ResetForeColor();
                    menu.ResetFont();
                } else {
                    menu.Renderer = renderer;
                    menu.BackColor = palette.Surface;
                    menu.ForeColor = palette.Text;
                    menu.Font = menuFont;
                }
            }
        }
        /// <summary>Toggle show tooltip around mouse event handler.</summary>
        void TooltipOnMouseToggle(object sender, EventArgs e) {
            if (TTMouse != null) TTMouse(this, null);
        }
        /// <summary>Toggle show tooltip around caret event handler.</summary>
        void TooltipOnCaretToggle(object sender, EventArgs e) {
            if (TTCaret != null) TTCaret(this, null);
        }
        /// <summary>Toggle enable sounds event handler.</summary>
        void EnableSoundsToggle(object sender, EventArgs e) {
            if (EnableSound != null) EnableSound(this, null);
        }
        /// <summary>Toggle switch between layouts event handler.</summary>
        void SwitchBetweenToggle(object sender, EventArgs e) {
            if (SwitchBL != null) SwitchBL(this, null);
        }
        /// <summary>Transliterate the text in clipboard.</summary>
        void TransliClipHandler(object sender, EventArgs e) {
            if (TransliClip != null) TransliClip(this, null);
        }
        /// <summary>Convert the text in clipboard.</summary>
        void ConvertClipHandler(object sender, EventArgs e) {
            if (ConvertClip != null) ConvertClip(this, null);
        }
        /// <summary>Toggle Mahou, enable/disable event handler..</summary>
        void EnaDisableHandler(object sender, EventArgs e) {
            if (EnaDisable != null) EnaDisable(this, null);
        }
        /// <summary>Restart event handler..</summary>
        void ChangeLayout(object sender, EventArgs e) {
            if (ChangeLt != null) ChangeLt(this, null);
        }
        /// <summary>Restart event handler..</summary>
        void RestartHandler(object sender, EventArgs e) {
            if (Restart != null) Restart(this, null);
        }
        /// <summary>Exit event handler..</summary>
        void ExitHandler(object sender, EventArgs e) {
            if (Exit != null) Exit(this, null);
        }
        /// <summary>ShowHide event handler..</summary>
        void ShowHideHandler(object sender, EventArgs e) {
            if (ShowHide != null) ShowHide(this, null);
        }
        /// <summary>ShowHide event handler..</summary>
        void MLBAction(object sender, EventArgs e) {
            if (MLBAct != null) MLBAct(sender, e);
        }
        /// <summary> Resets action for left mouse button click. </summary>
        public void MLBActReset() {
        	MLBAct = null;
        }
        /// <summary>Hides tray icon.</summary>
        public void Hide() {
        	if ((MahouUI.TrayFlags || MahouUI.TrayText) && MMain.mahou != null && MMain.mahou.flagsCheck != null)
        		MMain.mahou.flagsCheck.Stop();
            trIcon.Visible = false;
        }
        /// <summary>Shows tray icon.</summary>
        public void Show() {
        	if (MahouUI.TrayFlags || MahouUI.TrayText)
        		MMain.mahou.flagsCheck.Start();
            trIcon.Visible = true;
        }
        /// <summary>Refreshes tray icon various text.</summary>
        public void RefreshText(string TrText, string ShHiText, string ExiText, string EnaDisText,
                                string RestartText, string ConvClipText, string TransliClipText, 
                                string ClipbText, string LatestText, string ChLaText, string SwitchBetween,
                                string TTMouse, string TTCaret, string EnaSounds, string QuickToggle) {
            trIcon.Text = TrText;
            if (!String.IsNullOrEmpty(ShHiText))
            	ShHi.Text = ShHiText;
            if (!String.IsNullOrEmpty(ExiText))
            	Exi.Text = ExiText;
            if (!String.IsNullOrEmpty(EnaDisText))
            	EnDis.Text = EnaDisText;
            if (!String.IsNullOrEmpty(ChLaText))
            	ChLa.Text = ChLaText;
            if (!String.IsNullOrEmpty(RestartText))
            	Resta.Text = RestartText;
            if (!String.IsNullOrEmpty(ConvClipText))
            	CConvert.Text = ConvClipText;
            if (!String.IsNullOrEmpty(TransliClipText))
            	CTransli.Text = TransliClipText;
            if (!String.IsNullOrEmpty(ClipbText))
            	Clip.Text = ClipbText;
            if (!String.IsNullOrEmpty(LatestText))
            	CLast.Text = LatestText;
            if (!String.IsNullOrEmpty(SwitchBetween))
            	SwBe.Text = SwitchBetween;
            if (!String.IsNullOrEmpty(TTMouse))
            	TTOM.Text = TTMouse;
            if (!String.IsNullOrEmpty(TTCaret))
            	TTOC.Text = TTCaret;
            if (!String.IsNullOrEmpty(EnaSounds))
            	EnSo.Text = EnaSounds;
            if (!String.IsNullOrEmpty(QuickToggle))
            	QuTo.Text = QuickToggle;
        }
    }
}
