using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Management;
using System.Net;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MacVMStudio
{
    public class AppConfig
    {
        public string Lang = "vi";
        public string Theme = "auto";
        public bool WindowGlass = true;
        public string QemuPath = "";
        public string Mode = "native";
        public string VmName = "macos-vm";
        public string MacOS = "tahoe";
        public string InstallSource = "online"; // "online", "offline", "local_installer", "existing_disk"
        public string LocalImagePath = "";
        public string DiskImportMode = "copy"; // "copy" or "in-place"
        public bool OfflineDisableNet = true;
        public string GpuName = "";
        public string GpuAdapterKey = "";
        public bool UseBasicGraphics;
        public int Cores = 4;
        public int RamGB = 8;
        public int DiskGB = 128;
        public string Resolution = "1920x1080";
        public int Displays = 1;
        public bool Borderless = false;
        public string ActivePreset = ""; // "" (default dark), "rec", or "max"
        public string Smbios = "iMac20,1";
        public string BootArgs = "keepsyms=1 tlbto_us=0 vti=9";
        public bool PinPCores = true;
        public bool DisableSip = true;
        public bool PassRealSmbiosRam = true;
        public bool PassRealCpuName = true;
        public bool GrabKeyboard = true;
        public bool PcMouseMode = true;
        public bool BlockAutoUpdate = true;
        public bool LowLatencyAudio = true;
    }

    internal static class MacTheme
    {
        public static bool Light { get; set; }

        private static readonly int[,] Palette =
        {
            { 0x0E1624, 0xD9E9F8 },
            { 0x192639, 0xF2F8FF },
            { 0x141F31, 0xE8F3FD },
            { 0x131D2D, 0xEAF3FD },
            { 0x1D2D40, 0xF3FAFF },
            { 0x496584, 0x9DB5CE },
            { 0x2D2D35, 0xC3D4E6 },
            { 0x223549, 0xE3EFFB },
            { 0x101014, 0xF6FAFF },
            { 0x1F66D0, 0x205CB6 },
            { 0x30D158, 0x127842 },
            { 0xFF453A, 0xB42635 },
            { 0xFF9F0A, 0x8B5208 },
            { 0x5E5CE6, 0x5043AA },
            { 0x32ADE6, 0x086886 },
            { 0x303038, 0xE8F1FB },
            { 0x44444E, 0x9EB5CD },
            { 0xF5F5F7, 0x182D48 },
            { 0xA6A6B0, 0x3D5571 },
            { 0x9EB1C9, 0x506982 }
        };

        public static bool GlassEnabled;

        public static Color Canvas { get { return Tone(0x0E1624, 0xD9E9F8); } }
        public static Color Toolbar { get { return Tone(0x192639, 0xF2F8FF); } }
        public static Color SetupBar { get { return Tone(0x141F31, 0xE8F3FD); } }
        public static Color Footer { get { return Tone(0x131D2D, 0xEAF3FD); } }
        public static Color Card { get { return Tone(0x1D2D40, 0xF3FAFF); } }
        public static Color CardBorder { get { return Tone(0x496584, 0x9DB5CE); } }
        public static Color Divider { get { return Tone(0x2D2D35, 0xC3D4E6); } }
        public static Color Input { get { return Tone(0x223549, 0xE3EFFB); } }
        public static Color ConsoleBg { get { return Tone(0x101014, 0xF6FAFF); } }
        public static Color Blue { get { return Tone(0x1F66D0, 0x205CB6); } }
        public static Color Green { get { return Tone(0x30D158, 0x127842); } }
        public static Color Red { get { return Tone(0xFF453A, 0xB42635); } }
        public static Color Amber { get { return Tone(0xFF9F0A, 0x8B5208); } }
        public static Color Indigo { get { return Tone(0x5E5CE6, 0x5043AA); } }
        public static Color Teal { get { return Tone(0x32ADE6, 0x086886); } }
        public static Color NeutralBtn { get { return Tone(0x303038, 0xE8F1FB); } }
        public static Color NeutralBorder { get { return Tone(0x44444E, 0x9EB5CD); } }
        public static Color TextPrimary { get { return Tone(0xF5F5F7, 0x182D48); } }
        public static Color TextSecondary { get { return Tone(0xA6A6B0, 0x3D5571); } }
        public static Color TextMuted { get { return Tone(0x9EB1C9, 0x506982); } }

        public static Color Tone(int dark, int light)
        {
            return Color.FromArgb(unchecked((int)0xFF000000) | (Light ? light : dark));
        }

        public static Color Recolor(Color color)
        {
            if (color.A != 255) return color;
            int rgb = color.ToArgb() & 0xFFFFFF;
            for (int i = 0; i < Palette.GetLength(0); i++)
                if (rgb == Palette[i, Light ? 0 : 1]) return Tone(Palette[i, 0], Palette[i, 1]);
            return color;
        }

        public static bool ResolveLight(string mode)
        {
            if (mode == "light") return true;
            if (mode == "dark" || SystemInformation.HighContrast) return false;
            try
            {
                return object.Equals(Microsoft.Win32.Registry.GetValue(
                    @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 0), 1);
            }
            catch { return false; }
        }

        public static GraphicsPath RoundedRect(Rectangle r, int radius)
        {
            var path = new GraphicsPath();
            if (r.Width < 1 || r.Height < 1) return path;
            int d = Math.Max(2, radius * 2);
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            path.AddArc(r.X, r.Y, d, d, 180, 90);
            path.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            path.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            path.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        public static Color Adjust(Color c, int delta)
        {
            int r = Math.Max(0, Math.Min(255, c.R + delta));
            int g = Math.Max(0, Math.Min(255, c.G + delta));
            int b = Math.Max(0, Math.Min(255, c.B + delta));
            return Color.FromArgb(c.A, r, g, b);
        }

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        public static void ApplyDarkTitleBar(IntPtr handle)
        {
            try
            {
                int dark = Light ? 0 : 1;
                if (DwmSetWindowAttribute(handle, 20, ref dark, sizeof(int)) != 0)
                    DwmSetWindowAttribute(handle, 19, ref dark, sizeof(int));
                int backdrop = 3;
                if (DwmSetWindowAttribute(handle, 38, ref backdrop, sizeof(int)) == 0) return;
                int cap = (Toolbar.B << 16) | (Toolbar.G << 8) | Toolbar.R;
                DwmSetWindowAttribute(handle, 35, ref cap, sizeof(int));
            }
            catch { }
        }
    }

    internal sealed class MacGlassCanvas : Panel
    {
        private readonly VScrollBar _scroll = new VScrollBar { Dock = DockStyle.Right, Visible = false, TabStop = false };
        public readonly Panel Content = new Panel { BackColor = Color.Transparent };

        public MacGlassCanvas()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            BackColor = Color.Transparent;
            Controls.Add(Content);
            Controls.Add(_scroll);
            _scroll.ValueChanged += delegate
            {
                Content.Top = -_scroll.Value;
                Content.Invalidate(true);
            };
        }

        public int ScrollOffset { get { return _scroll.Value; } }

        public int ContentWidth(int height)
        {
            return ClientSize.Width - (height > ClientSize.Height ? SystemInformation.VerticalScrollBarWidth : 0);
        }

        public void SetExtent(int height, int line)
        {
            int viewport = Math.Max(1, ClientSize.Height);
            _scroll.LargeChange = viewport;
            _scroll.SmallChange = line;
            _scroll.Maximum = Math.Max(viewport, height) - 1;
            ScrollTo(_scroll.Value);
            _scroll.Visible = height > viewport;
            Content.SetBounds(0, -_scroll.Value, Math.Max(1, ContentWidth(height)), Math.Max(height, viewport));
        }

        public void ScrollTo(int top)
        {
            _scroll.Value = Math.Max(0, Math.Min(top, _scroll.Maximum - _scroll.LargeChange + 1));
        }

        public void TrackFocus(Control parent)
        {
            foreach (Control child in parent.Controls)
            {
                if (child.TabStop)
                    child.Enter += delegate
                    {
                        int top = child.Top;
                        for (Control ancestor = child.Parent; ancestor != Content; ancestor = ancestor.Parent)
                            top += ancestor.Top;
                        int bottom = top + Math.Min(child.Height, ClientSize.Height);
                        if (top < ScrollOffset) ScrollTo(top);
                        else if (bottom > ScrollOffset + ClientSize.Height) ScrollTo(bottom - ClientSize.Height);
                    };
                TrackFocus(child);
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            int lines = SystemInformation.MouseWheelScrollLines;
            int step = lines < 0 ? _scroll.LargeChange : lines * _scroll.SmallChange;
            ScrollTo(ScrollOffset - e.Delta * step / SystemInformation.MouseWheelScrollDelta);
            var handled = e as HandledMouseEventArgs;
            if (handled != null) handled.Handled = true;
            base.OnMouseWheel(e);
        }

    }

    internal sealed class MacGlassBackdrop : IDisposable
    {
        private Bitmap _backdrop;
        private bool _backdropIsLight;

        public void Draw(Graphics graphics, Size size, Rectangle clip)
        {
            clip.Intersect(new Rectangle(Point.Empty, size));
            if (clip.Width > 0 && clip.Height > 0)
                graphics.DrawImage(GetImage(size), clip, clip, GraphicsUnit.Pixel);
        }

        public static void DrawRim(Graphics graphics, Control origin, Rectangle rect, GraphicsPath outline, int radius)
        {
            var form = origin.FindForm() as MainForm;
            if (form == null) return;
            int x = rect.X, y = rect.Y;
            for (Control node = origin; node != form; node = node.Parent)
            {
                x += node.Left;
                y += node.Top;
            }
            int depth = Math.Max(2, Math.Min(7, rect.Height / 6));
            var inner = Rectangle.Inflate(rect, -depth, -depth);
            var sample = Rectangle.Intersect(new Rectangle(x + depth, y + depth,
                rect.Width - depth * 2, rect.Height - depth * 2), form.ClientRectangle);
            if (sample.Width <= 0 || sample.Height <= 0 || inner.Width <= 0 || inner.Height <= 0) return;
            var state = graphics.Save();
            try
            {
                graphics.SetClip(outline, CombineMode.Intersect);
                using (var face = MacTheme.RoundedRect(inner, Math.Max(2, radius - depth)))
                    graphics.SetClip(face, CombineMode.Exclude);
                graphics.DrawImage(form.GlassBackdrop.GetImage(form.ClientSize), rect, sample, GraphicsUnit.Pixel);
            }
            finally { graphics.Restore(state); }
        }

        private Bitmap GetImage(Size size)
        {
            if (_backdrop != null && _backdrop.Size == size && _backdropIsLight == MacTheme.Light)
                return _backdrop;
            Dispose();
            var bounds = new Rectangle(0, 0, Math.Max(1, size.Width), Math.Max(1, size.Height));
            _backdrop = new Bitmap(bounds.Width, bounds.Height);
            _backdropIsLight = MacTheme.Light;
            using (var graphics = Graphics.FromImage(_backdrop))
            {
                using (var fill = new LinearGradientBrush(bounds, MacTheme.Tone(0x10182D, 0xE8E7FF),
                    MacTheme.Tone(0x122940, 0xBBE9EB), 42f))
                    graphics.FillRectangle(fill, bounds);
                PaintGlow(graphics, bounds, 0.14f, 0.20f, MacTheme.Tone(0x423466, 0xC6B6FA));
                PaintGlow(graphics, bounds, 0.88f, 0.78f, MacTheme.Tone(0x0E5961, 0xA7E7DE));
                PaintGlow(graphics, bounds, 0.63f, 0.34f, MacTheme.Tone(0x294A76, 0xA9CAFF));
                PaintGlow(graphics, bounds, 0.12f, 0.86f, MacTheme.Tone(0x253673, 0xD5E5FF));
            }
            return _backdrop;
        }

        public void Dispose()
        {
            if (_backdrop == null) return;
            _backdrop.Dispose();
            _backdrop = null;
        }

        private static void PaintGlow(Graphics graphics, Rectangle bounds, float x, float y, Color color)
        {
            var ellipse = new RectangleF(bounds.X + (x - 0.52f) * bounds.Width,
                bounds.Y + (y - 0.65f) * bounds.Height, 1.04f * bounds.Width, 1.30f * bounds.Height);
            using (var shape = new GraphicsPath())
            {
                shape.AddEllipse(ellipse);
                using (var glow = new PathGradientBrush(shape))
                {
                    glow.CenterColor = color;
                    glow.SurroundColors = new[] { Color.FromArgb(0, color) };
                    graphics.FillPath(glow, shape);
                }
            }
        }
    }

    internal static class MacGlass
    {
        public static void Draw(Graphics graphics, Control origin, Rectangle rect, int radius,
            Color tint, int strength, Color border)
        {
            if (rect.Width < 2 || rect.Height < 2) return;
            bool glass = MacTheme.GlassEnabled;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var shape = MacTheme.RoundedRect(rect, radius))
            {
                if (glass && strength < 180)
                    MacGlassBackdrop.DrawRim(graphics, origin, rect, shape, radius);

                int topAlpha = glass ? Math.Min(255, strength + 38) : 255;
                int bottomAlpha = glass ? strength : 255;
                using (var fill = new LinearGradientBrush(rect,
                    Color.FromArgb(topAlpha, MacTheme.Adjust(tint, glass ? 17 : 0)),
                    Color.FromArgb(bottomAlpha, tint), 112f))
                    graphics.FillPath(fill, shape);

                if (!glass && border == Color.Transparent) return;
                Color edge = glass ? Color.FromArgb(MacTheme.Light ? 110 : 158,
                    border == Color.Transparent ? MacTheme.CardBorder : border) : border;
                using (var pen = new Pen(edge))
                    graphics.DrawPath(pen, shape);

                if (!glass || rect.Width < 8 || rect.Height < 8) return;
                var inside = Rectangle.Inflate(rect, -1, -1);
                using (var rim = MacTheme.RoundedRect(inside, Math.Max(2, radius - 1)))
                using (var reflection = new LinearGradientBrush(inside, Color.White, Color.Transparent, 115f))
                {
                    reflection.InterpolationColors = new ColorBlend
                    {
                        Colors = new[] { Color.FromArgb(237, Color.White), Color.FromArgb(75, Color.White),
                            Color.FromArgb(14, Color.White), Color.FromArgb(132, Color.White) },
                        Positions = new[] { 0f, 0.24f, 0.64f, 1f }
                    };
                    using (var pen = new Pen(reflection, 1.15f))
                        graphics.DrawPath(pen, rim);
                }
            }
        }
    }

    internal class MacCard : Panel
    {
        public int Radius = 12;
        public Color FillColor = MacTheme.Card;
        public Color BorderColor = MacTheme.CardBorder;

        public MacCard()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            SetStyle(ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
        }

        protected override void OnControlAdded(ControlEventArgs e)
        {
            base.OnControlAdded(e);
            if (e.Control is Label)
                e.Control.BackColor = Color.Transparent;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var rect = new Rectangle(0, 0, Width - 1, Height - 1);
            int radius = Radius < 16 && Height > 64 ? 16 : Radius;
            MacGlass.Draw(e.Graphics, this, rect, radius, FillColor,
                MacTheme.Light ? 45 : 61, BorderColor);
        }
    }

    internal class MacButton : Control
    {
        public Color FillColor = MacTheme.NeutralBtn;
        public Color BorderColor = Color.Transparent;
        public int Radius = 8;
        private bool _hover;
        private bool _down;
        private int _sheen;
        private System.Windows.Forms.Timer _sheenTimer;

        public MacButton()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            ForeColor = MacTheme.TextPrimary;
            Font = new Font("Segoe UI Semibold", 8.75f, FontStyle.Bold);
            Cursor = Cursors.Hand;
            TabStop = true;
            AccessibleRole = AccessibleRole.PushButton;
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space || e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                OnClick(EventArgs.Empty);
            }
            base.OnKeyDown(e);
        }

        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; AnimateSheen(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _down = false; AnimateSheen(); base.OnMouseLeave(e); }
        protected override void OnTextChanged(EventArgs e) { base.OnTextChanged(e); Invalidate(); }

        private void AnimateSheen()
        {
            if (!SystemInformation.IsMenuAnimationEnabled || SystemInformation.HighContrast)
            {
                _sheen = _hover ? 18 : 0;
                Invalidate();
                return;
            }
            if (_sheenTimer == null)
            {
                _sheenTimer = new System.Windows.Forms.Timer { Interval = 16 };
                _sheenTimer.Tick += delegate
                {
                    _sheen = Math.Max(0, Math.Min(18, _sheen + (_hover ? 3 : -3)));
                    Invalidate();
                    if (_sheen == 0 || _sheen == 18) _sheenTimer.Stop();
                };
            }
            _sheenTimer.Start();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && _sheenTimer != null) _sheenTimer.Dispose();
            base.Dispose(disposing);
        }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _down = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _down = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            if (Width < 2 || Height < 2) return;
            Color bg = !Enabled ? MacTheme.Input
                     : _down ? MacTheme.Adjust(FillColor, -18)
                     : MacTheme.Adjust(FillColor, MacTheme.Light ? -_sheen : _sheen);
            bool neutral = FillColor == MacTheme.NeutralBtn || !Enabled;
            int strength = neutral ? (_down ? 136 : 71 + _sheen * 2) : (_down ? 248 : 226);
            var rect = new Rectangle(0, 0, Width - 1, Height - 1);
            var edge = _hover && BorderColor != Color.Transparent ? MacTheme.Adjust(BorderColor, 20) : BorderColor;
            int radius = MacTheme.GlassEnabled ? Math.Max(Radius, Math.Min(15, Height / 3)) : Radius;
            MacGlass.Draw(e.Graphics, this, rect, radius, bg, strength, edge);
            if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(e.Graphics, Rectangle.Inflate(rect, -3, -3));
            TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(4, 0, Math.Max(1, Width - 8), Height),
                Enabled ? (FillColor == MacTheme.Green && !MacTheme.Light ? Color.FromArgb(14, 26, 18) : FillColor == MacTheme.Blue || FillColor == MacTheme.Green || FillColor == MacTheme.Red || FillColor == MacTheme.Indigo ? Color.White : ForeColor) : MacTheme.TextMuted,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    internal class MacStatusPill : Control
    {
        public Color DotColor = MacTheme.Amber;

        public MacStatusPill()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            ForeColor = MacTheme.TextPrimary;
            Font = new Font("Segoe UI Semibold", 8.25f, FontStyle.Bold);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var rect = new Rectangle(0, 0, Width - 1, Height - 1);
            int rad = Height / 2;
            Color tint = Color.FromArgb((DotColor.R + 2 * MacTheme.Input.R) / 3,
                (DotColor.G + 2 * MacTheme.Input.G) / 3, (DotColor.B + 2 * MacTheme.Input.B) / 3);
            MacGlass.Draw(e.Graphics, this, rect, rad, tint, 80, DotColor);
            int dotSize = 7;
            int dy = (Height - dotSize) / 2;
            using (var dotBrush = new SolidBrush(DotColor))
                e.Graphics.FillEllipse(dotBrush, 10, dy, dotSize, dotSize);
            TextRenderer.DrawText(e.Graphics, Text, Font, new Rectangle(22, 0, Width - 26, Height),
                ForeColor, TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    internal class MacSegmentedControl : Control
    {
        private string[] _items = new[] { "A", "B" };
        private int _selectedIndex;
        private int _hoverIndex = -1;
        public Color ActiveFill = MacTheme.Blue;
        public event EventHandler SelectedIndexChanged;

        public string[] Items
        {
            get { return _items; }
            set { _items = value ?? new string[0]; Invalidate(); }
        }

        public int SelectedIndex
        {
            get { return _selectedIndex; }
            set
            {
                if (value < 0 || value >= _items.Length || value == _selectedIndex) return;
                _selectedIndex = value;
                Invalidate();
                if (SelectedIndexChanged != null) SelectedIndexChanged(this, EventArgs.Empty);
            }
        }

        public MacSegmentedControl()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Color.Transparent;
            Font = new Font("Segoe UI Semibold", 8.5f, FontStyle.Bold);
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        protected override bool IsInputKey(Keys keyData)
        {
            var key = keyData & Keys.KeyCode;
            return key == Keys.Left || key == Keys.Right || base.IsInputKey(keyData);
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Left) SelectedIndex--;
            if (e.KeyCode == Keys.Right) SelectedIndex++;
            base.OnKeyDown(e);
        }

        private int HitIndex(int x)
        {
            if (_items.Length == 0 || Width <= 6) return -1;
            int idx = (int)((x - 3) / (Width - 6.0) * _items.Length);
            return Math.Max(0, Math.Min(_items.Length - 1, idx));
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            int h = HitIndex(e.X);
            if (h != _hoverIndex) { _hoverIndex = h; Invalidate(); }
            base.OnMouseMove(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hoverIndex = -1;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) SelectedIndex = HitIndex(e.X);
            base.OnMouseClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var outer = new Rectangle(0, 0, Width - 1, Height - 1);
            int radius = MacTheme.GlassEnabled ? Math.Min(17, Height / 2) : 8;
            MacGlass.Draw(e.Graphics, this, outer, radius, MacTheme.Input, 66, MacTheme.CardBorder);
            if (_items.Length == 0) return;
            float segW = (Width - 6f) / _items.Length;
            for (int i = 0; i < _items.Length; i++)
            {
                int left = 3 + (int)Math.Round(i * segW);
                int right = 3 + (int)Math.Round((i + 1) * segW);
                var r = new Rectangle(left, 3, right - left, Height - 6);
                if (i == _selectedIndex)
                {
                    MacGlass.Draw(e.Graphics, this, r, Math.Max(2, radius - 3), ActiveFill, 225, Color.Transparent);
                }
                else if (i == _hoverIndex)
                {
                    using (var thumb = MacTheme.RoundedRect(r, Math.Max(2, radius - 3)))
                    using (var tb = new SolidBrush(MacTheme.Adjust(MacTheme.Input, MacTheme.Light ? -12 : 18)))
                        e.Graphics.FillPath(tb, thumb);
                }
                Color fg = i == _selectedIndex ? Color.White : MacTheme.TextSecondary;
                TextRenderer.DrawText(e.Graphics, _items[i], Font, r, fg,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            }
        }
    }

    internal class MacToggleSwitch : Control
    {
        private bool _checked;
        public event EventHandler CheckedChanged;

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked == value) return;
                _checked = value;
                Invalidate();
                if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
            }
        }

        public MacToggleSwitch()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            Size = new Size(40, 21);
            BackColor = Color.Transparent;
            Cursor = Cursors.Hand;
        }

        protected override void OnClick(EventArgs e)
        {
            Checked = !Checked;
            base.OnClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            Color track = _checked ? MacTheme.Green : MacTheme.NeutralBorder;
            MacGlass.Draw(e.Graphics, this, r, Height / 2, track, _checked ? 220 : 115, MacTheme.CardBorder);
            int pad = 2;
            int knob = Height - pad * 2 - 1;
            int kx = _checked ? Width - knob - pad - 1 : pad;
            MacGlass.Draw(e.Graphics, this, new Rectangle(kx, pad, knob, knob),
                knob / 2, Color.White, 223, Color.Transparent);
        }
    }

    internal class MacStepper : Control
    {
        private int _min = 1, _max = 100, _val = 1, _step = 1;
        public string Suffix = "";
        private MacButton _btnMinus, _btnPlus;
        public event EventHandler ValueChanged;

        public int Minimum { get { return _min; } set { _min = value; if (_val < _min) Value = _min; } }
        public int Maximum { get { return _max; } set { _max = Math.Max(_min, value); if (_val > _max) Value = _max; } }
        public int Increment { get { return _step; } set { _step = Math.Max(1, value); } }

        public int Value
        {
            get { return _val; }
            set
            {
                int nv = Math.Max(_min, Math.Min(_max, value));
                if (nv == _val) { Invalidate(); return; }
                _val = nv;
                Invalidate();
                if (ValueChanged != null) ValueChanged(this, EventArgs.Empty);
            }
        }

        public MacStepper()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            Size = new Size(124, 28);
            BackColor = Color.Transparent;

            _btnMinus = new MacButton { Text = "−", Size = new Size(26, 22), Radius = 6, FillColor = MacTheme.NeutralBtn };
            _btnPlus = new MacButton { Text = "+", Size = new Size(26, 22), Radius = 6, FillColor = MacTheme.NeutralBtn };
            _btnMinus.Click += (s, e) => Value = _val - _step;
            _btnPlus.Click += (s, e) => Value = _val + _step;
            Controls.Add(_btnMinus);
            Controls.Add(_btnPlus);
            LayoutButtons();
        }

        private void LayoutButtons()
        {
            if (_btnMinus == null || _btnPlus == null) return;
            int pad = Math.Max(2, Height / 9);
            int buttonHeight = Math.Max(1, Height - pad * 2);
            int buttonWidth = Math.Min(buttonHeight + pad, Math.Max(1, (Width - pad * 4) / 4));
            _btnMinus.SetBounds(pad, pad, buttonWidth, buttonHeight);
            _btnPlus.SetBounds(Width - pad - buttonWidth, pad, buttonWidth, buttonHeight);
        }

        protected override bool ScaleChildren { get { return false; } }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutButtons();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            MacGlass.Draw(e.Graphics, this, r, Math.Min(14, Height / 2),
                MacTheme.Input, 72, MacTheme.CardBorder);
            string txt = _val + (string.IsNullOrEmpty(Suffix) ? "" : " " + Suffix);
            using (var f = new Font("Segoe UI Semibold", 8.75f, FontStyle.Bold))
            {
                int left = _btnMinus.Right + 2;
                int width = Math.Max(1, _btnPlus.Left - left - 2);
                TextRenderer.DrawText(e.Graphics, txt, f, new Rectangle(left, 0, width, Height),
                    MacTheme.TextPrimary, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            }
        }
    }

    internal class MacAppIcon : Control
    {
        public MacAppIcon()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.SupportsTransparentBackColor, true);
            Size = new Size(34, 34);
            BackColor = Color.Transparent;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            MacGlassIcon.Draw(e.Graphics, Math.Min(Width, Height), MacTheme.Light);
        }
    }

    internal static class MacGlassIcon
    {
        public static void Draw(Graphics graphics, int size, bool light)
        {
            if (size < 2) return;
            var state = graphics.Save();
            try
            {
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                graphics.ScaleTransform(size / 100f, size / 100f);
                var tile = new Rectangle(3, 3, 93, 93);
                using (var outline = MacTheme.RoundedRect(tile, 25))
                using (var body = new LinearGradientBrush(tile,
                    light ? Color.FromArgb(211, 121, 169, 255) : Color.FromArgb(231, 65, 116, 222),
                    Color.FromArgb(248, 40, 40, 125), 117f))
                using (var rim = new Pen(Color.FromArgb(207, Color.White), 2f))
                {
                    graphics.FillPath(body, outline);
                    graphics.DrawPath(rim, outline);
                }
                var inset = new Rectangle(13, 13, 73, 59);
                using (var reflection = MacTheme.RoundedRect(inset, 18))
                using (var sheen = new LinearGradientBrush(inset, Color.FromArgb(159, Color.White),
                    Color.FromArgb(0, Color.White), 105f))
                    graphics.FillPath(sheen, reflection);

                var mark = new[] { new Point(27, 70), new Point(27, 37), new Point(50, 61),
                    new Point(73, 37), new Point(73, 70) };
                using (var shade = new Pen(Color.FromArgb(111, 20, 27, 87), 11f) { LineJoin = LineJoin.Round,
                    StartCap = LineCap.Round, EndCap = LineCap.Round })
                using (var glyph = new Pen(Color.White, 7f) { LineJoin = LineJoin.Round,
                    StartCap = LineCap.Round, EndCap = LineCap.Round })
                {
                    graphics.DrawLines(shade, mark);
                    graphics.DrawLines(glyph, mark);
                }
            }
            finally { graphics.Restore(state); }
        }
    }

    internal class MacProgressBar : Control
    {
        private int _val;
        public bool Indeterminate;
        public bool PulseActive;
        public float AnimPhase;
        public Color BarColor = MacTheme.Blue;

        public int Value
        {
            get { return _val; }
            set
            {
                int v = Math.Max(0, Math.Min(100, value));
                if (v != _val) { _val = v; Invalidate(); }
            }
        }

        public MacProgressBar()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            Size = new Size(400, 10);
            BackColor = Color.FromArgb(24, 24, 30);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            int h = Math.Max(6, Height - 1);
            int rad = Math.Max(3, h / 2);
            var track = new Rectangle(0, 0, Width - 1, h);
            using (var tp = MacTheme.RoundedRect(track, rad))
            using (var tb = new SolidBrush(Color.FromArgb(40, 40, 50)))
                g.FillPath(tb, tp);

            if (Indeterminate)
            {
                int segW = Math.Max(46, Width / 4);
                int travel = Width + segW;
                int x = (int)((AnimPhase % 1.0f) * travel) - segW;
                using (var tp = MacTheme.RoundedRect(track, rad))
                {
                    g.SetClip(tp);
                    var seg = new Rectangle(x, 0, segW, h);
                    using (var br = new LinearGradientBrush(seg, Color.FromArgb(30, BarColor), BarColor, 0f))
                    {
                        var cb = new ColorBlend
                        {
                            Colors = new[] { Color.FromArgb(0, BarColor), BarColor, Color.FromArgb(220, Color.White), BarColor, Color.FromArgb(0, BarColor) },
                            Positions = new[] { 0f, 0.3f, 0.5f, 0.7f, 1f }
                        };
                        br.InterpolationColors = cb;
                        g.FillRectangle(br, seg);
                    }
                    g.ResetClip();
                }
            }
            else if (_val > 0)
            {
                int fw = Math.Max(h, (int)Math.Round((Width - 1) * (_val / 100.0)));
                var fillRect = new Rectangle(0, 0, Math.Min(Width - 1, fw), h);
                using (var fp = MacTheme.RoundedRect(fillRect, rad))
                using (var fb = new LinearGradientBrush(fillRect, BarColor, MacTheme.Adjust(BarColor, 26), 0f))
                {
                    g.FillPath(fb, fp);
                    if (PulseActive && fw > 24)
                    {
                        g.SetClip(fp);
                        int sw = 48;
                        int sx = (int)((AnimPhase % 1.0f) * (fw + sw)) - sw;
                        var shim = new Rectangle(sx, 0, sw, h);
                        using (var sb = new LinearGradientBrush(shim, Color.FromArgb(0, 255, 255, 255), Color.FromArgb(0, 255, 255, 255), 0f))
                        {
                            sb.InterpolationColors = new ColorBlend
                            {
                                Colors = new[] { Color.FromArgb(0, 255, 255, 255), Color.FromArgb(110, 255, 255, 255), Color.FromArgb(0, 255, 255, 255) },
                                Positions = new[] { 0f, 0.5f, 1f }
                            };
                            g.FillRectangle(sb, shim);
                        }
                        g.ResetClip();
                    }
                }
            }
        }
    }

    internal class MacDarkRadio : Control
    {
        private bool _checked;
        private bool _hover;
        public string SubText = "";
        public event EventHandler CheckedChanged;

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked == value) return;
                _checked = value;
                if (_checked && Parent != null)
                {
                    foreach (Control c in Parent.Controls)
                    {
                        var r = c as MacDarkRadio;
                        if (r != null && r != this && r._checked)
                        {
                            r._checked = false;
                            r.Invalidate();
                        }
                    }
                }
                Invalidate();
                if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
            }
        }

        public MacDarkRadio()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI Semibold", 8.75f, FontStyle.Bold);
            Size = new Size(500, 40);
            BackColor = MacTheme.Card;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnClick(EventArgs e) { Checked = true; base.OnClick(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            var r = new Rectangle(0, 0, Width - 1, Height - 1);
            Color bg = _checked ? MacTheme.Input : (_hover ? MacTheme.NeutralBtn : MacTheme.Card);
            Color bd = _checked ? MacTheme.Blue : MacTheme.CardBorder;
            using (var p = MacTheme.RoundedRect(r, 8))
            using (var b = new SolidBrush(bg))
            using (var pen = new Pen(bd, _checked ? 1.4f : 1f))
            {
                g.FillPath(b, p);
                g.DrawPath(pen, p);
            }

            var circle = new Rectangle(12, (Height - 16) / 2, 16, 16);
            using (var pen = new Pen(_checked ? MacTheme.Blue : MacTheme.TextMuted, 1.6f))
                g.DrawEllipse(pen, circle);
            if (_checked)
            {
                using (var dot = new SolidBrush(MacTheme.Blue))
                    g.FillEllipse(dot, circle.X + 4, circle.Y + 4, 8, 8);
            }

            int tx = 38;
            if (string.IsNullOrEmpty(SubText))
            {
                TextRenderer.DrawText(g, Text, Font, new Rectangle(tx, 0, Width - tx - 10, Height),
                    MacTheme.TextPrimary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
            }
            else
            {
                int lineHeight = Height / 2;
                TextRenderer.DrawText(g, Text, Font, new Rectangle(tx, 1, Width - tx - 10, lineHeight),
                    MacTheme.TextPrimary, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
                using (var sf = new Font("Segoe UI", 7.85f))
                {
                    TextRenderer.DrawText(g, SubText, sf, new Rectangle(tx, lineHeight, Width - tx - 10, lineHeight - 2),
                        MacTheme.TextSecondary,
                        TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
                }
            }
        }
    }

    internal class MacDarkCheck : Control
    {
        private bool _checked;
        private bool _hover;
        public event EventHandler CheckedChanged;

        public bool Checked
        {
            get { return _checked; }
            set
            {
                if (_checked == value) return;
                _checked = value;
                Invalidate();
                if (CheckedChanged != null) CheckedChanged(this, EventArgs.Empty);
            }
        }

        public MacDarkCheck()
        {
            DoubleBuffered = true;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.UserPaint, true);
            Cursor = Cursors.Hand;
            Font = new Font("Segoe UI", 8.5f);
            Size = new Size(460, 22);
            BackColor = MacTheme.Card;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnClick(EventArgs e) { if (Enabled) Checked = !Checked; base.OnClick(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var bg = new SolidBrush(BackColor)) g.FillRectangle(bg, ClientRectangle);
            var box = new Rectangle(0, (Height - 16) / 2, 16, 16);
            Color fill = _checked ? (Enabled ? MacTheme.Blue : Color.FromArgb(56, 86, 120)) : (_hover && Enabled ? Color.FromArgb(52, 52, 62) : MacTheme.Input);
            Color border = _checked ? fill : MacTheme.NeutralBorder;
            using (var p = MacTheme.RoundedRect(box, 4))
            using (var br = new SolidBrush(fill))
            using (var pen = new Pen(border, 1f))
            {
                g.FillPath(br, p);
                g.DrawPath(pen, p);
            }
            if (_checked)
            {
                using (var pen = new Pen(Enabled ? Color.White : Color.FromArgb(200, 210, 220), 2f))
                {
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    g.DrawLines(pen, new[] { new Point(box.X + 4, box.Y + 8), new Point(box.X + 7, box.Y + 11), new Point(box.X + 12, box.Y + 5) });
                }
            }
            TextRenderer.DrawText(g, Text, Font, new Rectangle(24, 0, Width - 24, Height),
                Enabled ? MacTheme.TextPrimary : MacTheme.TextSecondary,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }
    }

    internal static class ProcessIoHelper
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct IO_COUNTERS
        {
            public ulong ReadOperationCount;
            public ulong WriteOperationCount;
            public ulong OtherOperationCount;
            public ulong ReadTransferCount;
            public ulong WriteTransferCount;
            public ulong OtherTransferCount;
        }

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetProcessIoCounters(IntPtr processHandle, out IO_COUNTERS ioCounters);

        public static bool TryGetIoBytes(Process proc, out ulong totalBytes)
        {
            totalBytes = 0;
            try
            {
                IO_COUNTERS c;
                if (GetProcessIoCounters(proc.Handle, out c))
                {
                    totalBytes = c.ReadTransferCount + c.WriteTransferCount;
                    return true;
                }
            }
            catch { }
            return false;
        }
    }

    public class MainForm : Form
    {
        private readonly string _appDir;
        private readonly string _cfgPath;
        private readonly string _reimsCtl;
        private readonly string _reimsUtil;
        private AppConfig _cfg = new AppConfig();
        private HostInfo _host;
        private int _whpxState = 2;
        private bool _hasReims;
        private bool _vmPaused;

        // Top Header + Horizontal 1-Click Setup Bar
        private Panel _pnlTop;
        private Label _lblAppTitle;
        private Label _lblAppSub;
        private MacButton _btnTheme;
        private ContextMenuStrip _themeMenu;
        private ToolStripMenuItem _glassOption;
        private MacAppIcon _headerIcon;
        private Label _lblQemu;
        private TextBox _txtQemu;
        private MacButton _btnBrowseQemu, _btnRevealQemu, _btnDefaultQemu;
        private static readonly string[] ThemeModes = { "auto", "light", "dark" };
        private MacStatusPill _pillWhpx, _pillEngine, _pillTools;
        private MacSegmentedControl _segLang;

        private Panel _pnlSetupBar;
        private MacButton _btnStep1Whpx, _btnStep2Engine, _btnStep3Create, _btnStep4Tools, _btnStepDoctor;
        private bool _layingOut;
        private ToolTip _displayTips;
        private bool _preparingStart;
        private bool _startingVm;

        // Main Split Layout (Resizable)
        private MacGlassCanvas _pnlBody;
        private Panel _pnlLeft;
        private MacCard _cardRight;
        private MacCard _consoleWrap;

        // Left Column Controls
        private MacSegmentedControl _segView;
        private Panel _pageOverview;
        private Panel _pageAdvanced;

        // Overview Card 1: Host & VM Specs (Single Best Detected Profile)
        private MacCard _cardInfo;
        private Label _lblInfoHeader;
        private MacButton _btnFullSpecs;
        private Label _lblHostKey, _lblHostVal;
        private Label _lblCpuKey, _lblCpuVal;
        private Label _lblRamKey, _lblRamVal;
        private Label _lblGpuKey, _lblGpuVal;
        private Label _lblDispKey, _lblDispVal;

        // Overview Card 2: Streamlined Controls
        private MacCard _cardCfg;
        private Label _lblQuickHeader;
        private MacButton _btnPresetRec, _btnPresetMax;
        private Label _lblCpuRow, _lblRamRow, _lblOptRow;
        private MacStepper _stpCores, _stpRam;
        private Label _lblCpuMeta, _lblRamMeta;
        private MacToggleSwitch _tglFullScreen;
        private Label _lblFullScreen;
        private MacButton _btnSyncCpuName;

        // Overview Action Strip
        private MacButton _btnStart, _btnPause, _btnStop;
        private MacButton _btnShareDir, _btnToolsStatus, _btnSaveProfile;

        // Advanced Page Card
        private MacCard _cardTune;
        private Label _lblTuningHeader;
        private Label _lblMacOsRow, _lblSourceRow, _lblLocalPathRow, _lblGpuRow, _lblResDiskRow, _lblBootArgsRow;
        private ComboBox _cbMacOS, _cbInstallSource, _cbGpu, _cbRes, _cbGraphics;
        private Label _lblGraphics;
        private MacButton _btnApplyGraphics;
        private MacToggleSwitch _tglGrabKeyboard;
        private Label _lblGrabKeyboard;
        private static readonly string[] MacOsIds = { "tahoe", "15", "14", "13", "12", "11" };
        private static readonly string[] MacOsNames =
        {
            "macOS 26 Tahoe", "macOS 15 Sequoia", "macOS 14 Sonoma", "macOS 13 Ventura",
            "macOS 12 Monterey", "macOS 11 Big Sur"
        };
        private TextBox _txtLocalImage;
        private MacButton _btnBrowseImage;
        private MacStepper _stpDisk;
        private TextBox _txtBootArgs;
        private MacToggleSwitch _tglPinPCores, _tglRealCpuName, _tglRealSmbiosRam, _tglPcMouse, _tglNoUpdate;
        private Label _lblPinPCores, _lblRealCpuName, _lblRealSmbiosRam, _lblPcMouse, _lblNoUpdate;
        private MacButton _btnPinNow, _btnEject;

        // Right Column: Live Progress Monitor & Console
        private Label _lblConsoleHeader;
        private Label _lblDropBadge;
        private MacButton _btnCopyLog, _btnClearLog;
        private MacCard _pnlProgress;
        private Label _lblProgStage, _lblProgMetrics;
        private MacProgressBar _progBar;
        private RichTextBox _rtbLog;

        // Live Task & VM Telemetry State
        private System.Windows.Forms.Timer _animTimer;
        private volatile bool _taskRunning;
        private string _taskTitleVi = "", _taskTitleEn = "";
        private string _taskStepDetail = "";
        private string _taskSizeDetail = "";
        private int _taskPct = -1;
        private DateTime _taskStartUtc = DateTime.MinValue;
        private int _lastTaskExitCode = 0;
        private bool _hasCompletedTask;

        private int _lastQemuPid = -1;
        private DateTime _vmWatchStartUtc = DateTime.MinValue;
        private DateTime _lastTelUtc = DateTime.MinValue;
        private TimeSpan _lastQemuCpu = TimeSpan.Zero;
        private ulong _lastQemuIo = 0;
        private long _lastDiskBytes = -1;
        private DateTime _lastHeartbeatUtc = DateTime.MinValue;
        private long _lastHeartbeatDiskBytes = -1;
        private static readonly Regex _rxPct = new Regex(@"(\d{1,3})%(?:\s+of\s+([0-9\.]+\s*(?:KB|MB|GB|TB|KiB|MiB|GiB)))?", RegexOptions.IgnoreCase | RegexOptions.Compiled);
        private static readonly Regex _rxSizeOnly = new Regex(@":\s*([0-9\.]+\s*(?:KB|MB|GB|TB|KiB|MiB|GiB))\s*$", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private class LogEntry
        {
            public string Vi;
            public string En;
            public Color Color;
            public bool BigRed;
        }
        private readonly List<LogEntry> _logEntries = new List<LogEntry>();
        private readonly object _logLock = new object();
        private readonly Font _bigRedFont = new Font("Segoe UI", 10.5f, FontStyle.Bold);

        // Bottom Footer
        private Panel _pnlFoot;
        private Label _lblFooterCredits;
        private MacButton _btnCredits;

        // Embedded Server & Timer
        private HttpListener _dropListener;
        private readonly string _shareRoot = @"C:\MacVM-Share";
        private readonly int _sharePort = 18765;
        private System.Windows.Forms.Timer _statusTimer;
        private DateTime _agentSeen = DateTime.MinValue;
        private bool _updatingControls;
        private bool _isFirstRun;
        internal readonly MacGlassBackdrop GlassBackdrop = new MacGlassBackdrop();

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            if (MacTheme.GlassEnabled)
                GlassBackdrop.Draw(e.Graphics, ClientSize, e.ClipRectangle);
            else
                base.OnPaintBackground(e);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) GlassBackdrop.Dispose();
            base.Dispose(disposing);
        }

        private bool IsEn { get { return string.Equals(_cfg.Lang, "en", StringComparison.OrdinalIgnoreCase); } }
        private string Tr(string vi, string en) { return IsEn ? en : vi; }

        public MainForm()
        {
            _appDir = Path.GetDirectoryName(System.Reflection.Assembly.GetExecutingAssembly().Location) ?? AppDomain.CurrentDomain.BaseDirectory;
            _cfgPath = Path.Combine(_appDir, "macvm-studio.cfg");
            _isFirstRun = !File.Exists(_cfgPath);
            string cargoBin = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), @".cargo\bin");
            _reimsCtl = Path.Combine(cargoBin, "reims-ctl.exe");
            _reimsUtil = Path.Combine(cargoBin, "reims-util.exe");

            LoadConfig();
            MacTheme.Light = MacTheme.ResolveLight(_cfg.Theme);
            InitializeUI();
            ApplyLanguage();
            UpdatePresetButtonsVisual();

            HandleCreated += delegate { MacTheme.ApplyDarkTitleBar(Handle); };
            Shown += delegate
            {
                StartDropServer();
                ScanSystemAsync();
            };

            ClipBridge.Port = _sharePort;
            ClipBridge.Log = msg => AppendLog(msg + "\n", MacTheme.Teal);
            ClipBridge.LogBilingual = (vi, en) => AppendLog(vi + "\n", en + "\n", MacTheme.Teal);

            _statusTimer = new System.Windows.Forms.Timer { Interval = 2000 };
            _statusTimer.Tick += delegate
            {
                if (_cfg.Theme == "auto") ApplyTheme();
                ApplyGlassMaterial();
                RefreshLiveStatus();
            };
            _statusTimer.Start();

            _animTimer = new System.Windows.Forms.Timer { Interval = 90 };
            _animTimer.Tick += delegate { TickProgressAnimation(); };
            _animTimer.Start();
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            try { if (_statusTimer != null) _statusTimer.Stop(); } catch { }
            try { if (_animTimer != null) _animTimer.Stop(); } catch { }
            try { if (_dropListener != null) { _dropListener.Stop(); _dropListener.Close(); } } catch { }
            try { if (_bigRedFont != null) _bigRedFont.Dispose(); } catch { }
            if (_displayTips != null) _displayTips.Dispose();
            if (_themeMenu != null) _themeMenu.Dispose();
            base.OnFormClosed(e);
        }

        private void InitializeUI()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
            AutoScaleMode = AutoScaleMode.None;
            ClientSize = new Size(1160, 704);
            MinimumSize = new Size(630, 520);
            FormBorderStyle = FormBorderStyle.Sizable;
            MaximizeBox = true;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = MacTheme.Canvas;
            ForeColor = MacTheme.TextPrimary;
            Font = new Font("Segoe UI", 9f, FontStyle.Regular);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            // ===== 1. TOP MACOS HEADER BAR =====
            _pnlTop = new MacCard { Dock = DockStyle.Top, Height = 54, FillColor = MacTheme.Toolbar };

            _headerIcon = new MacAppIcon();
            _lblAppTitle = new Label
            {
                Text = "MacNest VM",
                Font = new Font("Segoe UI Semibold", 12.5f, FontStyle.Bold),
                ForeColor = MacTheme.TextPrimary,
                Location = new Point(58, 8),
                AutoSize = true,
                UseMnemonic = false
            };
            _lblAppSub = new Label
            {
                Font = new Font("Segoe UI", 8f),
                ForeColor = MacTheme.TextSecondary,
                Location = new Point(59, 31),
                AutoSize = true,
                UseMnemonic = false
            };

            _pillWhpx = new MacStatusPill { Size = new Size(126, 24), DotColor = MacTheme.Amber };
            _pillEngine = new MacStatusPill { Size = new Size(132, 24), DotColor = MacTheme.Amber };
            _pillTools = new MacStatusPill { Size = new Size(146, 24), DotColor = MacTheme.TextMuted };

            _segLang = new MacSegmentedControl
            {
                Size = new Size(82, 26),
                Items = new[] { "VN", "EN" },
                ActiveFill = MacTheme.Blue
            };
            _segLang.SelectedIndex = IsEn ? 1 : 0;
            _segLang.SelectedIndexChanged += (s, e) =>
            {
                _cfg.Lang = _segLang.SelectedIndex == 1 ? "en" : "vi";
                ApplyLanguage();
                SaveConfig();
            };

            _btnTheme = new MacButton { BorderColor = MacTheme.CardBorder, AccessibleRole = AccessibleRole.ButtonMenu };
            _themeMenu = new ContextMenuStrip { ShowImageMargin = false, ShowCheckMargin = true, Font = Font };
            for (int i = 0; i < ThemeModes.Length; i++)
            {
                var option = new ToolStripMenuItem { Tag = i };
                option.Click += (sender, args) =>
                {
                    _cfg.Theme = ThemeModes[(int)((ToolStripMenuItem)sender).Tag];
                    UpdateThemePicker();
                    ApplyTheme();
                    SaveConfig();
                };
                _themeMenu.Items.Add(option);
            }
            _themeMenu.Items.Add(new ToolStripSeparator());
            _glassOption = new ToolStripMenuItem { CheckOnClick = true };
            _glassOption.Click += delegate
            {
                _cfg.WindowGlass = _glassOption.Checked;
                ApplyGlassMaterial();
                SaveConfig();
            };
            _themeMenu.Items.Add(_glassOption);
            _btnTheme.ContextMenuStrip = _themeMenu;
            Action showThemeMenu = () => _themeMenu.Show(_btnTheme, new Point(0, _btnTheme.Height));
            _btnTheme.Click += delegate { showThemeMenu(); };
            _btnTheme.PreviewKeyDown += (sender, args) =>
            {
                if (args.KeyCode == Keys.Down || args.KeyCode == Keys.Enter || args.KeyCode == Keys.Space)
                    args.IsInputKey = true;
            };
            _btnTheme.KeyDown += (sender, args) =>
            {
                if (args.KeyCode != Keys.Down) return;
                args.SuppressKeyPress = true;
                showThemeMenu();
            };
            _pnlTop.Controls.AddRange(new Control[] { _headerIcon, _lblAppTitle, _lblAppSub,
                _pillWhpx, _pillEngine, _pillTools, _btnTheme, _segLang });


            // ===== 2. HORIZONTAL 1-CLICK SETUP BAR RIGHT AT THE TOP (#3) =====
            _pnlSetupBar = new MacCard { Dock = DockStyle.Top, Height = 44, FillColor = MacTheme.SetupBar };

            _btnStep1Whpx = new MacButton { Size = new Size(176, 28), Radius = 7, FillColor = MacTheme.NeutralBtn, BorderColor = MacTheme.NeutralBorder };
            _btnStep1Whpx.Click += (s, e) => EnableWhpx();

            _btnStep2Engine = new MacButton { Size = new Size(186, 28), Radius = 7, FillColor = MacTheme.NeutralBtn, BorderColor = MacTheme.NeutralBorder };
            _btnStep2Engine.Click += (s, e) => InstallReimsEngine();

            _btnStep3Create = new MacButton { Size = new Size(216, 28), Radius = 7, FillColor = MacTheme.Blue, ForeColor = Color.White };
            _btnStep3Create.Click += (s, e) => CreateVm();

            _btnStep4Tools = new MacButton { Size = new Size(192, 28), Radius = 7, FillColor = MacTheme.NeutralBtn, BorderColor = MacTheme.NeutralBorder };
            _btnStep4Tools.Click += (s, e) => ShowToolsStatus();

            _btnStepDoctor = new MacButton { Size = new Size(154, 28), Radius = 7, FillColor = MacTheme.NeutralBtn, BorderColor = MacTheme.NeutralBorder };
            _btnStepDoctor.Click += (s, e) => RunDoctorCheck();

            _pnlSetupBar.Controls.AddRange(new Control[] { _btnStep1Whpx, _btnStep2Engine, _btnStep3Create, _btnStep4Tools, _btnStepDoctor });

            // ===== 3. BOTTOM CREDITS FOOTER =====
            _pnlFoot = new MacCard { Dock = DockStyle.Bottom, Height = 34, FillColor = MacTheme.Footer };

            _lblFooterCredits = new Label
            {
                Font = new Font("Segoe UI", 8.25f),
                ForeColor = MacTheme.TextSecondary,
                Location = new Point(16, 8),
                AutoSize = false,
                Size = new Size(800, 18),
                UseMnemonic = false
            };
            _btnCredits = new MacButton
            {
                Size = new Size(140, 24),
                Radius = 6,
                FillColor = MacTheme.NeutralBtn,
                BorderColor = MacTheme.CardBorder,
                Font = new Font("Segoe UI Semibold", 8f, FontStyle.Bold)
            };
            _btnCredits.Click += (s, e) => ShowCreditsDialog();
            _pnlFoot.Controls.AddRange(new Control[] { _lblFooterCredits, _btnCredits });

            // ===== 4. MAIN BODY CONTAINER =====
            _pnlBody = new MacGlassCanvas { Dock = DockStyle.Fill };
            _pnlLeft = new Panel { Location = new Point(14, 10), Size = new Size(540, 520), BackColor = Color.Transparent };

            _segView = new MacSegmentedControl
            {
                Location = new Point(0, 0),
                Size = new Size(540, 30),
                ActiveFill = MacTheme.Blue
            };
            _segView.SelectedIndexChanged += (s, e) =>
            {
                _pageOverview.Visible = (_segView.SelectedIndex == 0);
                _pageAdvanced.Visible = (_segView.SelectedIndex == 1);
                if (_pnlBody != null) _pnlBody.ScrollTo(0);
                LayoutResponsive();
            };
            _pnlLeft.Controls.Add(_segView);

            _pageOverview = new Panel { Location = new Point(0, 38), Size = new Size(540, 482), BackColor = Color.Transparent };
            _pageAdvanced = new Panel { Location = new Point(0, 38), Size = new Size(540, 482), BackColor = Color.Transparent, Visible = false };
            _pnlLeft.Controls.Add(_pageOverview);
            _pnlLeft.Controls.Add(_pageAdvanced);

            BuildOverviewPage();
            BuildAdvancedPage();

            // ===== RIGHT COLUMN: LIVE CONSOLE (FILLS REMAINING WIDTH & HEIGHT) =====
            _cardRight = new MacCard { Location = new Point(566, 10), Size = new Size(558, 520) };
            _lblConsoleHeader = new Label
            {
                Font = new Font("Segoe UI Semibold", 9.5f, FontStyle.Bold),
                ForeColor = MacTheme.TextPrimary,
                BackColor = MacTheme.Card,
                Location = new Point(14, 11),
                AutoSize = true,
                UseMnemonic = false
            };
            _btnCopyLog = new MacButton { Size = new Size(72, 24), Radius = 6, FillColor = MacTheme.NeutralBtn, BorderColor = MacTheme.NeutralBorder, Font = new Font("Segoe UI Semibold", 8f, FontStyle.Bold) };
            _btnCopyLog.Click += (s, e) =>
            {
                try { if (_rtbLog.TextLength > 0) Clipboard.SetText(_rtbLog.Text); } catch { }
            };
            _btnClearLog = new MacButton { Size = new Size(64, 24), Radius = 6, FillColor = MacTheme.NeutralBtn, BorderColor = MacTheme.NeutralBorder, Font = new Font("Segoe UI Semibold", 8f, FontStyle.Bold) };
            _btnClearLog.Click += (s, e) => ClearLog();

            _lblDropBadge = new Label
            {
                Font = new Font("Segoe UI", 8f),
                ForeColor = MacTheme.Teal,
                BackColor = MacTheme.Card,
                Location = new Point(14, 34),
                Size = new Size(520, 18),
                UseMnemonic = false
            };

            _pnlProgress = new MacCard
            {
                Location = new Point(12, 56),
                Size = new Size(534, 48),
                Radius = 9,
                FillColor = MacTheme.Input,
                BorderColor = MacTheme.CardBorder
            };
            _lblProgStage = new Label
            {
                Location = new Point(10, 6),
                Size = new Size(290, 18),
                Font = new Font("Segoe UI Semibold", 8.25f, FontStyle.Bold),
                ForeColor = MacTheme.TextSecondary,
                BackColor = MacTheme.Input,
                AutoEllipsis = true,
                UseMnemonic = false
            };
            _lblProgMetrics = new Label
            {
                Location = new Point(304, 6),
                Size = new Size(220, 18),
                Font = new Font("Consolas", 8f),
                ForeColor = MacTheme.Teal,
                BackColor = MacTheme.Input,
                TextAlign = ContentAlignment.MiddleRight,
                AutoEllipsis = true,
                UseMnemonic = false
            };
            _progBar = new MacProgressBar
            {
                Location = new Point(10, 29),
                Size = new Size(514, 10),
                BarColor = MacTheme.Blue
            };
            _pnlProgress.Controls.AddRange(new Control[] { _lblProgStage, _lblProgMetrics, _progBar });

            _consoleWrap = new MacCard
            {
                Location = new Point(12, 110),
                Size = new Size(534, 398),
                Radius = 9,
                FillColor = MacTheme.ConsoleBg,
                BorderColor = Color.FromArgb(42, 42, 50)
            };
            _rtbLog = new RichTextBox
            {
                Location = new Point(8, 8),
                Size = new Size(518, 382),
                BackColor = MacTheme.ConsoleBg,
                ForeColor = MacTheme.TextPrimary,
                Font = new Font("Consolas", 8.75f),
                ReadOnly = true,
                BorderStyle = BorderStyle.None
            };
            _consoleWrap.Controls.Add(_rtbLog);
            _cardRight.Controls.AddRange(new Control[] { _lblConsoleHeader, _btnCopyLog, _btnClearLog, _lblDropBadge, _pnlProgress, _consoleWrap });

            _pnlBody.Content.Controls.Add(_pnlLeft);
            _pnlBody.Content.Controls.Add(_cardRight);
            _pnlBody.TrackFocus(_pnlBody.Content);

            // Order matters for Dock layout
            Controls.Add(_pnlBody);
            Controls.Add(_pnlSetupBar);
            Controls.Add(_pnlTop);
            Controls.Add(_pnlFoot);

            _pnlBody.SizeChanged += delegate { LayoutResponsive(); };
            Load += delegate
            {
                using (var graphics = CreateGraphics())
                {
                    float scale = graphics.DpiX / 96f;
                    if (scale > 1.01f)
                    {
                        _layingOut = true;
                        try { Scale(new SizeF(scale, scale)); }
                        finally { _layingOut = false; }
                    }
                }
                var area = Screen.FromControl(this).WorkingArea;
                Size = new Size(Math.Min(Width, area.Width), Math.Min(Height, area.Height));
                LayoutResponsive();
            };
            Resize += delegate { LayoutResponsive(); };
            LayoutResponsive();
        }

        private void LayoutResponsive()
        {
            if (_cardTune == null || _rtbLog == null || _layingOut || ClientSize.Width < 1 || WindowState == FormWindowState.Minimized) return;
            _layingOut = true;
            _pnlBody.Content.SuspendLayout();
            try
            {
                double scale = _segView.Height / 30.0;
                Func<int, int> dip = value => (int)Math.Round(value * scale);
                int w = ClientSize.Width;
                int inset = dip(14), gap = dip(8);
                bool narrow = w < dip(1100);
                bool wrappedSetup = w < dip(970);
                bool wrapHeader = w < dip(900);
                int headerRowH = dip(60), controlH = dip(30);
                int controlY = (headerRowH - controlH) / 2;
                _pnlTop.Height = wrapHeader ? headerRowH + controlH + gap : headerRowH;
                _pnlSetupBar.Height = dip(wrappedSetup ? 89 : 52);
                _pnlFoot.Height = dip(38);

                int right = w - inset;
                _segLang.SetBounds(right - dip(86), controlY, dip(86), controlH);
                _btnTheme.SetBounds(_segLang.Left - gap - dip(106), controlY, dip(106), controlH);
                int statusY = wrapHeader ? headerRowH : controlY;
                int statusRight = wrapHeader ? right : _btnTheme.Left - gap;
                int pillWidth = dip(130);
                _pillTools.SetBounds(statusRight - pillWidth, statusY, pillWidth, controlH);
                _pillEngine.SetBounds(_pillTools.Left - gap - pillWidth, statusY, pillWidth, controlH);
                _pillWhpx.SetBounds(_pillEngine.Left - gap - pillWidth, statusY, pillWidth, controlH);

                _headerIcon.Location = new Point(inset, (headerRowH - _headerIcon.Height) / 2);
                int brandX = _headerIcon.Right + gap + dip(2);
                int brandWidth = Math.Max(1, (wrapHeader ? _btnTheme.Left : _pillWhpx.Left) - brandX - gap);
                int titleH = _lblAppTitle.PreferredHeight;
                int subtitleH = _lblAppSub.PreferredHeight;
                int brandGap = dip(2);
                int brandY = Math.Max(0, (headerRowH - titleH - subtitleH - brandGap) / 2);
                _lblAppTitle.AutoSize = _lblAppSub.AutoSize = false;
                _lblAppTitle.AutoEllipsis = _lblAppSub.AutoEllipsis = true;
                _lblAppTitle.SetBounds(brandX, brandY, brandWidth, titleH);
                _lblAppSub.SetBounds(brandX, _lblAppTitle.Bottom + brandGap, brandWidth, subtitleH);

                var setupButtons = new[] { _btnStep1Whpx, _btnStep2Engine, _btnStep3Create, _btnStep4Tools, _btnStepDoctor };
                int setupX = inset;
                for (int i = 0; i < setupButtons.Length; i++)
                {
                    bool secondRow = wrappedSetup && i >= 3;
                    int count = wrappedSetup ? (secondRow ? 2 : 3) : 5;
                    int index = secondRow ? i - 3 : i;
                    int width = (w - setupX - inset - (count - 1) * gap) / count;
                    setupButtons[i].SetBounds(setupX + index * (width + gap), dip(secondRow ? 49 : 10), width, dip(33));
                }

                _btnCredits.SetBounds(w - inset - dip(136), dip(5), dip(136), dip(27));
                _lblFooterCredits.AutoEllipsis = true;
                _lblFooterCredits.SetBounds(inset, dip(6), Math.Max(1, _btnCredits.Left - inset - gap), dip(25));

                int pageTop = dip(41);
                int pageH = _segView.SelectedIndex == 1 ? _cardTune.Height : _btnSaveProfile.Bottom;
                int contentH = pageTop + pageH;
                int height = narrow ? contentH : Math.Max(contentH, _pnlBody.Height - dip(16));
                int rightY = narrow ? dip(20) + contentH : dip(8);
                int rightH = narrow ? dip(365) : height;
                int extent = rightY + rightH + dip(8);
                int bodyW = _pnlBody.ContentWidth(extent);
                int usableW = bodyW - inset * 2;
                int columnGap = dip(12);
                int leftW = narrow ? usableW : (usableW - columnGap) / 2;
                _pnlBody.SetExtent(extent, dip(18));
                _pnlLeft.SetBounds(inset, dip(8), leftW, height);
                _segView.Width = leftW;
                _pageOverview.SetBounds(0, pageTop, leftW, height - pageTop);
                _pageAdvanced.SetBounds(0, pageTop, leftW, height - pageTop);
                _cardInfo.Width = _cardCfg.Width = _cardTune.Width = leftW;
                _lblFullScreen.Width = Math.Max(1, _btnSyncCpuName.Left - _lblFullScreen.Left - gap);
                _lblPinPCores.Width = Math.Max(1, _btnPinNow.Left - _lblPinPCores.Left - gap);
                foreach (Label label in new[] { _lblCpuMeta, _lblRamMeta, _lblRealCpuName, _lblRealSmbiosRam, _lblPcMouse, _lblNoUpdate })
                {
                    label.AutoEllipsis = true;
                    label.Width = Math.Max(1, leftW - label.Left - inset);
                }
                _stpDisk.Left = leftW - _stpDisk.Width - inset;
                _cbRes.Width = Math.Max(1, _stpDisk.Left - _cbRes.Left - gap);
                CenterSettingsRow(_lblMacOsRow, _cbMacOS);
                CenterSettingsRow(_lblSourceRow, _cbInstallSource);
                CenterSettingsRow(_lblLocalPathRow, _btnBrowseImage, _txtLocalImage);
                CenterSettingsRow(_lblGpuRow, _cbGpu);
                CenterSettingsRow(_lblResDiskRow, _stpDisk, _cbRes);
                CenterSettingsRow(_lblBootArgsRow, _txtBootArgs);
                CenterSettingsRow(_lblGraphics, _btnApplyGraphics, _cbGraphics);

                LayoutActionRow(new[] { _btnStart, _btnPause, _btnStop }, leftW, gap, 2);
                LayoutActionRow(new[] { _btnShareDir, _btnToolsStatus, _btnSaveProfile }, leftW, gap, 1);

                int rightX = narrow ? inset : inset + leftW + columnGap;
                int rightW = bodyW - rightX - inset;
                _cardRight.SetBounds(rightX, rightY, rightW, rightH);
                _btnClearLog.SetBounds(rightW - inset - dip(70), dip(40), dip(70), dip(27));
                _btnCopyLog.SetBounds(_btnClearLog.Left - dip(92), dip(40), dip(84), dip(27));
                _lblConsoleHeader.AutoSize = false;
                _lblConsoleHeader.AutoEllipsis = true;
                _lblConsoleHeader.SetBounds(inset, dip(12), rightW - 2 * inset, dip(25));
                _lblDropBadge.SetBounds(inset, dip(42), Math.Max(1, _btnCopyLog.Left - inset - gap), dip(24));
                _lblDropBadge.AutoEllipsis = true;
                int panelW = rightW - inset * 2;
                _pnlProgress.SetBounds(inset, dip(75), panelW, dip(56));
                int stageW = (panelW - dip(28)) * 3 / 5;
                _lblProgStage.SetBounds(dip(10), dip(6), stageW, dip(25));
                _lblProgMetrics.SetBounds(dip(14) + stageW, dip(6), panelW - stageW - dip(24), dip(25));
                _progBar.SetBounds(dip(10), dip(36), panelW - dip(20), dip(9));
                _consoleWrap.SetBounds(inset, dip(140), panelW, rightH - dip(152));
                _rtbLog.SetBounds(gap, gap, _consoleWrap.Width - 2 * gap, _consoleWrap.Height - 2 * gap);
            }
            finally
            {
                _pnlBody.Content.ResumeLayout(true);
                _layingOut = false;
            }
        }

        private static void CenterSettingsRow(Label label, params Control[] fields)
        {
            int middle = label.Top + label.Height / 2;
            foreach (Control field in fields) field.Top = middle - field.Height / 2;
        }

        private static void LayoutActionRow(MacButton[] buttons, int width, int gap, int firstWeight)
        {
            int unit = (width - gap * 2) / (firstWeight + 2);
            buttons[0].Width = unit * firstWeight;
            buttons[1].Left = buttons[0].Right + gap;
            buttons[1].Width = unit;
            buttons[2].Left = buttons[1].Right + gap;
            buttons[2].Width = width - buttons[2].Left;
        }

        private void BuildOverviewPage()
        {
            // ---- Card 1: Host & VM Hardware Profile (Compact, No Waste) ----
            _cardInfo = new MacCard { Location = new Point(0, 0), Size = new Size(540, 200) };
            _lblInfoHeader = new Label
            {
                Font = new Font("Segoe UI Semibold", 9.5f, FontStyle.Bold),
                ForeColor = MacTheme.TextPrimary,
                Location = new Point(14, 10),
                AutoSize = true,
                UseMnemonic = false
            };
            _btnFullSpecs = new MacButton
            {
                Location = new Point(436, 8),
                Size = new Size(90, 23),
                Radius = 6,
                FillColor = MacTheme.NeutralBtn,
                BorderColor = MacTheme.NeutralBorder,
                Font = new Font("Segoe UI Semibold", 8f, FontStyle.Bold),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            _btnFullSpecs.Click += (s, e) =>
            {
                string txt = _host != null ? _host.Report(IsEn) : Tr("Đang quét phần cứng...", "Scanning hardware...");
                MessageBox.Show(this, txt, Tr("Chi tiết phần cứng máy thật", "Host Hardware Details"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            };
            _cardInfo.Controls.Add(_lblInfoHeader);
            _cardInfo.Controls.Add(_btnFullSpecs);

            int iy = 42;
            AddSpecRow(_cardInfo, ref iy, out _lblHostKey, out _lblHostVal, MacTheme.TextPrimary);
            AddSpecRow(_cardInfo, ref iy, out _lblCpuKey, out _lblCpuVal, MacTheme.Blue);
            AddSpecRow(_cardInfo, ref iy, out _lblRamKey, out _lblRamVal, MacTheme.Green);
            AddSpecRow(_cardInfo, ref iy, out _lblGpuKey, out _lblGpuVal, MacTheme.Teal);
            AddSpecRow(_cardInfo, ref iy, out _lblDispKey, out _lblDispVal, MacTheme.TextSecondary, false);
            _pageOverview.Controls.Add(_cardInfo);

            // ---- Card 2: Streamlined Optimal Controls ----
            _cardCfg = new MacCard { Location = new Point(0, 212), Size = new Size(540, 174) };
            _lblQuickHeader = new Label
            {
                Font = new Font("Segoe UI Semibold", 9.5f, FontStyle.Bold),
                ForeColor = MacTheme.TextPrimary,
                Location = new Point(14, 12),
                AutoSize = true,
                UseMnemonic = false
            };

            _btnPresetRec = new MacButton
            {
                Location = new Point(282, 8),
                Size = new Size(118, 26),
                Radius = 7,
                Font = new Font("Segoe UI Semibold", 8.25f, FontStyle.Bold),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            _btnPresetRec.Click += (s, e) => ApplyRecommendedPreset(true);

            _btnPresetMax = new MacButton
            {
                Location = new Point(406, 8),
                Size = new Size(120, 26),
                Radius = 7,
                Font = new Font("Segoe UI Semibold", 8.25f, FontStyle.Bold),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            _btnPresetMax.Click += (s, e) => ApplyMaxPreset();

            _cardCfg.Controls.AddRange(new Control[] { _lblQuickHeader, _btnPresetRec, _btnPresetMax });

            int cy = 42;
            AddDivider(_cardCfg, cy - 3);

            // Row 1: vCPU Stepper
            _lblCpuRow = MakeRowLabel(14, cy + 4, 152);
            _stpCores = new MacStepper { Location = new Point(172, cy), Size = new Size(120, 26), Minimum = 1, Maximum = Environment.ProcessorCount, Value = _cfg.Cores, Increment = 2, Suffix = "vCPU" };
            _stpCores.ValueChanged += (s, e) =>
            {
                if (_updatingControls) return;
                _cfg.ActivePreset = "";
                UpdatePresetButtonsVisual();
                if (_host != null && _host.PThreads > 0 && _stpCores.Value > _host.PThreads && _tglPinPCores.Checked)
                    _tglPinPCores.Checked = false;
                RefreshVmInfoCard();
            };
            _lblCpuMeta = new Label { Location = new Point(300, cy + 4), Size = new Size(228, 24), ForeColor = MacTheme.TextSecondary, Font = new Font("Segoe UI", 8.25f), UseMnemonic = false };
            _cardCfg.Controls.AddRange(new Control[] { _lblCpuRow, _stpCores, _lblCpuMeta });
            cy += 38;
            AddDivider(_cardCfg, cy - 5);

            // Row 2: RAM Stepper
            _lblRamRow = MakeRowLabel(14, cy + 4, 152);
            _stpRam = new MacStepper { Location = new Point(172, cy), Size = new Size(120, 26), Minimum = 4, Maximum = 256, Value = _cfg.RamGB, Increment = 4, Suffix = "GB" };
            _stpRam.ValueChanged += (s, e) =>
            {
                if (_updatingControls) return;
                _cfg.ActivePreset = "";
                UpdatePresetButtonsVisual();
                RefreshVmInfoCard();
            };
            _lblRamMeta = new Label { Location = new Point(300, cy + 4), Size = new Size(228, 24), ForeColor = MacTheme.TextSecondary, Font = new Font("Segoe UI", 8.25f), UseMnemonic = false };
            _cardCfg.Controls.AddRange(new Control[] { _lblRamRow, _stpRam, _lblRamMeta });
            cy += 38;
            AddDivider(_cardCfg, cy - 5);

            // Row 3: Full Screen Toggle + Real CPU Name Sync Button (single-display only)
            _lblOptRow = MakeRowLabel(14, cy + 4, 152);
            _tglFullScreen = new MacToggleSwitch { Location = new Point(172, cy + 3), Checked = _cfg.Borderless };
            _tglFullScreen.CheckedChanged += (s, e) =>
            {
                _cfg.Borderless = _tglFullScreen.Checked;
                RefreshVmInfoCard();
                SaveConfig();
            };
            _lblFullScreen = new Label { Location = new Point(218, cy + 4), Size = new Size(148, 24), ForeColor = MacTheme.TextPrimary, Font = new Font("Segoe UI", 8.5f), UseMnemonic = false };
            _btnSyncCpuName = new MacButton
            {
                Location = new Point(372, cy),
                Size = new Size(154, 26),
                Radius = 7,
                FillColor = MacTheme.Input,
                BorderColor = MacTheme.Blue,
                Font = new Font("Segoe UI Semibold", 8f, FontStyle.Bold),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            _btnSyncCpuName.Click += (s, e) => PatchOpenCoreRealCpuNameAsync();
            _cardCfg.Controls.AddRange(new Control[] { _lblOptRow, _tglFullScreen, _lblFullScreen, _btnSyncCpuName });

            _pageOverview.Controls.Add(_cardCfg);

            // ---- Primary Action Strip (Start / Pause-Freeze / Stop + Tools) ----
            _btnStart = new MacButton { Location = new Point(0, 398), Size = new Size(248, 42), Radius = 10, FillColor = MacTheme.Green, ForeColor = Color.FromArgb(14, 26, 18), Font = new Font("Segoe UI Semibold", 10f, FontStyle.Bold) };
            _btnStart.Click += (s, e) => StartVm();

            _btnPause = new MacButton { Location = new Point(256, 398), Size = new Size(138, 42), Radius = 10, FillColor = MacTheme.NeutralBtn, BorderColor = MacTheme.NeutralBorder, Font = new Font("Segoe UI Semibold", 9f, FontStyle.Bold) };
            _btnPause.Click += (s, e) => TogglePauseVm();

            _btnStop = new MacButton { Location = new Point(402, 398), Size = new Size(138, 42), Radius = 10, FillColor = MacTheme.Red, ForeColor = Color.White, Font = new Font("Segoe UI Semibold", 9.5f, FontStyle.Bold) };
            _btnStop.Click += (s, e) => StopVm();

            _btnShareDir = new MacButton { Location = new Point(0, 451), Size = new Size(184, 34), Radius = 8, FillColor = MacTheme.NeutralBtn, BorderColor = MacTheme.NeutralBorder };
            _btnShareDir.Click += (s, e) => OpenShareFolder();

            _btnToolsStatus = new MacButton { Location = new Point(192, 451), Size = new Size(174, 34), Radius = 8, FillColor = MacTheme.NeutralBtn, BorderColor = MacTheme.NeutralBorder };
            _btnToolsStatus.Click += (s, e) => ShowToolsStatus();

            _btnSaveProfile = new MacButton { Location = new Point(374, 451), Size = new Size(166, 34), Radius = 8, FillColor = MacTheme.NeutralBtn, BorderColor = MacTheme.NeutralBorder };
            _btnSaveProfile.Click += (s, e) =>
            {
                if (!ValidateResolution()) return;
                SaveConfig();
                AppendLog("[OK] Đã lưu cấu hình MacVM Studio.\n", "[OK] Saved MacVM Studio configuration.\n", MacTheme.Green);
            };

            _pageOverview.Controls.AddRange(new Control[] { _btnStart, _btnPause, _btnStop, _btnShareDir, _btnToolsStatus, _btnSaveProfile });
        }

        private void BuildAdvancedPage()
        {
            _cardTune = new MacCard { Location = new Point(0, 0), Size = new Size(540, 544) };
            _lblTuningHeader = new Label { Font = new Font("Segoe UI Semibold", 9.5f, FontStyle.Bold), ForeColor = MacTheme.TextPrimary, Location = new Point(14, 10), AutoSize = true, UseMnemonic = false };
            _btnEject = new MacButton { Location = new Point(386, 7), Size = new Size(140, 25), Radius = 6, FillColor = MacTheme.NeutralBtn, BorderColor = MacTheme.NeutralBorder, Font = new Font("Segoe UI Semibold", 8f, FontStyle.Bold), Anchor = AnchorStyles.Top | AnchorStyles.Right };
            _btnEject.Click += (s, e) => EjectInstaller();
            _cardTune.Controls.AddRange(new Control[] { _lblTuningHeader, _btnEject });

            int ty = 39;
            AddDivider(_cardTune, ty - 3);

            // Row 1: macOS Release
            _lblMacOsRow = MakeRowLabel(14, ty + 4, 152);
            _cbMacOS = MakeCombo(172, ty, 352, MacOsNames, MacOsIndex(_cfg.MacOS));
            _cbMacOS.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            _cardTune.Controls.AddRange(new Control[] { _lblMacOsRow, _cbMacOS });
            ty += 38;
            AddDivider(_cardTune, ty - 4);

            // Row 2: macOS Install Source Mode
            _lblSourceRow = MakeRowLabel(14, ty + 4, 152);
            int srcIdx = _cfg.InstallSource == "offline" ? 1 : (_cfg.InstallSource == "local_installer" ? 2 : (_cfg.InstallSource == "existing_disk" ? 3 : 0));
            _cbInstallSource = MakeCombo(172, ty, 352, new[] {
                "Online Recovery (~1 GB)",
                "Full Offline Download (13-20 GB)",
                "Local Installer File (.dmg / .img)",
                "Pre-installed Disk (.qcow2 / .img)"
            }, srcIdx);
            _cbInstallSource.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            _cbInstallSource.SelectedIndexChanged += (s, e) =>
            {
                if (_updatingControls) return;
                _cfg.InstallSource = SourceCodeFromIndex(_cbInstallSource.SelectedIndex);
                UpdateLocalSourceControls();
            };
            _cardTune.Controls.AddRange(new Control[] { _lblSourceRow, _cbInstallSource });
            ty += 38;
            AddDivider(_cardTune, ty - 4);

            // Row 3: Pre-downloaded File Path + Browse
            _lblLocalPathRow = MakeRowLabel(14, ty + 4, 152);
            _txtLocalImage = MakeTextBox(172, ty, 254, _cfg.LocalImagePath);
            _txtLocalImage.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            _txtLocalImage.TextChanged += (sender, args) =>
            {
                if (!_updatingControls && !_txtLocalImage.ReadOnly)
                    _cfg.LocalImagePath = _txtLocalImage.Text.Trim();
            };
            _btnBrowseImage = new MacButton { Location = new Point(432, ty), Size = new Size(92, 25), Radius = 6, FillColor = MacTheme.NeutralBtn, BorderColor = MacTheme.NeutralBorder, Font = new Font("Segoe UI Semibold", 8f, FontStyle.Bold), Anchor = AnchorStyles.Top | AnchorStyles.Right };
            _btnBrowseImage.Click += (s, e) => BrowseLocalImageIntoAdvanced();
            _cardTune.Controls.AddRange(new Control[] { _lblLocalPathRow, _txtLocalImage, _btnBrowseImage });
            ty += 38;
            AddDivider(_cardTune, ty - 4);

            // Row 4: Vulkan GPU
            _lblGpuRow = MakeRowLabel(14, ty + 4, 152);
            _cbGpu = MakeCombo(172, ty, 352, string.IsNullOrEmpty(_cfg.GpuName)
                ? new[] { AutoGpuLabel() } : new[] { AutoGpuLabel(), _cfg.GpuName },
                string.IsNullOrEmpty(_cfg.GpuName) ? 0 : 1);
            _cbGpu.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            _cbGpu.SelectedIndexChanged += (s, e) => RefreshVmInfoCard();
            _cardTune.Controls.AddRange(new Control[] { _lblGpuRow, _cbGpu });
            ty += 38;
            AddDivider(_cardTune, ty - 4);

            // Row 5: Window Resolution & Disk Size
            _lblResDiskRow = MakeRowLabel(14, ty + 4, 152);
            _cbRes = MakeCombo(172, ty, 196, new[] {
                "1024x768", "1280x720", "1280x800", "1600x900", "1920x1080", "1920x1200",
                "2560x1080", "2560x1440", "2560x1600", "3072x1728", "3440x1440", "3840x2160",
                "3840x2400", "5120x1440", "5120x2160", "7680x4320", "1080x1920"
            }, 4);
            _cbRes.DropDownStyle = ComboBoxStyle.DropDown;
            _cbRes.AutoCompleteMode = AutoCompleteMode.None;
            _cbRes.Text = _cfg.Resolution;
            _cbRes.TextChanged += (sender, args) => RefreshVmInfoCard();
            _displayTips = new ToolTip();
            _stpDisk = new MacStepper { Location = new Point(376, ty), Size = new Size(148, 26), Minimum = 64, Maximum = 2048, Value = _cfg.DiskGB, Increment = 32, Suffix = "GB NVMe" };
            _cardTune.Controls.AddRange(new Control[] { _lblResDiskRow, _cbRes, _stpDisk });
            ty += 38;
            AddDivider(_cardTune, ty - 4);

            // Row 6: OpenCore boot-args
            _lblBootArgsRow = MakeRowLabel(14, ty + 4, 152);
            _txtBootArgs = MakeTextBox(172, ty, 352, _cfg.BootArgs);
            _txtBootArgs.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            _cardTune.Controls.AddRange(new Control[] { _lblBootArgsRow, _txtBootArgs });
            ty += 36;
            AddDivider(_cardTune, ty - 4);

            // Toggle 1: Real CPU Name in About This Mac (RestrictEvents.kext + revcpu=1)
            _tglRealCpuName = new MacToggleSwitch { Location = new Point(14, ty + 3), Checked = _cfg.PassRealCpuName };
            _lblRealCpuName = new Label { Location = new Point(62, ty + 4), Size = new Size(462, 24), ForeColor = MacTheme.TextPrimary, UseMnemonic = false, AutoEllipsis = true };
            _cardTune.Controls.AddRange(new Control[] { _tglRealCpuName, _lblRealCpuName });
            ty += 38;

            // Toggle 2: Real SMBIOS Type 17 RAM Speed/DDR
            _tglRealSmbiosRam = new MacToggleSwitch { Location = new Point(14, ty + 3), Checked = _cfg.PassRealSmbiosRam };
            _lblRealSmbiosRam = new Label { Location = new Point(62, ty + 4), Size = new Size(462, 24), ForeColor = MacTheme.TextPrimary, UseMnemonic = false, AutoEllipsis = true };
            _cardTune.Controls.AddRange(new Control[] { _tglRealSmbiosRam, _lblRealSmbiosRam });
            ty += 38;

            // Toggle 3: P-Core Pinning
            _tglPinPCores = new MacToggleSwitch { Location = new Point(14, ty + 3), Checked = _cfg.PinPCores };
            _lblPinPCores = new Label { Location = new Point(62, ty + 4), Size = new Size(350, 24), ForeColor = MacTheme.TextPrimary, UseMnemonic = false, AutoEllipsis = true };
            _btnPinNow = new MacButton { Location = new Point(420, ty), Size = new Size(104, 26), Radius = 6, FillColor = MacTheme.NeutralBtn, BorderColor = MacTheme.NeutralBorder, Font = new Font("Segoe UI Semibold", 8f, FontStyle.Bold), Anchor = AnchorStyles.Top | AnchorStyles.Right };
            _btnPinNow.Click += (s, e) => ApplyPCorePinning();
            _cardTune.Controls.AddRange(new Control[] { _tglPinPCores, _lblPinPCores, _btnPinNow });
            ty += 38;

            // Toggle 4: PC Mouse Scroll & Linear Acceleration (Photoshop / C4D / Blender)
            _tglPcMouse = new MacToggleSwitch { Location = new Point(14, ty + 3), Checked = _cfg.PcMouseMode };
            _tglPcMouse.CheckedChanged += (s, e) => { _cfg.PcMouseMode = _tglPcMouse.Checked; SaveConfig(); };
            _lblPcMouse = new Label { Location = new Point(62, ty + 4), Size = new Size(462, 24), ForeColor = MacTheme.TextPrimary, UseMnemonic = false, AutoEllipsis = true };
            _cardTune.Controls.AddRange(new Control[] { _tglPcMouse, _lblPcMouse });
            ty += 38;

            // Toggle 5: Block Automatic macOS Major Software Updates (Protect vGPU Kext)
            _tglNoUpdate = new MacToggleSwitch { Location = new Point(14, ty + 3), Checked = _cfg.BlockAutoUpdate };
            _tglNoUpdate.CheckedChanged += (s, e) => { _cfg.BlockAutoUpdate = _tglNoUpdate.Checked; SaveConfig(); };
            _lblNoUpdate = new Label { Location = new Point(62, ty + 4), Size = new Size(462, 24), ForeColor = MacTheme.TextPrimary, UseMnemonic = false, AutoEllipsis = true };
            _cardTune.Controls.AddRange(new Control[] { _tglNoUpdate, _lblNoUpdate });

            ty += 38;
            AddDivider(_cardTune, ty - 4);
            _lblGraphics = MakeRowLabel(14, ty + 4, 152);
            _cbGraphics = MakeCombo(172, ty, 254, GraphicsChoices(), _cfg.UseBasicGraphics ? 1 : 0);
            _cbGraphics.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            _btnApplyGraphics = new MacButton { Location = new Point(432, ty), Size = new Size(92, 25),
                Radius = 6, BorderColor = MacTheme.NeutralBorder, Anchor = AnchorStyles.Top | AnchorStyles.Right };
            _btnApplyGraphics.Click += (sender, args) => ApplyGraphicsMode();
            _cardTune.Controls.AddRange(new Control[] { _lblGraphics, _cbGraphics, _btnApplyGraphics });
            ty += 38;
            _tglGrabKeyboard = new MacToggleSwitch { Location = new Point(14, ty + 3), Checked = _cfg.GrabKeyboard };
            _lblGrabKeyboard = MakeRowLabel(62, ty + 4, 462);
            _lblGrabKeyboard.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            _cardTune.Controls.AddRange(new Control[] { _tglGrabKeyboard, _lblGrabKeyboard });
            ty += 37;
            AddDivider(_cardTune, ty - 4);
            _lblQemu = MakeRowLabel(14, ty, 510);
            _txtQemu = MakeTextBox(14, ty + 24, 510, SelectedQemuPath());
            _txtQemu.ReadOnly = true;
            _txtQemu.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            _btnBrowseQemu = new MacButton { Location = new Point(14, ty + 58), Size = new Size(126, 28) };
            _btnRevealQemu = new MacButton { Location = new Point(148, ty + 58), Size = new Size(156, 28) };
            _btnDefaultQemu = new MacButton { Location = new Point(312, ty + 58), Size = new Size(148, 28) };
            _btnBrowseQemu.Click += (s, e) => BrowseQemu();
            _btnRevealQemu.Click += (s, e) => RevealQemu();
            _btnDefaultQemu.Click += (s, e) => SetQemuPath("");
            _cardTune.Controls.AddRange(new Control[] { _lblQemu, _txtQemu, _btnBrowseQemu, _btnRevealQemu, _btnDefaultQemu });
            _cardTune.Height = ty + 102;
            _pageAdvanced.Controls.Add(_cardTune);
        }

        private void AddSpecRow(Control parent, ref int y, out Label keyLbl, out Label valLbl, Color valColor, bool divider = true)
        {
            keyLbl = new Label { Location = new Point(14, y), Size = new Size(88, 24), ForeColor = MacTheme.TextMuted, Font = new Font("Segoe UI Semibold", 8f, FontStyle.Bold), UseMnemonic = false, AutoEllipsis = true };
            valLbl = new Label { Location = new Point(112, y), Size = new Size(414, 24), ForeColor = valColor, Font = new Font("Segoe UI", 8.5f), UseMnemonic = false, AutoEllipsis = true, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            parent.Controls.Add(keyLbl);
            parent.Controls.Add(valLbl);
            y += 29;
            if (divider) AddDivider(parent, y - 3);
        }

        private void AddDivider(Control parent, int y)
        {
            parent.Controls.Add(new Panel { Location = new Point(14, y), Size = new Size(parent.Width - 28, 1), BackColor = MacTheme.Divider, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right });
        }

        private Label MakeRowLabel(int x, int y, int w)
        {
            return new Label { Location = new Point(x, y), Size = new Size(w, 24), AutoEllipsis = true, ForeColor = MacTheme.TextPrimary, Font = new Font("Segoe UI", 8.75f), UseMnemonic = false };
        }

        private ComboBox MakeCombo(int x, int y, int w, string[] items, int idx)
        {
            var cb = new ComboBox
            {
                Location = new Point(x, y),
                Size = new Size(w, 25),
                DropDownStyle = ComboBoxStyle.DropDownList,
                DrawMode = DrawMode.OwnerDrawFixed,
                BackColor = MacTheme.Input,
                ForeColor = MacTheme.TextPrimary,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5f)
            };
            Action updateItemHeight = () => cb.ItemHeight = TextRenderer.MeasureText("Égj", cb.Font).Height + 6;
            updateItemHeight();
            cb.FontChanged += (sender, args) => updateItemHeight();
            cb.HandleCreated += (sender, args) => updateItemHeight();
            cb.DrawItem += (s, e) =>
            {
                bool editing = (e.State & DrawItemState.ComboBoxEdit) != 0;
                bool selected = !editing && (e.State & DrawItemState.Selected) != 0;
                using (var brush = new SolidBrush(selected ? MacTheme.Blue : MacTheme.Input))
                    e.Graphics.FillRectangle(brush, e.Bounds);
                if (e.Index < 0 || e.Index >= cb.Items.Count) return;
                var bounds = Rectangle.Inflate(e.Bounds, -4, 0);
                TextRenderer.DrawText(e.Graphics, cb.GetItemText(cb.Items[e.Index]), cb.Font, bounds,
                    !cb.Enabled ? MacTheme.TextMuted : selected ? Color.White : MacTheme.TextPrimary,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
                if (!editing) e.DrawFocusRectangle();
            };
            cb.DropDown += (sender, args) =>
            {
                int width = cb.Width;
                foreach (object item in cb.Items)
                    width = Math.Max(width, TextRenderer.MeasureText(cb.GetItemText(item), cb.Font).Width + SystemInformation.VerticalScrollBarWidth + 14);
                cb.DropDownWidth = Math.Min(width, Screen.FromControl(cb).WorkingArea.Width);
            };
            cb.Items.AddRange(items);
            if (items.Length > 0) cb.SelectedIndex = Math.Min(items.Length - 1, Math.Max(0, idx));
            return cb;
        }

        private TextBox MakeTextBox(int x, int y, int w, string text)
        {
            return new TextBox
            {
                Location = new Point(x, y + 1),
                Size = new Size(w, 24),
                Text = text,
                BackColor = MacTheme.Input,
                ForeColor = MacTheme.TextPrimary,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 8.5f)
            };
        }

        // Visual state for Preset buttons (#4: Default both dark; whichever is clicked lights up)
        private void UpdatePresetButtonsVisual()
        {
            if (_btnPresetRec == null || _btnPresetMax == null) return;
            bool recOn = (_cfg.ActivePreset == "rec");
            bool maxOn = (_cfg.ActivePreset == "max");

            _btnPresetRec.FillColor = recOn ? MacTheme.Blue : MacTheme.NeutralBtn;
            _btnPresetRec.BorderColor = recOn ? Color.FromArgb(110, 185, 255) : MacTheme.CardBorder;
            _btnPresetRec.ForeColor = recOn ? Color.White : MacTheme.TextSecondary;

            _btnPresetMax.FillColor = maxOn ? MacTheme.Indigo : MacTheme.NeutralBtn;
            _btnPresetMax.BorderColor = maxOn ? Color.FromArgb(165, 160, 255) : MacTheme.CardBorder;
            _btnPresetMax.ForeColor = maxOn ? Color.White : MacTheme.TextSecondary;

            _btnPresetRec.Invalidate();
            _btnPresetMax.Invalidate();
        }

        // ===== LANGUAGE ENGINE (VN / EN) =====
        private void ApplyLanguage()
        {
            Text = "MacNest VM 1.1.5";
            UpdateThemePicker();
            _lblQemu.Text = Tr("Đường dẫn QEMU", "QEMU executable path");
            _btnBrowseQemu.Text = Tr("Chọn QEMU", "Choose QEMU");
            _btnRevealQemu.Text = Tr("Mở thư mục", "Show in folder");
            _btnDefaultQemu.Text = Tr("Dùng mặc định", "Use default");
            UpdateQemuPath();
            _lblAppSub.Text = Tr("macOS trên Windows · WHPX và Reims",
                                 "macOS on Windows · WHPX and Reims");

            // Top Horizontal Setup Bar (#3)
            _segLang.Items = new[] { "VI", "EN" };
            _segLang.AccessibleName = Tr("Ngôn ngữ", "Language");
            _segView.Items = new[] { Tr("Tổng quan", "Overview"), Tr("Cài đặt", "Settings") };

            // Overview Info Card
            _lblInfoHeader.Text = Tr("Phần cứng & Máy ảo", "Hardware & VM");
            _btnFullSpecs.Text = Tr("Chi tiết", "Full Specs");
            _lblHostKey.Text = Tr("MÁY CHỦ", "HOST PC");
            _lblCpuKey.Text = "CPU";
            _lblRamKey.Text = "RAM";
            _lblGpuKey.Text = "GPU";
            _lblDispKey.Text = Tr("MÀN HÌNH", "DISPLAY");

            // Quick Config Card
            _lblQuickHeader.Text = Tr("Hiệu năng & màn hình", "Performance & display");
            _btnPresetRec.Text = Tr("Tối ưu", "Optimal");
            _btnPresetMax.Text = Tr("Tối đa", "Maximum");
            _lblCpuRow.Text = Tr("Luồng CPU (vCPU)", "VM CPU Threads");
            _lblRamRow.Text = Tr("Dung lượng RAM", "VM Memory (RAM)");
            _lblOptRow.Text = Tr("Hiển thị", "Display");
            _lblFullScreen.Text = Tr("Toàn màn hình", "Full screen");
            _btnSyncCpuName.Text = Tr("Nạp tên CPU", "Set CPU name");

            // Primary Buttons
            _btnStart.Text = Tr("▶  Khởi động macOS", "▶  Start macOS");
            _btnPause.Text = _vmPaused ? Tr("Tiếp tục", "Resume") : Tr("Tạm dừng", "Pause");
            _btnStop.Text = Tr("■  Dừng VM", "■  Stop VM");
            _btnShareDir.Text = Tr("Thư mục chung", "Shared Folder");
            _btnToolsStatus.Text = Tr("Trạng thái Tools", "Tools Status");
            _btnSaveProfile.Text = Tr("Lưu cấu hình", "Save Profile");

            // Advanced Page
            _lblTuningHeader.Text = Tr("Tinh chỉnh máy ảo", "VM settings");
            _btnEject.Text = Tr("Tháo đĩa cài (Eject)", "Eject Installer");
            _lblMacOsRow.Text = Tr("Bản cài macOS", "macOS Release");
            _lblGraphics.Text = Tr("Chế độ đồ họa", "Graphics mode");
            _btnApplyGraphics.Text = Tr("Áp dụng", "Apply");
            _lblGrabKeyboard.Text = Tr("Bắt bàn phím và chuột Reims (Ctrl+Alt+Win để nhả)",
                "Capture Reims keyboard and mouse (Ctrl+Alt+Win to release)");
            _displayTips.SetToolTip(_tglGrabKeyboard, Tr("Có hiệu lực khi khởi động lại VM ở chế độ Reims vGPU.",
                "Applies on the next VM start in Reims vGPU mode."));
            _displayTips.SetToolTip(_btnApplyGraphics, Tr("Áp dụng cho máy ảo hiện tại sau khi tắt máy ảo.",
                "Apply to the current VM after it has shut down."));
            int graphicsIndex = _cbGraphics.SelectedIndex;
            _cbGraphics.Items.Clear();
            _cbGraphics.Items.AddRange(GraphicsChoices());
            _cbGraphics.SelectedIndex = Math.Max(0, graphicsIndex);
            int gpuIndex = _cbGpu.SelectedIndex;
            _cbGpu.Items[0] = AutoGpuLabel();
            _cbGpu.SelectedIndex = Math.Max(0, gpuIndex);
            _lblSourceRow.Text = Tr("Nguồn bộ cài macOS", "macOS Install Source");
            if (_cbInstallSource != null && _cbInstallSource.Items.Count >= 4)
            {
                _updatingControls = true;
                try
                {
                    int prevS = SourceIndexFromCode(_cfg.InstallSource);
                    _cbInstallSource.Items[0] = Tr("Tải Online Recovery (~1 GB · mặc định)", "Online Recovery Download (~1 GB · Default)");
                    _cbInstallSource.Items[1] = Tr("Tải Full Offline (13–20 GB · tải tiếp nếu đứt)", "Full Offline Download (13–20 GB · Resumable)");
                    _cbInstallSource.Items[2] = Tr("Chọn file bộ cài có sẵn (.dmg / .img)", "Local Installer File (.dmg / .img)");
                    _cbInstallSource.Items[3] = Tr("Nhập ổ đĩa macOS đã cài sẵn (.qcow2 / .img)", "Pre-installed macOS Disk (.qcow2 / .img)");
                    _cbInstallSource.SelectedIndex = prevS;
                }
                finally { _updatingControls = false; }
            }
            UpdateLocalSourceControls();
            _lblGpuRow.Text = Tr("Card đồ họa Vulkan", "Vulkan GPU");
            _lblResDiskRow.Text = Tr("Độ phân giải & ổ đĩa", "Resolution & disk");
            _displayTips.SetToolTip(_cbRes, Tr("Nhập rộng × cao, ví dụ 3440x1440 hoặc 1440x2560. Reims dùng giá trị này làm cỡ cửa sổ.",
                "Enter width × height, e.g. 3440x1440 or 1440x2560. Reims uses this as the window size."));
            _lblBootArgsRow.Text = "OpenCore boot-args";
            _lblRealCpuName.Text = Tr("Hiển thị đúng tên CPU thật trong About This Mac (RestrictEvents + model-id)", "Show real host CPU name inside About This Mac (RestrictEvents + model-id)");
            _lblRealSmbiosRam.Text = Tr("Truyền bus RAM & loại DDR thật sang SMBIOS Type 17 + Đồng bộ giờ UTC", "Pass real host RAM speed/DDR to SMBIOS Type 17 + UTC clock sync");
            _lblPinPCores.Text = (_host != null && _host.ECores > 0)
                ? Tr(string.Format("Ghim QEMU vào {0} nhân P-Core + High Priority", _host.PCores),
                     string.Format("Pin QEMU to {0} P-Cores + High Priority", _host.PCores))
                : Tr("Ưu tiên CPU High Priority cho QEMU (tự động nhận P-Core nếu có)",
                     "Boost QEMU to High Priority (auto P-Core affinity on hybrid CPUs)");
            _btnPinNow.Text = Tr("⚡ Ghim ngay", "⚡ Pin Now");
            _lblPcMouse.Text = Tr("Chuột PC chuẩn cho Photoshop/C4D/Blender (Tắt cuộn ngược & phẳng gia tốc)", "PC Mouse mode for Photoshop/C4D/Blender (Normal scroll & linear curve)");
            _lblNoUpdate.Text = Tr("Chặn tự động tải bản cập nhật macOS lớn (Bảo vệ driver kext vGPU)", "Block automatic major macOS updates (Protect vGPU kext compatibility)");

            // Console & Footer
            _lblConsoleHeader.Text = Tr("Nhật ký & tiến trình", "Activity & progress");
            _btnCopyLog.Text = Tr("Sao chép", "Copy");
            _btnClearLog.Text = Tr("Xóa", "Clear");
            _lblDropBadge.Text = Tr("Chia sẻ qua WebDAV", "WebDAV sharing");
            _lblFooterCredits.Text = "Author: WildAsian";
            _btnCredits.Text = Tr("Về ứng dụng", "About");

            RefreshStatusPills();
            RefreshVmInfoCard();
            RefreshProgressStripIdle();
            RebuildConsoleLog();
            LayoutResponsive();
        }

        private void UpdateThemePicker()
        {
            var names = IsEn ? new[] { "System", "Light", "Dark" } : new[] { "Tự động", "Sáng", "Tối" };
            int selected = Math.Max(0, Array.IndexOf(ThemeModes, _cfg.Theme));
            for (int i = 0; i < names.Length; i++)
            {
                var item = (ToolStripMenuItem)_themeMenu.Items[i];
                item.Text = names[i];
                item.Checked = i == selected;
                item.BackColor = MacTheme.Toolbar;
                item.ForeColor = MacTheme.TextPrimary;
            }
            _glassOption.Text = Tr("Hiệu ứng Liquid Glass", "Liquid Glass effects");
            _glassOption.Checked = _cfg.WindowGlass;
            _glassOption.BackColor = MacTheme.Toolbar;
            _glassOption.ForeColor = MacTheme.TextPrimary;
            _themeMenu.BackColor = MacTheme.Toolbar;
            ApplyGlassMaterial();
            _btnTheme.Text = names[selected] + "  ▾";
            _btnTheme.AccessibleName = Tr("Giao diện màu", "Color theme") + " – " + names[selected];
        }

        private void ApplyGlassMaterial()
        {
            bool allowed = !SystemInformation.HighContrast;
            bool enabled = _cfg.WindowGlass && allowed;
            if (MacTheme.GlassEnabled != enabled)
            {
                MacTheme.GlassEnabled = enabled;
                Invalidate(true);
            }
            if (_glassOption.Enabled != allowed) _glassOption.Enabled = allowed;
        }

        private void ApplyTheme()
        {
            bool light = MacTheme.ResolveLight(_cfg.Theme);
            if (light == MacTheme.Light) return;
            MacTheme.Light = light;
            RecolorControls(this);
            UpdateThemePicker();
            MacTheme.ApplyDarkTitleBar(Handle);
            RefreshStatusPills();
            UpdatePresetButtonsVisual();
            RebuildConsoleLog();
            Invalidate(true);
        }

        private static void RecolorControls(Control root)
        {
            var card = root as MacCard;
            if (card != null)
            {
                card.FillColor = MacTheme.Recolor(card.FillColor);
                card.BorderColor = MacTheme.Recolor(card.BorderColor);
            }
            var button = root as MacButton;
            if (button != null)
            {
                button.FillColor = MacTheme.Recolor(button.FillColor);
                button.BorderColor = MacTheme.Recolor(button.BorderColor);
            }
            var segment = root as MacSegmentedControl;
            if (segment != null) segment.ActiveFill = MacTheme.Recolor(segment.ActiveFill);
            root.BackColor = MacTheme.Recolor(root.BackColor);
            root.ForeColor = MacTheme.Recolor(root.ForeColor);
            foreach (Control child in root.Controls) RecolorControls(child);
        }

        private static string SourceCodeFromIndex(int idx)
        {
            switch (idx)
            {
                case 1: return "offline";
                case 2: return "local_installer";
                case 3: return "existing_disk";
                default: return "online";
            }
        }

        private static int SourceIndexFromCode(string code)
        {
            switch (code)
            {
                case "offline": return 1;
                case "local_installer": return 2;
                case "existing_disk": return 3;
                default: return 0;
            }
        }

        private void UpdateLocalSourceControls()
        {
            if (_lblLocalPathRow == null || _txtLocalImage == null || _btnBrowseImage == null) return;
            bool needFile = (_cfg.InstallSource == "local_installer" || _cfg.InstallSource == "existing_disk");
            _lblLocalPathRow.Text = _cfg.InstallSource == "existing_disk"
                ? Tr("File ổ đĩa macOS", "macOS Disk File")
                : (needFile ? Tr("File bộ cài macOS", "Installer Image") : Tr("Thư mục cache tải", "Installer Cache"));
            _txtLocalImage.ReadOnly = !needFile;
            _txtLocalImage.ForeColor = needFile ? MacTheme.TextPrimary : MacTheme.TextSecondary;
            if (!needFile)
            {
                string cacheDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), @".local\share\reims-ctl\installers");
                _txtLocalImage.Text = cacheDir;
                _btnBrowseImage.Text = Tr("Mở thư mục", "Open Folder");
            }
            else
            {
                _txtLocalImage.Text = _cfg.LocalImagePath ?? "";
                _btnBrowseImage.Text = Tr("Chọn file...", "Browse...");
            }
        }

        private void BrowseLocalImageIntoAdvanced()
        {
            if (_cfg.InstallSource != "local_installer" && _cfg.InstallSource != "existing_disk")
            {
                string cacheDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), @".local\share\reims-ctl\installers");
                try { Directory.CreateDirectory(cacheDir); Process.Start("explorer.exe", cacheDir); } catch { }
                return;
            }
            string picked = PickMacOsFile(_cfg.InstallSource == "existing_disk");
            if (!string.IsNullOrEmpty(picked))
            {
                _cfg.LocalImagePath = picked;
                _txtLocalImage.Text = picked;
                SaveConfig();
            }
        }

        private string PickMacOsFile(bool isDisk)
        {
            using (var ofd = new OpenFileDialog())
            {
                ofd.Title = isDisk
                    ? Tr("Chọn file ổ cứng macOS đã cài sẵn (.qcow2 / .img)", "Select pre-installed macOS disk image (.qcow2 / .img)")
                    : Tr("Chọn file bộ cài macOS có sẵn (.dmg / .img / .iso)", "Select local macOS installer image (.dmg / .img / .iso)");
                ofd.Filter = isDisk
                    ? Tr("Ổ đĩa ảo macOS (*.qcow2;*.img;*.raw)|*.qcow2;*.img;*.raw|Tất cả file (*.*)|*.*",
                         "macOS Virtual Disk (*.qcow2;*.img;*.raw)|*.qcow2;*.img;*.raw|All files (*.*)|*.*")
                    : Tr("Ảnh đĩa bộ cài macOS (*.dmg;*.img;*.iso;*.raw)|*.dmg;*.img;*.iso;*.raw|Tất cả file (*.*)|*.*",
                         "macOS Installer Image (*.dmg;*.img;*.iso;*.raw)|*.dmg;*.img;*.iso;*.raw|All files (*.*)|*.*");
                ofd.CheckFileExists = true;
                if (!string.IsNullOrEmpty(_cfg.LocalImagePath))
                {
                    try
                    {
                        string d = Path.GetDirectoryName(_cfg.LocalImagePath);
                        if (Directory.Exists(d)) ofd.InitialDirectory = d;
                    }
                    catch { }
                }
                return ofd.ShowDialog(this) == DialogResult.OK ? ofd.FileName : null;
            }
        }

        private void RefreshStatusPills()
        {
            if (_whpxState == 1)
            {
                _pillWhpx.Text = Tr("WHPX: Đã bật", "WHPX: Ready");
                _pillWhpx.DotColor = MacTheme.Green;
                _btnStep1Whpx.Text = Tr("1. WHPX đã bật", "1. WHPX enabled");
                _btnStep1Whpx.BorderColor = Color.FromArgb(60, 140, 80);
            }
            else
            {
                _pillWhpx.Text = Tr("WHPX: Chưa bật", "WHPX: Off");
                _pillWhpx.DotColor = MacTheme.Red;
                _btnStep1Whpx.Text = Tr("1. Bật WHPX", "1. Enable WHPX");
                _btnStep1Whpx.BorderColor = MacTheme.Red;
            }

            if (_hasReims && IsQemuInstall(SelectedQemuPath()))
            {
                _pillEngine.Text = Tr("Reims: Đã cài", "Reims: Installed");
                _pillEngine.DotColor = MacTheme.Green;
                _btnStep2Engine.Text = Tr("2. QEMU đã cài", "2. QEMU ready");
                _btnStep2Engine.BorderColor = Color.FromArgb(60, 140, 80);
            }
            else
            {
                _pillEngine.Text = Tr("Reims: Chưa cài", "Reims: Missing");
                _pillEngine.DotColor = MacTheme.Amber;
                _btnStep2Engine.Text = Tr("2. Cài engine", "2. Install engine");
                _btnStep2Engine.BorderColor = MacTheme.Amber;
            }

            string vmDisk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), @".local\share\reims-ctl\vms\" + _cfg.VmName + @"\disk.qcow2");
            bool hasVm = File.Exists(vmDisk);
            _btnStep3Create.Text = hasVm
                ? Tr("3. Tạo VM mới", "3. New VM")
                : Tr("3. Tạo VM", "3. Create VM");
            _btnStep3Create.FillColor = hasVm ? MacTheme.NeutralBtn : MacTheme.Blue;
            _btnStep3Create.BorderColor = hasVm ? Color.FromArgb(60, 140, 80) : Color.Transparent;

            bool toolsOn = (DateTime.UtcNow - ClipBridge.LastClipboardPollUtc).TotalSeconds < 10
                        || (DateTime.Now - _agentSeen).TotalSeconds < 15;
            bool vmRunning = Process.GetProcessesByName("qemu-system-x86_64").Length > 0;
            if (toolsOn)
            {
                _pillTools.Text = Tr("Tools: Đã kết nối", "Tools: Connected");
                _pillTools.DotColor = MacTheme.Green;
                _btnStep4Tools.Text = Tr("4. Tools đã nối", "4. Tools active");
                _btnStep4Tools.BorderColor = Color.FromArgb(60, 140, 80);
            }
            else if (vmRunning)
            {
                _pillTools.Text = _vmPaused ? Tr("VM: Tạm dừng", "VM: Paused") : Tr("VM: Đang chạy", "VM: Running");
                _pillTools.DotColor = _vmPaused ? MacTheme.Amber : MacTheme.Blue;
                _btnStep4Tools.Text = Tr("4. MacVM Tools", "4. MacVM Tools");
                _btnStep4Tools.BorderColor = MacTheme.Blue;
            }
            else
            {
                _vmPaused = false;
                _pillTools.Text = Tr("Tools: Đang chờ", "Tools: Standby");
                _pillTools.DotColor = MacTheme.TextMuted;
                _btnStep4Tools.Text = Tr("4. MacVM Tools", "4. MacVM Tools");
                _btnStep4Tools.BorderColor = MacTheme.NeutralBorder;
            }

            _btnStepDoctor.Text = Tr("Kiểm tra hệ thống", "System check");
            _pillWhpx.Invalidate();
            _pillEngine.Invalidate();
            _pillTools.Invalidate();
            _btnStep1Whpx.Invalidate();
            _btnStep2Engine.Invalidate();
            _btnStep3Create.Invalidate();
            _btnStep4Tools.Invalidate();
        }

        private void RefreshLiveStatus()
        {
            RefreshStatusPills();
            RefreshVmTelemetry();
        }

        private static string FormatBytes(long bytes)
        {
            if (bytes < 0) return "0 B";
            if (bytes >= 1073741824L) return (bytes / 1073741824.0).ToString("0.00") + " GB";
            if (bytes >= 1048576L) return (bytes / 1048576.0).ToString("0.0") + " MB";
            if (bytes >= 1024L) return (bytes / 1024.0).ToString("0") + " KB";
            return bytes + " B";
        }

        private static string FormatElapsed(TimeSpan ts)
        {
            if (ts.TotalHours >= 1.0)
                return string.Format("{0:00}:{1:00}:{2:00}", (int)ts.TotalHours, ts.Minutes, ts.Seconds);
            return string.Format("{0:00}:{1:00}", (int)ts.TotalMinutes, ts.Seconds);
        }

        private void TickProgressAnimation()
        {
            if (!SystemInformation.IsMenuAnimationEnabled || SystemInformation.HighContrast) return;
            if (_progBar == null || IsDisposed) return;
            if (_progBar.Indeterminate || _progBar.PulseActive)
            {
                _progBar.AnimPhase += 0.032f;
                if (_progBar.AnimPhase > 1000f) _progBar.AnimPhase = 0f;
                _progBar.Invalidate();
            }
            if (_taskRunning && _taskStartUtc != DateTime.MinValue)
            {
                RenderTaskProgressBar();
            }
        }

        private void RefreshProgressStripIdle()
        {
            if (_progBar == null || _lblProgStage == null || _lblProgMetrics == null) return;
            if (_taskRunning) { RenderTaskProgressBar(); return; }
            if (Process.GetProcessesByName("qemu-system-x86_64").Length > 0) return;

            string vmDisk = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), @".local\share\reims-ctl\vms\" + _cfg.VmName + @"\disk.qcow2");
            string vmToml = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), @".local\share\reims-ctl\vms\" + _cfg.VmName + @"\vm.toml");
            bool hasVm = File.Exists(vmToml);
            bool hasInstaller = false;
            if (hasVm)
            {
                try { hasInstaller = Regex.IsMatch(File.ReadAllText(vmToml), @"(?m)^installer\s*="); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }

            if (_hasCompletedTask && _lastTaskExitCode != 0)
            {
                _progBar.Indeterminate = false;
                _progBar.PulseActive = false;
                _progBar.BarColor = MacTheme.Red;
                _progBar.Value = 100;
                _lblProgStage.ForeColor = MacTheme.Red;
                _lblProgStage.Text = Tr("✗ Tác vụ gần nhất báo lỗi — xem chi tiết nhật ký bên dưới",
                                        "✗ Last task failed — check live console below");
                _lblProgMetrics.ForeColor = MacTheme.Red;
                _lblProgMetrics.Text = "Exit " + _lastTaskExitCode;
                _progBar.Invalidate();
                return;
            }

            _progBar.Indeterminate = false;
            _progBar.PulseActive = false;
            _progBar.BarColor = hasVm ? MacTheme.Green : MacTheme.Blue;
            _progBar.Value = 0;
            _lblProgStage.ForeColor = hasVm ? MacTheme.TextSecondary : MacTheme.TextMuted;
            _lblProgStage.Text = hasVm
                ? (hasInstaller
                    ? Tr("Sẵn sàng · Đã gắn đĩa cài — bấm ▶ Khởi động để cài",
                         "Ready · Installer attached — click ▶ Start to install")
                    : Tr("Sẵn sàng · Máy ảo NVMe sẵn sàng — bấm ▶ Khởi động",
                         "Ready · NVMe VM ready — click ▶ Start macOS"))
                : Tr("Sẵn sàng · Bấm '3. Tạo VM' để tạo hoặc nhập file",
                     "Ready · Click '3. Create VM' to download or import");
            long diskLen = 0;
            if (hasVm) { try { diskLen = new FileInfo(vmDisk).Length; } catch { } }
            _lblProgMetrics.ForeColor = MacTheme.TextMuted;
            _lblProgMetrics.Text = diskLen > 0 ? ("disk.qcow2: " + FormatBytes(diskLen)) : "—";
            _progBar.Invalidate();
        }

        private void RenderTaskProgressBar()
        {
            if (_progBar == null || IsDisposed || !IsHandleCreated) return;
            TimeSpan elapsed = _taskStartUtc != DateTime.MinValue ? (DateTime.UtcNow - _taskStartUtc) : TimeSpan.Zero;
            string title = Tr(_taskTitleVi, _taskTitleEn);
            string stage = string.IsNullOrEmpty(_taskStepDetail) ? title : (title + " · " + _taskStepDetail);
            _lblProgStage.ForeColor = MacTheme.Blue;
            _lblProgStage.Text = stage;
            _progBar.BarColor = MacTheme.Blue;

            if (_taskPct >= 0)
            {
                _progBar.Indeterminate = false;
                _progBar.PulseActive = (_taskPct < 100);
                _progBar.Value = _taskPct;
                string sizePart = string.IsNullOrEmpty(_taskSizeDetail) ? "" : (" · " + _taskSizeDetail);
                _lblProgMetrics.ForeColor = MacTheme.Teal;
                _lblProgMetrics.Text = string.Format("{0}%{1} · {2}", _taskPct, sizePart, FormatElapsed(elapsed));
            }
            else
            {
                _progBar.Indeterminate = true;
                _progBar.PulseActive = false;
                string sizePart = string.IsNullOrEmpty(_taskSizeDetail) ? Tr("Đang xử lý...", "Working...") : _taskSizeDetail;
                _lblProgMetrics.ForeColor = MacTheme.Teal;
                _lblProgMetrics.Text = string.Format("{0} · {1}", sizePart, FormatElapsed(elapsed));
            }
            _progBar.Invalidate();
        }

        private void UpdateProgressFromOutputLine(string line)
        {
            if (string.IsNullOrWhiteSpace(line) || !_taskRunning) return;
            string trimmed = line.Trim();

            // Strip leading "macos-vm: " prefix from reims-ctl progress lines
            int colon = trimmed.IndexOf(": ");
            string body = (colon > 0 && colon < 28) ? trimmed.Substring(colon + 2).Trim() : trimmed;

            var m = _rxPct.Match(body);
            if (m.Success)
            {
                int pct;
                if (int.TryParse(m.Groups[1].Value, out pct))
                {
                    _taskPct = Math.Max(0, Math.Min(100, pct));
                    if (m.Groups[2].Success && !string.IsNullOrEmpty(m.Groups[2].Value))
                        _taskSizeDetail = m.Groups[2].Value.Trim();
                    string stepPart = body.Substring(0, m.Index).Trim().TrimEnd(':').Trim();
                    if (!string.IsNullOrEmpty(stepPart)) _taskStepDetail = stepPart;
                }
            }
            else
            {
                var ms = _rxSizeOnly.Match(body);
                if (ms.Success)
                {
                    _taskSizeDetail = ms.Groups[1].Value.Trim();
                    string stepPart = body.Substring(0, ms.Index).Trim().TrimEnd(':').Trim();
                    if (!string.IsNullOrEmpty(stepPart)) _taskStepDetail = stepPart;
                }
                else
                {
                    string lower = body.ToLowerInvariant();
                    if (lower.Contains("downloading") || lower.Contains("converting") || lower.Contains("copying")
                        || lower.Contains("creating") || lower.Contains("extracting") || lower.Contains("verifying")
                        || lower.Contains("building") || lower.Contains("opencore") || lower.Contains("presenting"))
                    {
                        _taskStepDetail = body.Length > 58 ? body.Substring(0, 58) + "..." : body;
                        if (lower.Contains("creating the disk") || lower.Contains("copying the")) _taskPct = -1;
                    }
                }
            }

            try { if (IsHandleCreated && !IsDisposed) BeginInvoke(new Action(RenderTaskProgressBar)); } catch { }
        }

        private void RefreshVmTelemetry()
        {
            if (_taskRunning || _progBar == null || IsDisposed) return;

            var procs = Process.GetProcessesByName("qemu-system-x86_64");
            if (procs.Length == 0)
            {
                if (_lastQemuPid != -1)
                {
                    _lastQemuPid = -1;
                    _lastDiskBytes = -1;
                    _lastHeartbeatDiskBytes = -1;
                    RefreshProgressStripIdle();
                }
                return;
            }

            Process q = procs[0];
            try
            {
                DateTime now = DateTime.UtcNow;
                TimeSpan cpuNow = q.TotalProcessorTime;
                ulong ioNow;
                bool hasIo = ProcessIoHelper.TryGetIoBytes(q, out ioNow);

                string vmDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), @".local\share\reims-ctl\vms\" + _cfg.VmName);
                string vmDisk = Path.Combine(vmDir, "disk.qcow2");
                string vmToml = Path.Combine(vmDir, "vm.toml");
                long diskBytes = 0;
                try { if (File.Exists(vmDisk)) diskBytes = new FileInfo(vmDisk).Length; } catch { }
                bool installerAttached = false;
                try { if (File.Exists(vmToml)) installerAttached = File.ReadAllText(vmToml).Contains("installer ="); } catch { }

                double cpuPct = 0.0;
                double ioMBs = 0.0;
                double diskGrowMBs = 0.0;

                if (q.Id != _lastQemuPid)
                {
                    _lastQemuPid = q.Id;
                    try { _vmWatchStartUtc = q.StartTime.ToUniversalTime(); } catch { _vmWatchStartUtc = now; }
                    _lastTelUtc = now;
                    _lastQemuCpu = cpuNow;
                    _lastQemuIo = ioNow;
                    _lastDiskBytes = diskBytes;
                    _lastHeartbeatUtc = now;
                    _lastHeartbeatDiskBytes = diskBytes;
                }
                else
                {
                    double dt = (now - _lastTelUtc).TotalSeconds;
                    if (dt >= 0.4)
                    {
                        double dCpuMs = (cpuNow - _lastQemuCpu).TotalMilliseconds;
                        cpuPct = Math.Max(0.0, Math.Min(100.0, (dCpuMs / (dt * 1000.0 * Math.Max(1, Environment.ProcessorCount))) * 100.0));
                        if (hasIo && ioNow >= _lastQemuIo)
                            ioMBs = (ioNow - _lastQemuIo) / (dt * 1048576.0);
                        if (_lastDiskBytes >= 0 && diskBytes >= _lastDiskBytes)
                            diskGrowMBs = (diskBytes - _lastDiskBytes) / (dt * 1048576.0);

                        _lastTelUtc = now;
                        _lastQemuCpu = cpuNow;
                        _lastQemuIo = ioNow;
                        _lastDiskBytes = diskBytes;
                    }
                }

                TimeSpan elapsed = now - _vmWatchStartUtc;
                string elStr = FormatElapsed(elapsed);
                string growStr = diskGrowMBs >= 0.1 ? string.Format(" (+{0:0.0} MB/s)", diskGrowMBs) : "";

                if (_vmPaused)
                {
                    _progBar.Indeterminate = false;
                    _progBar.PulseActive = false;
                    _progBar.BarColor = MacTheme.Amber;
                    _progBar.Value = 100;
                    _lblProgStage.ForeColor = MacTheme.Amber;
                    _lblProgStage.Text = Tr("⏸ macOS đang tạm dừng (Freeze · 0% CPU)", "⏸ macOS Frozen (0% CPU)");
                    _lblProgMetrics.ForeColor = MacTheme.TextSecondary;
                    _lblProgMetrics.Text = string.Format("Ổ VM: {0} · {1}", FormatBytes(diskBytes), elStr);
                }
                else if (installerAttached)
                {
                    // Active macOS Recovery / OS Installation live monitor
                    const double typicalInstallBytes = 26.0 * 1073741824.0; // ~26 GB typical macOS install footprint
                    bool hasStartedWriting = diskBytes > (250L * 1048576L);
                    int estPct = hasStartedWriting ? Math.Max(2, Math.Min(96, (int)Math.Round((diskBytes / typicalInstallBytes) * 100.0))) : -1;

                    _progBar.BarColor = MacTheme.Teal;
                    if (estPct > 0)
                    {
                        _progBar.Indeterminate = false;
                        _progBar.PulseActive = true;
                        _progBar.Value = estPct;
                        _lblProgStage.ForeColor = MacTheme.Teal;
                        _lblProgStage.Text = Tr(
                            string.Format("Đang cài macOS (~{0}% ước lượng ổ đĩa · đang chạy)", estPct),
                            string.Format("Installing macOS (~{0}% disk est. · active)", estPct));
                    }
                    else
                    {
                        _progBar.Indeterminate = true;
                        _progBar.PulseActive = false;
                        _lblProgStage.ForeColor = MacTheme.Teal;
                        _lblProgStage.Text = Tr("Đang ở macOS Recovery / Đang tải bộ cài từ Apple...",
                                                "In macOS Recovery / Downloading installer from Apple...");
                    }

                    _lblProgMetrics.ForeColor = MacTheme.TextPrimary;
                    _lblProgMetrics.Text = string.Format(
                        Tr("Ổ VM: {0}{1} · CPU {2:0}% · I/O {3:0.0} MB/s · {4}",
                           "Disk: {0}{1} · CPU {2:0}% · I/O {3:0.0} MB/s · {4}"),
                        FormatBytes(diskBytes), growStr, cpuPct, ioMBs, elStr);

                    // Write periodic heartbeat to Live Console every 60s or every +1 GB growth so user knows it's NOT frozen
                    long growthSinceHb = (_lastHeartbeatDiskBytes >= 0) ? (diskBytes - _lastHeartbeatDiskBytes) : 0;
                    if ((now - _lastHeartbeatUtc).TotalSeconds >= 60.0 || growthSinceHb >= 1073741824L)
                    {
                        _lastHeartbeatUtc = now;
                        _lastHeartbeatDiskBytes = diskBytes;
                        string estTagVi = estPct > 0 ? string.Format(" (~{0}% ước lượng)", estPct) : "";
                        string estTagEn = estPct > 0 ? string.Format(" (~{0}% est.)", estPct) : "";
                        string deltaTag = growthSinceHb > 1048576L ? (" (+" + FormatBytes(growthSinceHb) + ")") : "";
                        AppendLog(
                            string.Format("[Tiến trình cài macOS · {0}] Đang hoạt động bình thường{1} — Ổ VM: {2}{3} | CPU: {4:0}% | I/O: {5:0.0} MB/s\n",
                                elStr, estTagVi, FormatBytes(diskBytes), deltaTag, cpuPct, ioMBs),
                            string.Format("[macOS Install Monitor · {0}] Active & healthy{1} — VM Disk: {2}{3} | CPU: {4:0}% | I/O: {5:0.0} MB/s\n",
                                elStr, estTagEn, FormatBytes(diskBytes), deltaTag, cpuPct, ioMBs),
                            MacTheme.Teal);
                    }
                }
                else
                {
                    _progBar.Indeterminate = false;
                    _progBar.PulseActive = false;
                    _progBar.BarColor = MacTheme.Green;
                    _progBar.Value = 100;
                    _lblProgStage.ForeColor = MacTheme.Green;
                    _lblProgStage.Text = Tr("● macOS đang chạy (Metal 3 Vulkan vGPU)", "● macOS Running (Metal 3 Vulkan vGPU)");
                    _lblProgMetrics.ForeColor = MacTheme.TextSecondary;
                    _lblProgMetrics.Text = string.Format(
                        Tr("Ổ VM: {0} · CPU {1:0}% · I/O {2:0.0} MB/s · {3}",
                           "Disk: {0} · CPU {1:0}% · I/O {2:0.0} MB/s · {3}"),
                        FormatBytes(diskBytes), cpuPct, ioMBs, elStr);
                }
                _progBar.Invalidate();
            }
            catch { }
            finally
            {
                foreach (var p in procs) { try { p.Dispose(); } catch { } }
            }
        }

        private void RefreshVmInfoCard()
        {
            int selCores = _stpCores.Value;
            int selRam = _stpRam.Value;
            string selGpu = SelectedGpu();
            string selRes;
            if (!TryReadResolution(_cbRes.Text, out selRes)) selRes = _cfg.Resolution;
            bool full = _tglFullScreen != null ? _tglFullScreen.Checked : _cfg.Borderless;

            if (_host == null)
            {
                _lblHostVal.Text = Environment.MachineName + " · " + Tr("Đang quét...", "Scanning...");
                _lblCpuVal.Text = Tr("Đang đọc CPU...", "Detecting CPU...");
                _lblRamVal.Text = Tr("Đang đọc RAM...", "Detecting RAM...");
                _lblGpuVal.Text = Tr("Đang đọc GPU...", "Detecting GPU...");
                _lblDispVal.Text = selRes;
                return;
            }

            string board = string.IsNullOrEmpty(_host.BoardName) ? _host.PcModel : _host.BoardName;
            _lblHostVal.Text = Environment.MachineName + (string.IsNullOrEmpty(board) ? "" : " · " + board);

            bool isMaxCpu = selCores >= _host.MaxSafeCores;
            bool isMaxRam = selRam >= _host.MaxSafeRamGB;

            _lblCpuVal.Text = _host.CpuLine(IsEn) + string.Format("  [VM: {0} vCPU{1}]", selCores, isMaxCpu ? " MAX" : "");
            _lblRamVal.Text = _host.RamLine(selRam, IsEn) + (isMaxRam ? "  [MAX]" : "");
            _lblGpuVal.Text = _host.GpuLine(selGpu, IsEn);
            string modeStr = full ? Tr("Toàn màn hình", "Full screen") : selRes;
            _lblDispVal.Text = string.Format(Tr("{0}×{1} @ {2} Hz  ·  VM: {3}",
                                                "{0}×{1} @ {2} Hz  ·  VM: {3}"),
                _host.ScreenW, _host.ScreenH, _host.ScreenHz, modeStr);

            _lblCpuMeta.Text = _host.ECores > 0
                ? Tr(string.Format("/ {0} luồng ({1} nhân · {2}P+{3}E)", _host.CpuThreads, _host.CpuCores, _host.PCores, _host.ECores),
                     string.Format("/ {0} threads ({1}C · {2}P+{3}E)", _host.CpuThreads, _host.CpuCores, _host.PCores, _host.ECores))
                : Tr(string.Format("/ {0} luồng ({1} nhân)", _host.CpuThreads, _host.CpuCores),
                     string.Format("/ {0} threads ({1} cores)", _host.CpuThreads, _host.CpuCores));

            string ramSpec = _host.RamType + (_host.RamMHz > 0 ? " " + _host.RamMHz + " MT/s" : "");
            int winLeftRam = Math.Max(0, _host.TotalRamGB - selRam);
            _lblRamMeta.Text = Tr(
                string.Format("/ {0} GB {1} (Chừa Win: {2} GB)", _host.TotalRamGB, ramSpec, winLeftRam),
                string.Format("/ {0} GB {1} (Win left: {2} GB)", _host.TotalRamGB, ramSpec, winLeftRam));
            _lblRamMeta.ForeColor = (winLeftRam <= _host.ReservedRamGB) ? MacTheme.Amber : MacTheme.TextSecondary;
        }

        // (#4) Clicking Optimal lights up Optimal and turns off Max
        private void ApplyRecommendedPreset(bool logMsg)
        {
            if (_host == null) return;
            _updatingControls = true;
            try
            {
                _stpCores.Maximum = _host.CpuThreads;
                _stpCores.Value = Math.Min(_stpCores.Maximum, _host.SugCores);
                _stpRam.Maximum = Math.Max(4, _host.TotalRamGB);
                _stpRam.Value = Math.Min(_stpRam.Maximum, Math.Max(4, _host.SugRamGB));
                int rIdx = _cbRes.FindStringExact(_host.SugRes);
                if (rIdx >= 0) _cbRes.SelectedIndex = rIdx;
                _tglPinPCores.Checked = _host.ECores > 0 && _host.SugCores <= _host.PThreads;
                _cfg.ActivePreset = "rec";
            }
            finally { _updatingControls = false; }
            UpdatePresetButtonsVisual();
            RefreshVmInfoCard();
            SaveConfig();
            if (logMsg)
            {
                AppendLog(
                    string.Format("[Tối ưu] Đã chọn cấu hình cân bằng tốt nhất: {0} vCPU (ghim P-Core), {1} GB RAM ({2} {3} MT/s), GPU {4}, chừa {5} GB RAM cho Windows hoạt động thoải mái.\n",
                        _stpCores.Value, _stpRam.Value, _host.RamType, _host.RamMHz, _cbGpu.SelectedItem, _host.TotalRamGB - _stpRam.Value),
                    string.Format("[Optimal] Selected best balanced preset: {0} vCPU (P-Core pinned), {1} GB RAM ({2} {3} MT/s), GPU {4}, leaving {5} GB RAM for Windows.\n",
                        _stpCores.Value, _stpRam.Value, _host.RamType, _host.RamMHz, _cbGpu.SelectedItem, _host.TotalRamGB - _stpRam.Value), MacTheme.Blue);
            }
        }

        // (#4, #8) Clicking Max lights up Max, reserves minimal RAM/CPU for Windows, and prints BIG BOLD RED warning
        private void ApplyMaxPreset()
        {
            if (_host == null) return;
            _updatingControls = true;
            try
            {
                _stpCores.Maximum = _host.CpuThreads;
                _stpCores.Value = _host.MaxSafeCores;
                _stpRam.Maximum = Math.Max(4, _host.TotalRamGB);
                _stpRam.Value = _host.MaxSafeRamGB;
                string natRes = _host.ScreenW + "x" + _host.ScreenH;
                int rIdx = _cbRes.FindStringExact(natRes);
                if (rIdx < 0)
                {
                    _cbRes.Items.Insert(0, natRes);
                    rIdx = 0;
                }
                _cbRes.SelectedIndex = rIdx;
                _tglPinPCores.Checked = false; // Disable 16-thread P-Core cap so all allocated threads run
                _cfg.ActivePreset = "max";
            }
            finally { _updatingControls = false; }
            UpdatePresetButtonsVisual();
            RefreshVmInfoCard();
            SaveConfig();

            AppendBigRedWarning(
                string.Format("⚠ CẢNH BÁO ĐỎ — ĐÃ BẬT MAX CẤU HÌNH ({0} vCPU / {1} GB RAM):\n" +
                              "• Hệ thống đã tự động trừ lại đúng {2} luồng CPU + {3} GB RAM tối thiểu cho Windows và driver NVIDIA Vulkan.\n" +
                              "• KHI CHẠY MÁY ẢO Ở CHẾ ĐỘ NÀY: CHỈ NÊN TẬP TRUNG DÙNG MACOS! Đóng trình duyệt nhiều tab, game hoặc app nặng bên Windows vì tài nguyên Windows đã cạn sát đáy.\n",
                    _stpCores.Value, _stpRam.Value, _host.ReservedCores, _host.ReservedRamGB),
                string.Format("⚠ CRITICAL WARNING — MAX SPECS ENABLED ({0} vCPU / {1} GB RAM):\n" +
                              "• Auto-reserved {2} CPU threads + {3} GB RAM as the bare minimum for Windows and the NVIDIA Vulkan driver.\n" +
                              "• WHILE RUNNING IN MAX MODE: FOCUS ONLY ON MACOS! Close heavy Windows apps/browsers because Windows host resources are near depletion.\n",
                    _stpCores.Value, _stpRam.Value, _host.ReservedCores, _host.ReservedRamGB));
        }

        private void ClearLog()
        {
            lock (_logLock) _logEntries.Clear();
            if (_rtbLog != null && !IsDisposed && IsHandleCreated)
                _rtbLog.Clear();
        }

        private void RenderLogEntry(LogEntry entry)
        {
            string txt = IsEn ? entry.En : entry.Vi;
            _rtbLog.SelectionStart = _rtbLog.TextLength;
            _rtbLog.SelectionLength = 0;
            if (entry.BigRed)
            {
                _rtbLog.SelectionColor = MacTheme.Red;
                _rtbLog.SelectionFont = _bigRedFont;
                _rtbLog.AppendText("\n" + txt + "\n");
                _rtbLog.SelectionFont = _rtbLog.Font;
            }
            else
            {
                _rtbLog.SelectionColor = MacTheme.Recolor(entry.Color);
                _rtbLog.SelectionFont = _rtbLog.Font;
                _rtbLog.AppendText(txt);
            }
        }

        private void RebuildConsoleLog()
        {
            if (_rtbLog == null || IsDisposed || !IsHandleCreated) return;
            List<LogEntry> snapshot;
            lock (_logLock) snapshot = new List<LogEntry>(_logEntries);
            _rtbLog.SuspendLayout();
            _rtbLog.Clear();
            foreach (var entry in snapshot) RenderLogEntry(entry);
            _rtbLog.ScrollToCaret();
            _rtbLog.ResumeLayout();
        }

        private void PushLogEntry(LogEntry entry)
        {
            lock (_logLock)
            {
                _logEntries.Add(entry);
                if (_logEntries.Count > 5000) _logEntries.RemoveRange(0, _logEntries.Count - 4000);
            }
            if (IsDisposed || !IsHandleCreated) return;
            if (InvokeRequired)
            {
                try
                {
                    BeginInvoke(new Action(() =>
                    {
                        if (IsDisposed || !IsHandleCreated) return;
                        RenderLogEntry(entry);
                        _rtbLog.ScrollToCaret();
                    }));
                }
                catch { }
                return;
            }
            RenderLogEntry(entry);
            _rtbLog.ScrollToCaret();
        }

        private void AppendBigRedWarning(string vi, string en)
        {
            PushLogEntry(new LogEntry { Vi = vi, En = en, Color = Color.FromArgb(255, 75, 65), BigRed = true });
        }

        private void AppendBigRedWarning(string text)
        {
            AppendBigRedWarning(text, text);
        }

        private void AppendLog(string vi, string en, Color? color = null)
        {
            PushLogEntry(new LogEntry { Vi = vi, En = en, Color = color ?? MacTheme.TextPrimary, BigRed = false });
        }

        private void AppendLog(string text, Color? color = null)
        {
            AppendLog(text, text, color);
        }

        private void AppendExternalLine(string line, Color? color = null)
        {
            string vi = line, en = line;
            if (line.Contains("=== KIỂM TRA WINDOWS HYPERVISOR PLATFORM (WHPX) ===") || line.Contains("=== KIEM TRA WINDOWS HYPERVISOR PLATFORM (WHPX) ===") || line.Contains("=== CHECKING WINDOWS HYPERVISOR PLATFORM (WHPX) ==="))
            {
                vi = "=== KIỂM TRA WINDOWS HYPERVISOR PLATFORM (WHPX) ===";
                en = "=== CHECKING WINDOWS HYPERVISOR PLATFORM (WHPX) ===";
            }
            else if (line.StartsWith("WHPX: ĐÃ BẬT") || line.StartsWith("WHPX: DA BAT") || line.StartsWith("WHPX: ENABLED"))
            {
                vi = "WHPX: ĐÃ BẬT (InstallState = 1)";
                en = "WHPX: ENABLED (InstallState = 1)";
            }
            else if (line.StartsWith("WHPX: CHƯA BẬT") || line.StartsWith("WHPX: CHUA BAT") || line.StartsWith("WHPX: DISABLED"))
            {
                vi = "WHPX: CHƯA BẬT -> Bấm '1. Bật WHPX' và khởi động lại máy";
                en = "WHPX: DISABLED -> Click '1. Enable WHPX' and restart PC";
            }
            else if (line.Contains("=== DANH SÁCH GPU VULKAN ===") || line.Contains("=== DANH SACH GPU VULKAN ===") || line.Contains("=== VULKAN GPU LIST ==="))
            {
                vi = "=== DANH SÁCH GPU VULKAN ===";
                en = "=== VULKAN GPU LIST ===";
            }
            else if (line.StartsWith("[MacVM Native] Đang cài đặt") || line.StartsWith("[MacVM Native] Cai dat") || line.StartsWith("[MacVM Native] Installing"))
            {
                vi = "[MacVM Native] Đang cài đặt / Cập nhật steelbrain/reims-vgpu...";
                en = "[MacVM Native] Installing / Updating steelbrain/reims-vgpu...";
            }
            AppendLog(vi + "\n", en + "\n", color);
        }

        // (#1) Inject RestrictEvents.kext + revcpu=1 into OpenCore image + CPU model-id so About This Mac shows real CPU name
        private void PatchOpenCoreRealCpuNameAsync()
        {
            SaveConfig();
            Task.Run(() =>
            {
                try
                {
                    bool ok = EnsureOpenCoreRealCpuKexts(true);
                    if (ok)
                    {
                        string cpuBrand = (_host != null && !string.IsNullOrEmpty(_host.CpuName)) ? _host.CpuName : "Host CPU";
                        AppendLog(
                            string.Format("[OK] Đã nạp RestrictEvents.kext + Lilu.kext vào OpenCore và gắn tên CPU thật '{0}'.\n" +
                                          "  ↳ Khởi động lại máy ảo macOS 1 lần để mục About This Mac hiển thị đúng '{0}'!\n", cpuBrand),
                            string.Format("[OK] Injected RestrictEvents.kext + Lilu.kext into OpenCore with real CPU name '{0}'.\n" +
                                          "  ↳ Restart macOS VM once for About This Mac to display '{0}'!\n", cpuBrand), MacTheme.Green);
                    }
                }
                catch (Exception ex)
                {
                    AppendLog("[Lỗi nạp tên CPU] " + ex.Message + "\n", "[CPU Name Patch Error] " + ex.Message + "\n", MacTheme.Red);
                }
            });
        }

        private bool EnsureOpenCoreRealCpuKexts(bool verbose)
        {
            string vmDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), @".local\share\reims-ctl\vms\" + _cfg.VmName);
            string ocPath = Path.Combine(vmDir, "opencore.qcow2");
            if (!File.Exists(ocPath) || !File.Exists(_reimsUtil))
            {
                if (verbose) AppendLog("[Chưa có opencore.qcow2] Hãy tạo VM trước.\n", "[Missing opencore.qcow2] Create VM first.\n", MacTheme.Amber);
                return false;
            }

            // Check if RestrictEvents.kext is already inside opencore.qcow2
            byte[] ocBytes = File.ReadAllBytes(ocPath);
            string ascii = Encoding.ASCII.GetString(ocBytes);
            bool alreadyHas = ascii.IndexOf("RestrictEvents.kext", StringComparison.OrdinalIgnoreCase) >= 0;
            if (alreadyHas && !verbose) return false;

            bool vmRunning = Process.GetProcessesByName("qemu-system-x86_64").Length > 0;
            if (vmRunning)
            {
                if (verbose)
                {
                    if (alreadyHas)
                        AppendLog("[OpenCore] Đĩa OpenCore đã có sẵn RestrictEvents.kext. Hãy tắt VM rồi bật lại để áp dụng tên CPU thật.\n",
                                  "[OpenCore] OpenCore image already contains RestrictEvents.kext. Stop and start the VM to apply the real CPU name.\n", MacTheme.Amber);
                    else
                        AppendLog("[OpenCore] Máy ảo đang chạy nên file opencore.qcow2 đang được khóa. Hãy bấm 'Dừng VM', sau đó bấm 'Khởi động macOS' (app sẽ tự động nạp RestrictEvents.kext trước khi mở VM)!\n",
                                  "[OpenCore] VM is currently running so opencore.qcow2 is locked. Click 'Stop VM', then 'Start macOS' (Studio will auto-inject RestrictEvents.kext before launch)!\n", MacTheme.Amber);
                }
                return false;
            }

            string kextCustomDir = Path.Combine(_appDir, "kexts");
            string liluPath = Path.Combine(kextCustomDir, "Lilu.kext");
            string revPath = Path.Combine(kextCustomDir, "RestrictEvents.kext");
            if (!Directory.Exists(liluPath) || !Directory.Exists(revPath))
            {
                if (verbose) AppendLog("[Thiếu kext] Không tìm thấy Lilu.kext / RestrictEvents.kext trong thư mục kexts.\n", "[Missing kext] Lilu.kext / RestrictEvents.kext not found in kexts folder.\n", MacTheme.Amber);
                return false;
            }

            // Locate reims-ctl prebuilt kexts directory
            string prebuiltRoot = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), @".local\share\reims-ctl\prebuilt");
            string reimsKextDir = null;
            if (Directory.Exists(prebuiltRoot))
            {
                reimsKextDir = Directory.GetDirectories(prebuiltRoot, "kexts-*")
                    .OrderByDescending(d => Directory.GetLastWriteTimeUtc(d))
                    .FirstOrDefault();
            }
            if (string.IsNullOrEmpty(reimsKextDir)) return false;

            // Extract existing SMBIOS identity from opencore.qcow2 so Apple ID / machine identity stays 100% identical
            string model = "iMac20,1", serial = "C02D83ZDPN5T", mlb = "C02034609CDPHC1FB", uuid = "205264C3-2728-4273-B107-928E084A658F", rom = "52:54:00:2c:23:46";
            try
            {
                model = ExtractPlistString(ascii, "SystemProductName") ?? model;
                serial = ExtractPlistString(ascii, "SystemSerialNumber") ?? serial;
                mlb = ExtractPlistString(ascii, "MLB") ?? mlb;
                uuid = ExtractPlistString(ascii, "SystemUUID") ?? uuid;
                string vmToml = Path.Combine(vmDir, "vm.toml");
                if (File.Exists(vmToml))
                {
                    foreach (var ln in File.ReadAllLines(vmToml))
                    {
                        if (ln.Trim().StartsWith("mac ="))
                            rom = ln.Split('=')[1].Trim().Trim('"', '\'');
                    }
                }
            }
            catch { }

            string bootArgs = "keepsyms=1 tlbto_us=0 vti=9 -lilubetaall -revbeta revcpu=1";
            string newOc = Path.Combine(vmDir, "opencore.realcpu.qcow2");
            if (File.Exists(newOc)) File.Delete(newOc);

            var args = new StringBuilder();
            args.AppendFormat("opencore -o \"{0}\" --model \"{1}\" --serial \"{2}\" --mlb \"{3}\" --uuid \"{4}\" --rom \"{5}\" --boot-args \"{6}\" --no-ovmf",
                newOc, model, serial, mlb, uuid, rom, bootArgs);
            if (_cfg.DisableSip) args.Append(" --disable-sip");

            string[] kextOrder = new[]
            {
                Path.Combine(reimsKextDir, "Graft.kext"),
                Path.Combine(reimsKextDir, "ReimsGraphics.kext"),
                Path.Combine(reimsKextDir, "RgfxGate.kext"),
                liluPath,
                revPath
            };
            foreach (var kp in kextOrder)
            {
                if (Directory.Exists(kp))
                    args.AppendFormat(" --add-kext \"{0},20.0.0\"", kp);
            }

            var psi = new ProcessStartInfo
            {
                FileName = _reimsUtil,
                Arguments = args.ToString(),
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            psi.EnvironmentVariables["HOME"] = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

            using (var p = Process.Start(psi))
            {
                p.WaitForExit(30000);
                if (p.ExitCode != 0 || !File.Exists(newOc))
                {
                    string err = p.StandardError.ReadToEnd();
                    if (verbose) AppendLog("[reims-util opencore] " + err + "\n", MacTheme.Red);
                    return false;
                }
            }

            string bakOc = Path.Combine(vmDir, "opencore.pre-realcpu.qcow2");
            if (!File.Exists(bakOc)) File.Copy(ocPath, bakOc, true);
            File.Copy(newOc, ocPath, true);
            File.Delete(newOc);
            return true;
        }

        private static string ExtractPlistString(string xml, string key)
        {
            string tag = "<key>" + key + "</key>";
            int i = xml.IndexOf(tag, StringComparison.Ordinal);
            if (i < 0) return null;
            int s = xml.IndexOf("<string>", i + tag.Length, StringComparison.Ordinal);
            if (s < 0 || s - i > 120) return null;
            s += 8;
            int e = xml.IndexOf("</string>", s, StringComparison.Ordinal);
            if (e < 0 || e - s > 120) return null;
            return xml.Substring(s, e - s).Trim();
        }

        // Instant 1-Second VM Freeze / Resume via QMP Unix Socket
        private void TogglePauseVm()
        {
            string vmDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), @".local\share\reims-ctl\vms\" + _cfg.VmName);
            string qmpPath = Path.Combine(vmDir, "qmp.sock");
            if (!File.Exists(qmpPath) || Process.GetProcessesByName("qemu-system-x86_64").Length == 0)
            {
                AppendLog("[Tạm dừng] Máy ảo chưa chạy.\n", "[Freeze] VM is not running.\n", MacTheme.Amber);
                return;
            }
            string cmd = _vmPaused ? "cont" : "stop";
            Task.Run(() =>
            {
                try
                {
                    if (SendQmpCommand(qmpPath, cmd))
                    {
                        _vmPaused = !_vmPaused;
                        BeginInvoke(new Action(() =>
                        {
                            ApplyLanguage();
                            if (_vmPaused)
                                AppendLog("[⏸ Tạm dừng] Đã đóng băng máy ảo macOS tức thì (0% tải CPU/GPU). Bấm '▶ Tiếp tục' để làm việc tiếp trong 1 giây!\n",
                                          "[⏸ Frozen] macOS VM paused instantaneously (0% CPU/GPU load). Click '▶ Resume' to continue in 1 second!\n", MacTheme.Amber);
                            else
                                AppendLog("[▶ Tiếp tục] Máy ảo macOS đã hoạt động trở lại!\n",
                                          "[▶ Resumed] macOS VM is active again!\n", MacTheme.Green);
                        }));
                    }
                }
                catch (Exception ex)
                {
                    AppendLog("[Lỗi tạm dừng QMP] " + ex.Message + "\n", "[QMP Freeze Error] " + ex.Message + "\n", MacTheme.Red);
                }
            });
        }

        private static bool SendQmpCommand(string socketPath, string command)
        {
            using (var sock = new Socket(AddressFamily.Unix, SocketType.Stream, ProtocolType.Unspecified))
            {
                sock.ReceiveTimeout = 3000;
                sock.SendTimeout = 3000;
                sock.Connect(new UnixDomainSocketEndPoint(socketPath));
                byte[] buf = new byte[4096];
                int n = sock.Receive(buf);
                if (n <= 0) return false;
                byte[] cap = Encoding.ASCII.GetBytes("{\"execute\":\"qmp_capabilities\"}\n");
                sock.Send(cap);
                n = sock.Receive(buf);
                byte[] exec = Encoding.ASCII.GetBytes("{\"execute\":\"" + command + "\"}\n");
                sock.Send(exec);
                n = sock.Receive(buf);
                return n > 0;
            }
        }

        private class UnixDomainSocketEndPoint : EndPoint
        {
            private readonly string _path;
            private readonly byte[] _encoded;
            public UnixDomainSocketEndPoint(string path)
            {
                _path = path;
                _encoded = Encoding.UTF8.GetBytes(_path);
            }
            public override AddressFamily AddressFamily { get { return AddressFamily.Unix; } }
            public override SocketAddress Serialize()
            {
                var sa = new SocketAddress(AddressFamily.Unix, 2 + _encoded.Length + 1);
                sa[0] = 1; // AF_UNIX low byte
                sa[1] = 0; // AF_UNIX high byte
                for (int i = 0; i < _encoded.Length; i++) sa[2 + i] = _encoded[i];
                sa[2 + _encoded.Length] = 0;
                return sa;
            }
            public override EndPoint Create(SocketAddress socketAddress) { return this; }
        }

        private void ScanSystemAsync()
        {
            Task.Run(() =>
            {
                try
                {
                    var host = HostInfo.Detect();
                    int whpxState = HostInfo.IsHypervisorRunning() ? 1 : 2;
                    bool hasReims = File.Exists(_reimsCtl);
                    var adapters = hasReims ? ScanReimsGpus() : null;

                    BeginInvoke(new Action(() =>
                    {
                        _host = host;
                        _whpxState = whpxState;
                        _hasReims = hasReims;

                        _updatingControls = true;
                        try
                        {
                            string nativeResolution = host.ScreenW + "x" + host.ScreenH;
                            if (host.ScreenW > 0 && host.ScreenH > 0 && _cbRes.FindStringExact(nativeResolution) < 0)
                                _cbRes.Items.Add(nativeResolution);
                            _stpCores.Maximum = host.CpuThreads;
                            _stpCores.Value = Math.Min(_stpCores.Maximum, Math.Max(1, _cfg.Cores));
                            _stpRam.Maximum = Math.Max(4, host.TotalRamGB);
                            _stpRam.Value = Math.Min(_stpRam.Maximum, Math.Max(4, _cfg.RamGB));

                            if (adapters != null) UpdateGpuChoices(adapters);
                        }
                        finally { _updatingControls = false; }

                        ApplyLanguage();
                        UpdatePresetButtonsVisual();
                        if (hasReims && adapters == null)
                            AppendLog("Chưa đọc được danh sách GPU từ Reims. Dùng Doctor để kiểm tra driver và thử lại.\n",
                                "Could not read the Reims GPU list. Use Doctor to check the driver and retry.\n", MacTheme.Amber);
                        else if (adapters != null && adapters.Length == 0)
                            AppendLog("Reims không thấy GPU Vulkan. Có thể chọn hiển thị cơ bản VMware SVGA.\n",
                                "Reims found no Vulkan GPU. VMware SVGA basic display is available.\n", MacTheme.Amber);

                        AppendLog("=== MacNest VM 1.1.5 ===\n",
                                  "=== MacNest VM 1.1.5 ===\n", MacTheme.Blue);
                        AppendLog(host.Report(false), host.Report(true), MacTheme.Green);

                        if (_isFirstRun)
                        {
                            _isFirstRun = false;
                            ApplyRecommendedPreset(true);
                        }

                        // (#9) Notice if Windows DPI scaling or cross-GPU display output is detected
                        if (host.ScreenW != host.ScreenPtW && host.ScreenPtW > 0)
                        {
                            int scalePct = (int)Math.Round(host.ScreenW * 100.0 / host.ScreenPtW);
                            AppendLog(
                                string.Format("• Lưu ý chống xé chữ (#9): Màn hình Windows đang để Scale {0}% ({1}×{2} trên {3}×{4}). Bật 'Full màn hình (1:1)' sẽ giúp macOS hiển thị pixel 1:1 sắc nét và kéo cửa sổ mượt nhất!\n",
                                    scalePct, host.ScreenPtW, host.ScreenPtH, host.ScreenW, host.ScreenH),
                                string.Format("• Smooth Text Tip (#9): Windows display scaling is {0}% ({1}×{2} on {3}×{4}). Enabling 'Full Screen (1:1)' gives 1:1 native pixel mapping and eliminates DWM scaling shimmer!\n",
                                    scalePct, host.ScreenPtW, host.ScreenPtH, host.ScreenW, host.ScreenH), MacTheme.Teal);
                        }
                    }));
                }
                catch (Exception ex)
                {
                    AppendLog("[Lỗi quét phần cứng] " + ex.Message + "\n", "[Hardware Scan Error] " + ex.Message + "\n", MacTheme.Red);
                }
            });
        }

        private sealed class VulkanAdapter
        {
            public string Number, Name, PciId, Driver;
            public string Key { get { return PciId + "|" + Driver; } }
            public override string ToString()
            {
                return Name + " [" + PciId + "]" + (Driver.Length > 0 ? " · " + Driver : "");
            }
        }

        private static VulkanAdapter[] ParseReimsGpus(string output)
        {
            return Regex.Matches(output, @"(?m)^[ \t]*(\d+)\.[ \t]+([^\r\n]+?)[ \t]+\[([0-9a-fA-F]{4}:[0-9a-fA-F]{4})\](?:[ \t]+([^\r\n]+))?[ \t]*\r?$")
                .Cast<Match>().Select(match => new VulkanAdapter
                {
                    Number = match.Groups[1].Value,
                    Name = match.Groups[2].Value.Trim(),
                    PciId = match.Groups[3].Value.ToLowerInvariant(),
                    Driver = Path.GetFileName(match.Groups[4].Value.Trim())
                }).ToArray();
        }

        private string ReadReimsOutput(string arguments)
        {
            try
            {
                var start = ReimsCommand(arguments);
                start.RedirectStandardOutput = true;
                start.StandardOutputEncoding = Encoding.UTF8;
                using (var process = Process.Start(start))
                {
                    var read = process.StandardOutput.ReadToEndAsync();
                    if (!process.WaitForExit(15000))
                    {
                        process.Kill();
                        return null;
                    }
                    if (process.ExitCode != 0) return null;
                    return read.GetAwaiter().GetResult();
                }
            }
            catch { return null; }
        }

        private VulkanAdapter[] ScanReimsGpus()
        {
            string output = ReadReimsOutput("gpus");
            if (output == null) return null;
            var adapters = ParseReimsGpus(output);
            return adapters.Length > 0 || output.Contains("No Vulkan GPU found") ? adapters : null;
        }

        private static VulkanAdapter ResolveGpuChoice(VulkanAdapter[] adapters, string name, string key)
        {
            if (string.IsNullOrEmpty(name)) return null;
            if (string.IsNullOrEmpty(key))
            {
                var names = adapters.Where(a => string.Equals(a.Name, name, StringComparison.OrdinalIgnoreCase)).ToArray();
                return names.Length == 1 ? names[0] : null;
            }

            var exact = adapters.Where(a => string.Equals(a.Key, key, StringComparison.OrdinalIgnoreCase)).ToArray();
            if (exact.Length != 0) return exact.Length == 1 ? exact[0] : null;

            // A driver replacement can change the ICD manifest name for the same PCI device.
            string pciId = key.Split('|')[0];
            var samePci = adapters.Where(a => string.Equals(a.PciId, pciId, StringComparison.OrdinalIgnoreCase)).ToArray();
            return samePci.Length == 1 ? samePci[0] : null;
        }

        private void UpdateGpuChoices(VulkanAdapter[] adapters)
        {
            string name = SelectedGpu();
            var current = _cbGpu.SelectedItem as VulkanAdapter;
            string key = current != null ? current.Key : name == _cfg.GpuName ? _cfg.GpuAdapterKey : "";
            var match = ResolveGpuChoice(adapters, name, key);
            _cbGpu.BeginUpdate();
            try
            {
                _cbGpu.Items.Clear();
                _cbGpu.Items.Add(AutoGpuLabel());
                _cbGpu.Items.AddRange(adapters);
                _cbGpu.SelectedItem = match != null ? (object)match : _cbGpu.Items[0];
            }
            finally { _cbGpu.EndUpdate(); }
            if (name.Length > 0 && match == null)
                AppendLog("GPU đã lưu không còn khớp duy nhất. Reims đang ở chế độ tự động.\n",
                    "The saved GPU selection no longer resolves uniquely. Reims is set to automatic selection.\n", MacTheme.Amber);
        }

        private string GpuArgument()
        {
            var adapter = _cbGpu.SelectedItem as VulkanAdapter;
            return adapter != null ? adapter.Number : string.IsNullOrEmpty(_cfg.GpuName) ? "auto" : _cfg.GpuName;
        }

        private static bool NeedsDedicatedImages(VulkanAdapter selected, VulkanAdapter[] adapters)
        {
            Func<VulkanAdapter, bool> isTestedRadeon = adapter =>
                adapter.PciId == "1002:73ef" || adapter.PciId == "1002:1681";
            return selected != null ? isTestedRadeon(selected) : adapters.Length > 0 && adapters.All(isTestedRadeon);
        }

        private static bool SupportsVmEnvironment(string help)
        {
            return help != null && Regex.IsMatch(help, @"(?m)^[ \t]*--env(?:\s|=)");
        }

        private static string CaptureOption(string help, bool capture)
        {
            if (help == null || !Regex.IsMatch(help, @"(?m)^[ 	]*--capture(?:[\s=\[]|$)")) return "";
            return " --capture " + (capture ? "true" : "false");
        }

        private static int MacOsIndex(string id)
        {
            return id == "26" ? 0 : Math.Max(0, Array.IndexOf(MacOsIds, id));
        }

        private string[] GraphicsChoices()
        {
            return new[] { "Reims vGPU · Vulkan / Metal", Tr("VMware SVGA · hiển thị cơ bản", "VMware SVGA · basic display") };
        }

        private string AutoGpuLabel() { return Tr("GPU tự động (Reims)", "Automatic GPU (Reims)"); }

        private string SelectedGpu()
        {
            if (_cbGpu.SelectedIndex <= 0) return "";
            var adapter = _cbGpu.SelectedItem as VulkanAdapter;
            return adapter != null ? adapter.Name : _cbGpu.SelectedItem.ToString();
        }

        private static bool TryReadResolution(string value, out string resolution)
        {
            resolution = null;
            var match = Regex.Match(value, @"^\s*([0-9]+)\s*[xX×]\s*([0-9]+)\s*$");
            int width, height;
            if (!match.Success || !int.TryParse(match.Groups[1].Value, out width) ||
                !int.TryParse(match.Groups[2].Value, out height) || width < 1 || height < 1 ||
                width > ushort.MaxValue || height > ushort.MaxValue)
                return false;
            resolution = width + "x" + height;
            return true;
        }

        private void ApplyGraphicsMode()
        {
            if (_taskRunning || _preparingStart || _startingVm || !ValidateResolution()) return;
            string vmConfig = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                @".local\share\reims-ctl\vms", _cfg.VmName, "vm.toml");
            if (!File.Exists(_reimsCtl) || !File.Exists(vmConfig))
            {
                AppendLog("Tạo máy ảo trước khi áp dụng chế độ đồ họa.\n",
                    "Create a VM before applying a graphics mode.\n", MacTheme.Amber);
                return;
            }
            string pidPath = Path.Combine(Path.GetDirectoryName(vmConfig), "qemu.pid");
            int pid;
            if (File.Exists(pidPath) && int.TryParse(File.ReadAllText(pidPath).Trim(), out pid))
            {
                try
                {
                    using (var process = Process.GetProcessById(pid))
                    {
                        if (process.ProcessName == "qemu-system-x86_64" && !process.HasExited)
                        {
                            AppendLog("Tắt máy ảo trước khi đổi chế độ đồ họa.\n",
                                "Shut down the VM before changing its graphics mode.\n", MacTheme.Amber);
                            return;
                        }
                    }
                }
                catch (ArgumentException) { }
            }
            SaveConfig();
            string options = _cfg.UseBasicGraphics ? " --graphics vmware-svga" : " --graphics reims-vgpu --displays 1";
            if (!_cfg.UseBasicGraphics)
                options += " --resolution " + _cfg.Resolution + " --gpu \"" + GpuArgument() + "\"";
            RunStreamingCommand(_reimsCtl, "set " + _cfg.VmName + options,
                "Đổi chế độ đồ họa", "Change graphics mode");
        }

        private bool ValidateResolution()
        {
            string resolution;
            if (TryReadResolution(_cbRes.Text, out resolution))
            {
                _cbRes.Text = resolution;
                return true;
            }
            _segView.SelectedIndex = 1;
            _cbRes.Focus();
            MessageBox.Show(this, Tr("Nhập rộng × cao, mỗi chiều từ 1 đến 65535, ví dụ 3440x1440.",
                "Enter width × height, each from 1 to 65535, for example 3440x1440."),
                "MacNest VM", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        private void SyncControlsToConfig()
        {
            _cfg.MacOS = MacOsIds[Math.Max(0, _cbMacOS.SelectedIndex)];
            _cfg.UseBasicGraphics = _cbGraphics.SelectedIndex == 1;
            if (_cbInstallSource != null && _cbInstallSource.SelectedIndex >= 0)
                _cfg.InstallSource = SourceCodeFromIndex(_cbInstallSource.SelectedIndex);
            if (_txtLocalImage != null && (_cfg.InstallSource == "local_installer" || _cfg.InstallSource == "existing_disk"))
                _cfg.LocalImagePath = _txtLocalImage.Text.Trim();
            string gpuName = SelectedGpu();
            var adapter = _cbGpu.SelectedItem as VulkanAdapter;
            if (adapter != null) _cfg.GpuAdapterKey = adapter.Key;
            else if (gpuName.Length == 0 || gpuName != _cfg.GpuName) _cfg.GpuAdapterKey = "";
            _cfg.GpuName = gpuName;
            _cfg.Cores = _stpCores.Value;
            _cfg.RamGB = _stpRam.Value;
            _cfg.DiskGB = _stpDisk.Value;
            string resolution;
            if (TryReadResolution(_cbRes.Text, out resolution)) _cfg.Resolution = resolution;
            _cfg.Displays = 1; // multi-monitor hidden in this build
            _cfg.Borderless = _tglFullScreen.Checked;
            _cfg.BootArgs = _txtBootArgs.Text.Trim();
            _cfg.PinPCores = _tglPinPCores.Checked;
            _cfg.PassRealCpuName = _tglRealCpuName.Checked;
            _cfg.PassRealSmbiosRam = _tglRealSmbiosRam.Checked;
            _cfg.PcMouseMode = _tglPcMouse.Checked;
            _cfg.GrabKeyboard = _tglGrabKeyboard.Checked;
            _cfg.BlockAutoUpdate = _tglNoUpdate.Checked;
        }

        private void SaveConfig()
        {
            SyncControlsToConfig();
            var lines = new[]
            {
                "Lang=" + _cfg.Lang,
                "Theme=" + _cfg.Theme,
                "WindowGlass=" + _cfg.WindowGlass,
                "QemuPath=" + _cfg.QemuPath,
                "Mode=" + _cfg.Mode,
                "VmName=" + _cfg.VmName,
                "MacOS=" + _cfg.MacOS,
                "InstallSource=" + _cfg.InstallSource,
                "LocalImagePath=" + _cfg.LocalImagePath,
                "DiskImportMode=" + _cfg.DiskImportMode,
                "OfflineDisableNet=" + _cfg.OfflineDisableNet,
                "GpuName=" + _cfg.GpuName,
                "GpuAdapterKey=" + _cfg.GpuAdapterKey,
                "UseBasicGraphics=" + _cfg.UseBasicGraphics,
                "Cores=" + _cfg.Cores,
                "RamGB=" + _cfg.RamGB,
                "DiskGB=" + _cfg.DiskGB,
                "Resolution=" + _cfg.Resolution,
                "Displays=" + _cfg.Displays,
                "Borderless=" + _cfg.Borderless,
                "ActivePreset=" + _cfg.ActivePreset,
                "BootArgs=" + _cfg.BootArgs,
                "PinPCores=" + _cfg.PinPCores,
                "DisableSip=" + _cfg.DisableSip,
                "PassRealSmbiosRam=" + _cfg.PassRealSmbiosRam,
                "PassRealCpuName=" + _cfg.PassRealCpuName,
                "PcMouseMode=" + _cfg.PcMouseMode,
                "GrabKeyboard=" + _cfg.GrabKeyboard,
                "BlockAutoUpdate=" + _cfg.BlockAutoUpdate
            };
            File.WriteAllLines(_cfgPath, lines, Encoding.UTF8);
        }

        private void LoadConfig()
        {
            if (!File.Exists(_cfgPath)) return;
            foreach (var line in File.ReadAllLines(_cfgPath, Encoding.UTF8))
            {
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;
                string k = line.Substring(0, eq).Trim();
                string v = line.Substring(eq + 1).Trim();
                switch (k)
                {
                    case "Lang": _cfg.Lang = v; break;
                    case "Theme": if (ThemeModes.Contains(v)) _cfg.Theme = v; break;
                    case "WindowGlass":
                        bool windowGlass;
                        if (bool.TryParse(v, out windowGlass)) _cfg.WindowGlass = windowGlass;
                        break;
                    case "QemuPath": _cfg.QemuPath = v; break;
                    case "Mode": _cfg.Mode = v; break;
                    case "VmName": _cfg.VmName = v; break;
                    case "MacOS": _cfg.MacOS = v; break;
                    case "InstallSource": _cfg.InstallSource = v; break;
                    case "LocalImagePath": _cfg.LocalImagePath = v; break;
                    case "DiskImportMode": _cfg.DiskImportMode = v; break;
                    case "OfflineDisableNet": bool.TryParse(v, out _cfg.OfflineDisableNet); break;
                    case "GpuName": _cfg.GpuName = v; break;
                    case "GpuAdapterKey": _cfg.GpuAdapterKey = v; break;
                    case "UseBasicGraphics": bool.TryParse(v, out _cfg.UseBasicGraphics); break;
                    case "Cores": int.TryParse(v, out _cfg.Cores); break;
                    case "RamGB": int.TryParse(v, out _cfg.RamGB); break;
                    case "DiskGB": int.TryParse(v, out _cfg.DiskGB); break;
                    case "Resolution":
                        string resolution;
                        if (TryReadResolution(v, out resolution)) _cfg.Resolution = resolution;
                        break;
                    case "Displays": int.TryParse(v, out _cfg.Displays); _cfg.Displays = 1; break; // multi-monitor hidden in this build
                    case "Borderless": bool.TryParse(v, out _cfg.Borderless); break;
                    case "ActivePreset": _cfg.ActivePreset = v; break;
                    case "BootArgs": _cfg.BootArgs = v; break;
                    case "PinPCores": bool.TryParse(v, out _cfg.PinPCores); break;
                    case "DisableSip": bool.TryParse(v, out _cfg.DisableSip); break;
                    case "PassRealSmbiosRam": bool.TryParse(v, out _cfg.PassRealSmbiosRam); break;
                    case "PassRealCpuName": bool.TryParse(v, out _cfg.PassRealCpuName); break;
                    case "PcMouseMode": bool.TryParse(v, out _cfg.PcMouseMode); break;
                    case "GrabKeyboard":
                        bool capture;
                        if (bool.TryParse(v, out capture)) _cfg.GrabKeyboard = capture;
                        break;
                    case "BlockAutoUpdate": bool.TryParse(v, out _cfg.BlockAutoUpdate); break;
                }
            }
        }

        private void RunStreamingCommand(string fileName, string arguments, string titleVi, string titleEn)
        {
            SaveConfig();
            AppendLog("\n>>> [" + titleVi + "] " + fileName + " " + arguments + "\n",
                      "\n>>> [" + titleEn + "] " + fileName + " " + arguments + "\n", MacTheme.Blue);

            // Track progress bar for non-VM-start tasks (VM start is tracked by live QEMU telemetry)
            bool trackBar = !arguments.TrimStart().StartsWith("start ", StringComparison.OrdinalIgnoreCase);
            if (trackBar)
            {
                _taskTitleVi = titleVi;
                _taskTitleEn = titleEn;
                _taskStepDetail = "";
                _taskSizeDetail = "";
                _taskPct = -1;
                _taskStartUtc = DateTime.UtcNow;
                _taskRunning = true;
                try { if (IsHandleCreated && !IsDisposed) BeginInvoke(new Action(RenderTaskProgressBar)); } catch { }
            }

            Task.Run(() =>
            {
                int exitCode = -1;
                try
                {
                    var psi = new ProcessStartInfo
                    {
                        FileName = fileName,
                        Arguments = arguments,
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        CreateNoWindow = true,
                        StandardOutputEncoding = Encoding.UTF8,
                        StandardErrorEncoding = Encoding.UTF8
                    };
                    string cargoBin = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), @".cargo\bin");
                    string msysBin = @"C:\msys64\clang64\bin";
                    psi.EnvironmentVariables["PATH"] = cargoBin + ";" + msysBin + ";" + Environment.GetEnvironmentVariable("PATH");
                    psi.EnvironmentVariables["HOME"] = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                    psi.EnvironmentVariables["MACVM_LANG"] = IsEn ? "en" : "vi";
                    if (string.Equals(fileName, _reimsCtl, StringComparison.OrdinalIgnoreCase))
                        ConfigureReimsEngine(psi);

                    var cpuWarnings = new HashSet<string>(StringComparer.Ordinal);
                    using (var p = new Process { StartInfo = psi })
                    {
                        p.OutputDataReceived += (s, e) =>
                        {
                            if (e.Data != null)
                            {
                                AppendExternalLine(e.Data);
                                if (trackBar) UpdateProgressFromOutputLine(e.Data);
                            }
                        };
                        p.ErrorDataReceived += (s, e) =>
                        {
                            if (e.Data != null)
                            {
                                if (!trackBar && e.Data.IndexOf("warning: host doesn't support requested feature:", StringComparison.Ordinal) >= 0
                                    && !cpuWarnings.Add(e.Data)) return;
                                bool missingRom = e.Data.IndexOf("failed to find romfile", StringComparison.OrdinalIgnoreCase) >= 0;
                                AppendExternalLine(e.Data, missingRom ? MacTheme.Red : MacTheme.Amber);
                                if (missingRom)
                                    AppendLog("QEMU không tìm thấy firmware. Dùng bộ cài MacNest VM để sửa QEMU hoặc chọn lại thư mục QEMU đầy đủ.\n",
                                        "QEMU could not find its firmware. Repair QEMU with MacNest VM Setup or select a complete QEMU installation.\n", MacTheme.Red);
                                if (trackBar) UpdateProgressFromOutputLine(e.Data);
                            }
                        };
                        p.Start();
                        p.BeginOutputReadLine();
                        p.BeginErrorReadLine();
                        p.WaitForExit();
                        exitCode = p.ExitCode;
                        if (exitCode == 0 && fileName == _reimsCtl && arguments.StartsWith("eject ", StringComparison.Ordinal))
                        {
                            exitCode = -1;
                            RunReimsSync("set " + arguments.Substring(6) + " --network true --disk-controller nvme");
                            exitCode = 0;
                        }
                        AppendLog(">>> [" + titleVi + "] Hoàn tất (Exit code: " + p.ExitCode + ")\n",
                                  ">>> [" + titleEn + "] Finished (Exit code: " + p.ExitCode + ")\n",
                            exitCode == 0 ? MacTheme.Green : MacTheme.Red);
                        _hasReims = File.Exists(_reimsCtl);
                    }
                }
                catch (Exception ex)
                {
                    AppendLog("[Lỗi thực thi] " + ex.Message + "\n", "[Exec Error] " + ex.Message + "\n", MacTheme.Red);
                }
                finally
                {
                    if (trackBar || exitCode != 0)
                    {
                        _lastTaskExitCode = exitCode;
                        _hasCompletedTask = true;
                        _taskRunning = false;
                    }
                    else
                    {
                        _lastTaskExitCode = 0;
                    }
                    try
                    {
                        if (IsHandleCreated && !IsDisposed)
                        {
                            BeginInvoke(new Action(() =>
                            {
                                if (!trackBar)
                                {
                                    _startingVm = false;
                                    _btnStart.Enabled = true;
                                }
                                if (arguments == "doctor" || (exitCode == 0 && arguments.EndsWith("native-install", StringComparison.Ordinal))) ScanSystemAsync();
                                RefreshStatusPills();
                                RefreshProgressStripIdle();
                            }));
                        }
                    }
                    catch { }
                }
            });
        }

        private void EnableWhpx()
        {
            AppendLog("\n>>> Đang yêu cầu quyền Administrator để bật Windows Hypervisor Platform (WHPX)...\n",
                      "\n>>> Requesting Administrator privileges to enable Windows Hypervisor Platform (WHPX)...\n", MacTheme.Blue);
            Task.Run(() =>
            {
                try
                {
                    var psi = new ProcessStartInfo
                    {
                        FileName = "powershell.exe",
                        Arguments = "-NoProfile -Command \"Enable-WindowsOptionalFeature -Online -FeatureName HypervisorPlatform -All -NoRestart\"",
                        Verb = "RunAs",
                        UseShellExecute = true
                    };
                    var p = Process.Start(psi);
                    if (p != null)
                    {
                        p.WaitForExit();
                        if (p.ExitCode == 0)
                        {
                            _whpxState = 1;
                            try { BeginInvoke(new Action(RefreshStatusPills)); } catch { }
                            AppendLog("[OK] Đã bật WHPX! Hãy khởi động lại Windows 1 lần trước khi chạy macOS.\n",
                                      "[OK] WHPX enabled! Please reboot Windows once before launching macOS.\n", MacTheme.Green);
                        }
                        else
                            AppendLog("[Cảnh báo] Mã thoát " + p.ExitCode + "\n",
                                      "[Warning] Exit code " + p.ExitCode + "\n", MacTheme.Amber);
                    }
                }
                catch (Exception ex) { AppendLog("[Lỗi UAC] " + ex.Message + "\n", "[UAC Error] " + ex.Message + "\n", MacTheme.Red); }
            });
        }

        private void InstallReimsEngine()
        {
            SaveConfig();
            string qemuExe = SelectedQemuPath();
            if (File.Exists(_reimsCtl) && File.Exists(qemuExe))
            {
                _hasReims = true;
                RefreshStatusPills();
                AppendLog("\nQEMU: " + qemuExe + "\n", MacTheme.Teal);
                Task.Run(() =>
                {
                    try
                    {
                        string expectedHash = "";
                        string manifestPath = Path.Combine(_appDir, "engine-manifest.txt");
                        if (File.Exists(manifestPath))
                        {
                            foreach (var ln in File.ReadAllLines(manifestPath))
                            {
                                if (ln.StartsWith("QEMU_SHA256=")) expectedHash = ln.Substring("QEMU_SHA256=".Length).Trim();
                            }
                        }
                        string actualHash = "";
                        using (var sha = System.Security.Cryptography.SHA256.Create())
                        using (var fs = File.OpenRead(qemuExe))
                            actualHash = BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "");

                        if (string.IsNullOrEmpty(expectedHash))
                        {
                            AppendLog("\nĐã tìm thấy QEMU. Gói hiện tại thiếu mã SHA-256 để xác minh engine.\n",
                                "\nQEMU was found. The package has no SHA-256 to verify the engine.\n", MacTheme.Amber);
                        }
                        else if (string.Equals(expectedHash, actualHash, StringComparison.OrdinalIgnoreCase))
                        {
                            AppendLog(
                                "\n[✓ Engine Đã Sẵn Sàng] QEMU khớp SHA-256 của gói đã cài.\n" +
                                "  ↳ Không cần cài MSYS2 hay tải lại từ GitHub. Bạn bấm tiếp nút '3. Tạo VM'!\n",
                                "\n[✓ Engine Ready] QEMU matches the installed package's SHA-256.\n" +
                                "  ↳ No MSYS2 or GitHub rebuild needed. Proceed directly to '3. Create VM'!\n", MacTheme.Green);
                        }
                        else
                        {
                            AppendLog(
                                "\n[Cảnh báo Engine] Đã có QEMU nhưng mã kiểm tra khác bản engine đi kèm. Hãy chạy lại 'MacNest-VM-Setup.exe' để khôi phục bản vá chuẩn.\n",
                                "\n[Engine Warning] QEMU exists but checksum differs from the bundled engine. Re-run 'MacNest-VM-Setup.exe' to restore the patched engine.\n", MacTheme.Amber);
                        }
                    }
                    catch (Exception ex)
                    {
                        AppendLog("[Kiểm tra Engine] " + ex.Message + "\n", MacTheme.Amber);
                    }
                });
                return;
            }

            string localBundle = Path.Combine(_appDir, "engine-bundle");
            if (File.Exists(Path.Combine(localBundle, "reims-ctl.exe")))
            {
                string cmd = "-NoProfile -ExecutionPolicy Bypass -File \"" + Path.Combine(_appDir, "macvm.ps1") + "\" native-install";
                RunStreamingCommand("powershell.exe", cmd, "Cài đặt Reims-vGPU & QEMU (Bản vá offline)", "Install Reims-vGPU & QEMU (Offline Patch)");
                return;
            }

            AppendLog(
                "\n[Thiếu Engine] Không tìm thấy file engine đã vá trong hệ thống.\n" +
                "  ↳ Hãy chạy lại bộ cài 'MacNest-VM-Setup.exe' để cài offline đầy đủ các bản vá (không cần MSYS2/build).\n",
                "\n[Missing Engine] Patched engine files were not found.\n" +
                "  ↳ Please re-run 'MacNest-VM-Setup.exe' to restore the offline patched engine.\n", MacTheme.Red);
        }

        private void RunDoctorCheck()
        {
            SaveConfig();
            if (!File.Exists(_reimsCtl))
            {
                AppendLog("Cài Reims Engine để kiểm tra WHPX và driver Vulkan.\n",
                    "Install the Reims engine to check WHPX and the Vulkan driver.\n", MacTheme.Amber);
                return;
            }
            RunStreamingCommand(_reimsCtl, "doctor", "Kiểm tra WHPX và Vulkan", "Check WHPX and Vulkan");
        }

        private void CreateVm()
        {
            if (!ValidateResolution()) return;
            SaveConfig();
            if (!File.Exists(_reimsCtl))
            {
                AppendLog("[Chưa cài Engine] Bấm nút '2. Cài engine' trên thanh ngang trên cùng trước.\n",
                          "[Missing Engine] Click '2. Install engine' on the top setup bar first.\n", MacTheme.Red);
                return;
            }
            if (_taskRunning || _preparingStart || _startingVm)
            {
                AppendLog("[Đang bận] Vui lòng đợi tác vụ hiện tại hoàn tất trước khi tạo VM mới.\n",
                          "[Busy] Please wait for the current task to finish before creating a VM.\n", MacTheme.Amber);
                return;
            }

            if (!ShowCreateVmDialog()) return;

            // Sync chosen values back to Advanced page controls
            _updatingControls = true;
            try
            {
                if (_cbMacOS != null)
                    _cbMacOS.SelectedIndex = MacOsIndex(_cfg.MacOS);
                if (_cbInstallSource != null)
                    _cbInstallSource.SelectedIndex = SourceIndexFromCode(_cfg.InstallSource);
                _cbGraphics.SelectedIndex = _cfg.UseBasicGraphics ? 1 : 0;
                if (_stpDisk != null)
                    _stpDisk.Value = Math.Max(_stpDisk.Minimum, Math.Min(_stpDisk.Maximum, _cfg.DiskGB));
                _txtLocalImage.Text = _cfg.LocalImagePath;
                UpdateLocalSourceControls();
            }
            finally { _updatingControls = false; }
            SaveConfig();

            string args;
            string titleVi, titleEn;
            if (_cfg.InstallSource == "existing_disk")
            {
                string mode = (_cfg.DiskImportMode == "in-place") ? "in-place" : "copy";
                args = string.Format("create {0} --disk \"{1}\" --disk-mode {2} --cpus {3} --memory {4}G --resolution {5}",
                    _cfg.VmName, _cfg.LocalImagePath, mode, _cfg.Cores, _cfg.RamGB, _cfg.Resolution);
                titleVi = "Nhập ổ đĩa macOS có sẵn";
                titleEn = "Import Pre-installed macOS Disk";
            }
            else if (_cfg.InstallSource == "local_installer")
            {
                args = string.Format("create {0} --installer \"{1}\" --cpus {2} --memory {3}G --disk-size {4}G --resolution {5}",
                    _cfg.VmName, _cfg.LocalImagePath, _cfg.Cores, _cfg.RamGB, _cfg.DiskGB, _cfg.Resolution);
                if (_cfg.OfflineDisableNet) args += " --network false";
                titleVi = "Tạo VM từ file cài macOS có sẵn";
                titleEn = "Create VM from Local macOS Installer";
            }
            else if (_cfg.InstallSource == "offline")
            {
                args = string.Format("create {0} --macos {1} --offline --cpus {2} --memory {3}G --disk-size {4}G --resolution {5}",
                    _cfg.VmName, _cfg.MacOS, _cfg.Cores, _cfg.RamGB, _cfg.DiskGB, _cfg.Resolution);
                if (_cfg.OfflineDisableNet) args += " --network false";
                titleVi = "Tạo VM & Tải bộ cài Full Offline";
                titleEn = "Create VM & Download Full Offline Installer";
            }
            else
            {
                args = string.Format("create {0} --macos {1} --cpus {2} --memory {3}G --disk-size {4}G --resolution {5}",
                    _cfg.VmName, _cfg.MacOS, _cfg.Cores, _cfg.RamGB, _cfg.DiskGB, _cfg.Resolution);
                titleVi = "Tạo VM + Tải macOS Recovery";
                titleEn = "Create VM & Download macOS Recovery";
            }

            args += _cfg.UseBasicGraphics ? " --graphics vmware-svga" : " --graphics reims-vgpu";
            if (!_cfg.UseBasicGraphics && _cfg.GpuName.Length > 0) args += " --gpu \"" + GpuArgument() + "\"";
            RunStreamingCommand(_reimsCtl, args, titleVi, titleEn);
        }

        private bool ShowCreateVmDialog()
        {
            using (var dlg = new Form())
            {
                dlg.Text = Tr("Tạo Máy Ảo macOS — Chọn nguồn cài đặt", "Create macOS VM — Choose Install Source");
                dlg.AutoScaleMode = AutoScaleMode.None;
                dlg.Load += delegate
                {
                    using (var graphics = dlg.CreateGraphics())
                    {
                        float dpiScale = graphics.DpiX / 96f;
                        if (dpiScale > 1.01f) dlg.Scale(new SizeF(dpiScale, dpiScale));
                    }
                    Rectangle workArea = Screen.FromControl(dlg).WorkingArea;
                    dlg.Size = new Size(Math.Min(dlg.Width, workArea.Width), Math.Min(dlg.Height, workArea.Height));
                };
                dlg.AutoScroll = true;
                dlg.ClientSize = new Size(628, 580);
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.BackColor = MacTheme.Canvas;
                dlg.ForeColor = MacTheme.TextPrimary;
                dlg.Font = new Font("Segoe UI", 9f);
                dlg.HandleCreated += delegate { MacTheme.ApplyDarkTitleBar(dlg.Handle); };

                var card = new MacCard { Location = new Point(16, 14), Size = new Size(596, 504) };

                var lblHdr = new Label
                {
                    Location = new Point(16, 12),
                    Size = new Size(564, 22),
                    Font = new Font("Segoe UI Semibold", 10f, FontStyle.Bold),
                    ForeColor = MacTheme.TextPrimary,
                    Text = Tr("Chọn cách cài macOS (tải trực tiếp hoặc dùng file có sẵn trên máy)",
                              "Choose how to install macOS (download or use a local file)")
                };
                card.Controls.Add(lblHdr);

                var radOnline = new MacDarkRadio
                {
                    Location = new Point(16, 40),
                    Size = new Size(564, 42),
                    Text = Tr("1. Tải Recovery Online từ Apple (~1 GB · mặc định)",
                              "1. Download Online Recovery from Apple (~1 GB · Default)"),
                    SubText = Tr("Nhanh ở bước tạo VM; lúc boot vào macOS Recovery sẽ tải ~14 GB từ server Apple.",
                                 "Fast VM creation; macOS Recovery downloads ~14 GB during installation."),
                    Checked = (_cfg.InstallSource == "online" || string.IsNullOrEmpty(_cfg.InstallSource))
                };
                var radOffline = new MacDarkRadio
                {
                    Location = new Point(16, 88),
                    Size = new Size(564, 42),
                    Text = Tr("2. Tải Full Offline Installer trên Windows (13–20 GB · có Resume)",
                              "2. Download Full Offline Installer on Windows (13–20 GB · Resumable)"),
                    SubText = Tr("Tải trọn bộ ngoài Windows (đứt mạng tải tiếp), lưu cache để chép sang máy khác cài nhanh.",
                                 "Resumable download on Windows; cached locally so you can reuse or copy to other PCs."),
                    Checked = (_cfg.InstallSource == "offline")
                };
                var radLocal = new MacDarkRadio
                {
                    Location = new Point(16, 136),
                    Size = new Size(564, 42),
                    Text = Tr("3. Dùng file bộ cài macOS có sẵn trên máy (.dmg / .img / .iso)",
                              "3. Use a local macOS installer image (.dmg / .img / .iso)"),
                    SubText = Tr("Không cần tải lại! Nhận bộ cài Offline (.img/.dmg zlib) hoặc BaseSystem.dmg tải sẵn.",
                                 "Skip downloading! Accepts offline installers (.img/.dmg zlib) or BaseSystem.dmg."),
                    Checked = (_cfg.InstallSource == "local_installer")
                };
                var radDisk = new MacDarkRadio
                {
                    Location = new Point(16, 184),
                    Size = new Size(564, 42),
                    Text = Tr("4. Nhập ổ cứng macOS đã cài sẵn (.qcow2 / .img — vào thẳng Desktop)",
                              "4. Import a pre-installed macOS disk (.qcow2 / .img — instant boot)"),
                    SubText = Tr("Bỏ qua toàn bộ bước cài macOS! Tự sinh OpenCore & cấu hình mới trong 1 phút.",
                                 "Skip macOS setup completely! Generates fresh OpenCore & SMBIOS in under a minute."),
                    Checked = (_cfg.InstallSource == "existing_disk")
                };
                card.Controls.AddRange(new Control[] { radOnline, radOffline, radLocal, radDisk });

                // File path picker row
                var lblPath = new Label
                {
                    Location = new Point(16, 236),
                    Size = new Size(564, 18),
                    Font = new Font("Segoe UI Semibold", 8.25f, FontStyle.Bold),
                    ForeColor = MacTheme.TextSecondary,
                    UseMnemonic = false
                };
                var txtPath = MakeTextBox(16, 256, 462, _cfg.LocalImagePath ?? "");
                var btnBrowse = new MacButton
                {
                    Location = new Point(486, 256),
                    Size = new Size(94, 25),
                    Radius = 6,
                    FillColor = MacTheme.Blue,
                    ForeColor = Color.White,
                    Font = new Font("Segoe UI Semibold", 8.25f, FontStyle.Bold),
                    Text = Tr("Chọn file...", "Browse...")
                };
                card.Controls.AddRange(new Control[] { lblPath, txtPath, btnBrowse });

                // Options row: macOS Release + Disk Size + VM Name
                var lblRel = new Label { Location = new Point(16, 294), Size = new Size(120, 18), ForeColor = MacTheme.TextSecondary, Font = new Font("Segoe UI", 8.25f), Text = Tr("Phiên bản macOS", "macOS Release") };
                var cbRel = MakeCombo(16, 314, 256, MacOsNames, MacOsIndex(_cfg.MacOS));
                var cbGraphics = MakeCombo(16, 361, 564, GraphicsChoices(), _cfg.UseBasicGraphics ? 1 : 0);

                var lblDiskSz = new Label { Location = new Point(284, 294), Size = new Size(140, 18), ForeColor = MacTheme.TextSecondary, Font = new Font("Segoe UI", 8.25f), Text = Tr("Ổ cứng ảo mới", "New Disk Size") };
                var stpSz = new MacStepper { Location = new Point(284, 313), Size = new Size(144, 26), Minimum = 64, Maximum = 2048, Value = _cfg.DiskGB, Increment = 32, Suffix = "GB" };

                var lblName = new Label { Location = new Point(440, 294), Size = new Size(140, 18), ForeColor = MacTheme.TextSecondary, Font = new Font("Segoe UI", 8.25f), Text = Tr("Tên máy ảo (VM)", "VM Name") };
                var txtName = MakeTextBox(440, 314, 140, _cfg.VmName);

                var cbDiskMode = MakeCombo(284, 314, 144, new[] {
                    Tr("copy — Sao chép an toàn", "copy — Safe copy"),
                    Tr("in-place — Dùng trực tiếp", "in-place — Use in place")
                }, _cfg.DiskImportMode == "in-place" ? 1 : 0);
                cbDiskMode.Visible = false;

                card.Controls.AddRange(new Control[] { lblRel, cbRel, lblDiskSz, stpSz, cbDiskMode, lblName, txtName });

                // Offline disable-network checkbox + Cache folder shortcut
                var chkOfflineNet = new MacDarkCheck
                {
                    Location = new Point(16, 402),
                    Size = new Size(448, 22),
                    Checked = _cfg.OfflineDisableNet,
                    Text = Tr("Tắt mạng VM lúc cài bộ cài Offline (tự bật lại mạng sau khi Eject)",
                              "Disable VM network during offline install (auto re-enabled after Eject)")
                };
                var btnCache = new MacButton
                {
                    Location = new Point(472, 400),
                    Size = new Size(108, 25),
                    Radius = 6,
                    FillColor = MacTheme.NeutralBtn,
                    BorderColor = MacTheme.NeutralBorder,
                    Font = new Font("Segoe UI Semibold", 7.8f, FontStyle.Bold),
                    Text = Tr("Thư mục cache", "Cache Folder")
                };
                btnCache.Click += (s, e) =>
                {
                    string cacheDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), @".local\share\reims-ctl\installers");
                    try { Directory.CreateDirectory(cacheDir); Process.Start("explorer.exe", cacheDir); } catch { }
                };

                // Existing VM warning / recreate checkbox
                var lblWarn = new Label
                {
                    Location = new Point(16, 434),
                    Size = new Size(536, 32),
                    ForeColor = MacTheme.Amber,
                    Font = new Font("Segoe UI", 8f),
                    UseMnemonic = false
                };
                var chkReplace = new MacDarkCheck
                {
                    Location = new Point(16, 470),
                    Size = new Size(536, 22),
                    Checked = false,
                    Visible = false,
                    Text = Tr("Xóa VM cũ cùng tên trước khi tạo lại (cẩn thận: xóa sạch ổ đĩa VM cũ!)",
                              "Delete existing VM with the same name first (warning: erases old VM disk!)")
                };

                card.Controls.AddRange(new Control[] { chkOfflineNet, btnCache, lblWarn, chkReplace });

                Action refreshDialogState = () =>
                {
                    bool isOnline = radOnline.Checked;
                    bool isOffline = radOffline.Checked;
                    bool isLocal = radLocal.Checked;
                    bool isDisk = radDisk.Checked;

                    bool needFile = isLocal || isDisk;
                    txtPath.Enabled = needFile;
                    btnBrowse.Enabled = needFile;
                    btnBrowse.FillColor = needFile ? MacTheme.Blue : MacTheme.NeutralBtn;
                    btnBrowse.ForeColor = needFile ? Color.White : MacTheme.TextMuted;
                    btnBrowse.Invalidate();

                    lblPath.Text = isDisk
                        ? Tr("Đường dẫn file ổ cứng macOS đã cài sẵn (.qcow2 / .img):", "Path to pre-installed macOS disk (.qcow2 / .img):")
                        : (isLocal
                            ? Tr("Đường dẫn file bộ cài macOS có sẵn (.dmg zlib / .img / .iso):", "Path to local macOS installer (.dmg zlib / .img / .iso):")
                            : Tr("Đường dẫn file (chỉ dùng khi chọn mục 3 hoặc 4 — tải mới sẽ lưu ở Thư mục cache):",
                                 "Local file path (used for options 3 or 4 — downloads are saved in Cache Folder):"));

                    cbRel.Enabled = isOnline || isOffline;
                    stpSz.Visible = !isDisk;
                    cbDiskMode.Visible = isDisk;
                    lblDiskSz.Text = isDisk ? Tr("Chế độ nhập ổ", "Disk Import Mode") : Tr("Ổ cứng ảo mới", "New Disk Size");

                    chkOfflineNet.Enabled = isOffline || isLocal;
                    chkOfflineNet.Invalidate();

                    string vmName = txtName.Text.Trim();
                    string vmDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), @".local\share\reims-ctl\vms\" + vmName);
                    bool exists = Regex.IsMatch(vmName, @"^[A-Za-z0-9][A-Za-z0-9._-]{0,63}\z") && (File.Exists(Path.Combine(vmDir, "vm.toml")) || File.Exists(Path.Combine(vmDir, "disk.qcow2")));
                    chkReplace.Visible = exists;
                    if (exists)
                    {
                        lblWarn.ForeColor = MacTheme.Amber;
                        lblWarn.Text = Tr(
                            string.Format("⚠ Đã có sẵn VM tên '{0}'. Bạn có thể đổi sang tên khác (vd: macos-vm2) hoặc tích xóa VM cũ ở dưới.", vmName),
                            string.Format("⚠ A VM named '{0}' already exists. Rename it (e.g. macos-vm2) or check delete below.", vmName));
                    }
                    else
                    {
                        lblWarn.ForeColor = MacTheme.TextSecondary;
                        lblWarn.Text = Tr(
                            "Mẹo: Tiến độ tải / chuyển đổi DMG / sao chép ổ đĩa sẽ hiện trực tiếp trên thanh ProgressBar ở góc phải.",
                            "Tip: Download, DMG conversion, and disk copy progress (%) will appear live on the ProgressBar on the right.");
                    }
                };

                radOnline.CheckedChanged += (s, e) => refreshDialogState();
                radOffline.CheckedChanged += (s, e) => refreshDialogState();
                radLocal.CheckedChanged += (s, e) => refreshDialogState();
                radDisk.CheckedChanged += (s, e) => refreshDialogState();
                txtName.TextChanged += (s, e) => refreshDialogState();

                btnBrowse.Click += (s, e) =>
                {
                    string picked = PickMacOsFile(radDisk.Checked);
                    if (!string.IsNullOrEmpty(picked))
                    {
                        txtPath.Text = picked;
                        if (radLocal.Checked)
                        {
                            try
                            {
                                long len = new FileInfo(picked).Length;
                                // Auto-enable offline no-network mode if file > 4 GB (full offline installer), else keep network ON for BaseSystem.dmg
                                chkOfflineNet.Checked = (len > 4L * 1073741824L);
                            }
                            catch { }
                        }
                    }
                };

                var btnCancel = new MacButton
                {
                    Location = new Point(388, 530),
                    Size = new Size(104, 34),
                    Radius = 8,
                    FillColor = MacTheme.NeutralBtn,
                    BorderColor = MacTheme.NeutralBorder,
                    Text = Tr("Hủy", "Cancel")
                };
                btnCancel.Click += (s, e) => { dlg.DialogResult = DialogResult.Cancel; dlg.Close(); };

                var btnGo = new MacButton
                {
                    Location = new Point(500, 530),
                    Size = new Size(112, 34),
                    Radius = 8,
                    FillColor = MacTheme.Blue,
                    ForeColor = Color.White,
                    Font = new Font("Segoe UI Semibold", 9f, FontStyle.Bold),
                    Text = Tr("Bắt đầu tạo", "Create VM")
                };
                btnGo.Click += (s, e) =>
                {
                    string vmName = txtName.Text.Trim();
                    if (!Regex.IsMatch(vmName, @"^[A-Za-z0-9][A-Za-z0-9._-]{0,63}\z") || vmName.EndsWith("."))
                    {
                        MessageBox.Show(dlg,
                            Tr("Tên VM phải có tối đa 64 ký tự chữ, số, dấu chấm, gạch ngang hoặc gạch dưới (ví dụ macos-vm).",
                               "Use up to 64 letters, digits, dots, hyphens or underscores (e.g. macos-vm)."),
                            "MacNest VM", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    if (radLocal.Checked || radDisk.Checked)
                    {
                        string p = txtPath.Text.Trim();
                        if (string.IsNullOrEmpty(p) || !File.Exists(p))
                        {
                            MessageBox.Show(dlg,
                                Tr("Vui lòng chọn đường dẫn file macOS hợp lệ đang tồn tại trên máy!",
                                   "Please select an existing macOS image or disk file!"),
                                "MacNest VM", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }
                        _cfg.LocalImagePath = p;
                    }

                    string vmDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), @".local\share\reims-ctl\vms\" + vmName);
                    bool exists = File.Exists(Path.Combine(vmDir, "vm.toml")) || File.Exists(Path.Combine(vmDir, "disk.qcow2"));
                    if (exists)
                    {
                        if (!chkReplace.Checked)
                        {
                            MessageBox.Show(dlg,
                                Tr("VM tên '" + vmName + "' đã tồn tại. Hãy đổi tên khác hoặc tích ô 'Xóa VM cũ cùng tên' trước khi tiếp tục.",
                                   "VM '" + vmName + "' already exists. Rename it or check 'Delete existing VM' first."),
                                "MacNest VM", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }
                        var cf = MessageBox.Show(dlg,
                            Tr("Xác nhận XÓA SẠCH VM cũ '" + vmName + "' (gồm toàn bộ dữ liệu trên disk.qcow2) để tạo mới?",
                               "Confirm PERMANENTLY DELETING old VM '" + vmName + "' (including all data on disk.qcow2)?"),
                            Tr("Xác nhận xóa VM cũ", "Confirm Delete Old VM"),
                            MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                        if (cf != DialogResult.Yes) return;
                        try { RunReimsSync("delete " + vmName + " --yes"); }
                        catch (Exception ex)
                        {
                            MessageBox.Show(dlg, ex.Message, "Reims", MessageBoxButtons.OK, MessageBoxIcon.Error);
                            return;
                        }
                    }

                    _cfg.VmName = vmName;
                    _cfg.MacOS = MacOsIds[Math.Max(0, cbRel.SelectedIndex)];
                    _cfg.UseBasicGraphics = cbGraphics.SelectedIndex == 1;
                    _cfg.DiskGB = stpSz.Value;
                    _cfg.InstallSource = radOffline.Checked ? "offline"
                        : (radLocal.Checked ? "local_installer"
                        : (radDisk.Checked ? "existing_disk" : "online"));
                    _cfg.DiskImportMode = (cbDiskMode.SelectedIndex == 1) ? "in-place" : "copy";
                    _cfg.OfflineDisableNet = chkOfflineNet.Checked;

                    dlg.DialogResult = DialogResult.OK;
                    dlg.Close();
                };

                card.Controls.Add(new Label { Location = new Point(16, 342), AutoSize = true,
                    Text = Tr("Chế độ đồ họa", "Graphics mode"), ForeColor = MacTheme.TextSecondary });
                card.Controls.Add(cbGraphics);
                dlg.Controls.AddRange(new Control[] { card, btnCancel, btnGo });
                refreshDialogState();
                dlg.Load += delegate
                {
                    var work = Screen.FromControl(this).WorkingArea;
                    dlg.Size = new Size(Math.Min(dlg.Width, work.Width), Math.Min(dlg.Height, work.Height));
                };
                return dlg.ShowDialog(this) == DialogResult.OK;
            }
        }

        private void StartVm()
        {
            if (_preparingStart || _startingVm || _taskRunning || !ValidateResolution()) return;
            SaveConfig();
            if (!File.Exists(_reimsCtl))
            {
                AppendLog("[Chưa cài Engine] Bấm nút '2. Cài engine' trên thanh ngang trên cùng trước.\n",
                          "[Missing Engine] Click '2. Install engine' on the top setup bar first.\n", MacTheme.Red);
                return;
            }

            if (_host != null && (_cfg.RamGB >= _host.MaxSafeRamGB || _cfg.Cores >= _host.MaxSafeCores))
            {
                AppendBigRedWarning(
                    string.Format("⚠ CẢNH BÁO TÀI NGUYÊN: Máy ảo sắp chạy với {0} vCPU và {1} GB RAM (chỉ chừa {2} GB RAM cho Windows). Hãy đóng bớt ứng dụng nặng trên Windows và chỉ tập trung dùng macOS!",
                        _cfg.Cores, _cfg.RamGB, Math.Max(0, _host.TotalRamGB - _cfg.RamGB)),
                    string.Format("⚠ RESOURCE WARNING: Starting VM with {0} vCPU and {1} GB RAM (leaving only {2} GB for Windows). Close heavy Windows apps and focus on macOS!",
                        _cfg.Cores, _cfg.RamGB, Math.Max(0, _host.TotalRamGB - _cfg.RamGB)));
            }

            string vmName = _cfg.VmName;
            int cores = _cfg.Cores, ram = _cfg.RamGB;
            string resolution = _cfg.Resolution;
            string gpuName = _cfg.GpuName, gpuKey = _cfg.GpuAdapterKey;
            bool borderless = _cfg.Borderless, captureInput = _cfg.GrabKeyboard;
            _preparingStart = true;
            _btnStart.Enabled = false;
            _btnStep3Create.Enabled = false;
            Task.Run(() =>
            {
                try
                {
                    AppendLog(
                        string.Format("\n>>> Áp dụng cấu hình cho '{0}': {1} vCPU, {2} GB RAM, {3} màn hình ({4}, Full={5}), GPU={6}\n",
                            _cfg.VmName, _cfg.Cores, _cfg.RamGB, _cfg.Displays, _cfg.Resolution, _cfg.Borderless, _cfg.GpuName),
                        string.Format("\n>>> Applying config to '{0}': {1} vCPU, {2} GB RAM, {3} displays ({4}, Full={5}), GPU={6}\n",
                            _cfg.VmName, _cfg.Cores, _cfg.RamGB, _cfg.Displays, _cfg.Resolution, _cfg.Borderless, _cfg.GpuName), MacTheme.Blue);

                    string vmDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), @".local\share\reims-ctl\vms\" + vmName);
                    string vmToml = Path.Combine(vmDir, "vm.toml");
                    if (!File.Exists(vmToml)) throw new InvalidOperationException(Tr("Hãy tạo máy ảo trước khi khởi động.", "Create the VM before starting it."));
                    if (!IsQemuInstall(SelectedQemuPath()))
                        throw new InvalidOperationException(Tr("Thiếu QEMU hoặc qemu-img. Kiểm tra đường dẫn trong Cài đặt.",
                            "QEMU or qemu-img is missing. Check the path in Settings."));
                    var vmSettings = File.ReadAllText(vmToml);
                    bool basicGraphics = Regex.IsMatch(vmSettings, @"(?im)^\s*graphics\s*=.*vmware[-_]svga");
                    string args = string.Format("set {0} --cpus {1} --memory {2}G", vmName, cores, ram);
                    if (!basicGraphics)
                    {
                        var adapters = ScanReimsGpus();
                        if (adapters == null || adapters.Length == 0)
                            throw new InvalidOperationException(Tr("Không xác nhận được GPU Vulkan. Chạy Doctor để kiểm tra driver.",
                                "No Vulkan GPU could be confirmed. Run Doctor to check the driver."));
                        var selected = ResolveGpuChoice(adapters, gpuName, gpuKey);
                        if (gpuName.Length > 0 && selected == null)
                            throw new InvalidOperationException(Tr("GPU đã chọn không còn khớp. Kiểm tra driver và chọn lại GPU.",
                                "The selected GPU no longer resolves uniquely. Check the driver and select the GPU again."));
                        args += string.Format(" --resolution {0} --displays 1 --borderless {1} --gpu \"{2}\"", resolution,
                            borderless ? "true" : "false", selected == null ? "auto" : selected.Number);

                        bool dedicatedImages = NeedsDedicatedImages(selected, adapters);
                        string help = ReadReimsOutput("set --help");
                        string captureOption = CaptureOption(help, captureInput);
                        args += captureOption;
                        if (captureOption.Length == 0 && !captureInput)
                            AppendLog("Engine hiện tại không hỗ trợ tắt bắt bàn phím và chuột.\n",
                                "The current engine cannot disable keyboard and mouse capture.\n", MacTheme.Amber);
                        if (SupportsVmEnvironment(help))
                            args += " --env MACVM_RADEON_DEDICATED_IMAGES=" + (dedicatedImages ? "1" : "");
                        else if (dedicatedImages)
                            throw new InvalidOperationException(Tr("Engine này không hỗ trợ cấu hình bản vá Radeon. Cài lại bộ cài Radeon đã kiểm thử.",
                                "This engine cannot configure the Radeon fix. Install the verified Radeon package."));
                    }
                    RunReimsSync(args);
                    if (_cfg.PassRealCpuName && !basicGraphics && EnsureOpenCoreRealCpuKexts(false))
                        AppendLog("[OpenCore] Đã đồng bộ tên CPU.\n", "[OpenCore] CPU name synced.\n", MacTheme.Green);
                    AttachToolsDiskAndSmbios();
                    BeginInvoke(new Action(() =>
                    {
                        _preparingStart = false;
                        _startingVm = true;
                        _btnStep3Create.Enabled = true;
                        _vmPaused = false;
                        RunStreamingCommand(_reimsCtl, "start " + vmName, "Khởi chạy macOS", "Start macOS");
                        WatchAgentAfterStart();
                        Task.Delay(3000).ContinueWith(_ => ApplyPCorePinning());
                    }));
                }
                catch (Exception ex)
                {
                    if (IsHandleCreated && !IsDisposed) BeginInvoke(new Action(() =>
                    {
                        _preparingStart = false;
                        _btnStart.Enabled = true;
                        _btnStep3Create.Enabled = true;
                    }));
                    AppendLog("[Lỗi khởi chạy VM] " + ex.Message + "\n", "[Start VM Error] " + ex.Message + "\n", MacTheme.Red);
                }
            });
        }

        private static string InstalledQemuPath()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
                @".local\share\reims-ctl\qemu\current\bin\qemu-system-x86_64.exe");
        }

        private string SelectedQemuPath()
        {
            return string.IsNullOrEmpty(_cfg.QemuPath) ? InstalledQemuPath() : _cfg.QemuPath;
        }

        private static bool IsQemuInstall(string path)
        {
            return !string.IsNullOrWhiteSpace(path) && Path.IsPathRooted(path)
                && string.Equals(Path.GetFileName(path), "qemu-system-x86_64.exe", StringComparison.OrdinalIgnoreCase)
                && File.Exists(path) && File.Exists(Path.Combine(Path.GetDirectoryName(path), "qemu-img.exe"));
        }

        private void BrowseQemu()
        {
            using (var dialog = new OpenFileDialog
            {
                Title = Tr("Chọn QEMU x64 đã cài", "Choose an installed QEMU x64"),
                Filter = "QEMU x64 (qemu-system-x86_64.exe)|qemu-system-x86_64.exe",
                CheckFileExists = true,
                InitialDirectory = Path.GetDirectoryName(SelectedQemuPath())
            })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                if (!IsQemuInstall(dialog.FileName))
                {
                    MessageBox.Show(this, Tr("Chọn thư mục có cả qemu-system-x86_64.exe và qemu-img.exe.",
                        "Select a directory containing qemu-system-x86_64.exe and qemu-img.exe."),
                        "QEMU", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                SetQemuPath(dialog.FileName);
            }
        }

        private void SetQemuPath(string path)
        {
            _cfg.QemuPath = path;
            UpdateQemuPath();
            RefreshStatusPills();
            SaveConfig();
        }

        private void UpdateQemuPath()
        {
            _txtQemu.Text = SelectedQemuPath();
            _txtQemu.SelectionStart = 0;
            _btnRevealQemu.Enabled = File.Exists(_txtQemu.Text);
            _btnDefaultQemu.Enabled = !string.IsNullOrEmpty(_cfg.QemuPath);
            _txtQemu.AccessibleName = _lblQemu.Text;
            _displayTips.SetToolTip(_txtQemu, _txtQemu.Text);
            _displayTips.SetToolTip(_btnBrowseQemu, Tr("Dùng QEMU đi kèm Reims để bật Metal trong macOS.",
                "Use a Reims-enabled QEMU build for Metal in macOS."));
        }

        private void RevealQemu()
        {
            string path = SelectedQemuPath();
            if (!File.Exists(path)) return;
            Process.Start("explorer.exe", "/select,\"" + path + "\"");
        }

        private void ConfigureReimsEngine(ProcessStartInfo start)
        {
            string path = SelectedQemuPath();
            if (IsQemuInstall(path) || !string.IsNullOrEmpty(_cfg.QemuPath)) start.EnvironmentVariables["REIMS_CTL_QEMU"] = path;
        }

        private ProcessStartInfo ReimsCommand(string arguments)
        {
            var start = new ProcessStartInfo
            {
                FileName = _reimsCtl,
                Arguments = arguments,
                UseShellExecute = false,
                CreateNoWindow = true
            };
            ConfigureReimsEngine(start);
            return start;
        }

        private void RunReimsSync(string args)
        {
            var start = ReimsCommand(args);
            start.RedirectStandardError = true;
            using (var process = Process.Start(start))
            {
                var error = process.StandardError.ReadToEndAsync();
                if (!process.WaitForExit(30000))
                {
                    process.Kill();
                    throw new TimeoutException("Reims: " + args);
                }
                if (process.ExitCode != 0)
                    throw new InvalidOperationException("Reims: " + error.GetAwaiter().GetResult().Trim());
            }
        }

        private void StopVm()
        {
            SaveConfig();
            if (!File.Exists(_reimsCtl)) return;
            _vmPaused = false;
            RunStreamingCommand(_reimsCtl, "stop " + _cfg.VmName, "Dừng máy ảo macOS", "Stop macOS VM");
        }

        private void EjectInstaller()
        {
            SaveConfig();
            if (!File.Exists(_reimsCtl)) return;
            RunStreamingCommand(_reimsCtl, "eject " + _cfg.VmName, "Tháo đĩa cài đặt macOS & Bật lại mạng", "Eject macOS Installer & Enable Network");
        }

        private void ApplyPCorePinning()
        {
            if (!_tglPinPCores.Checked)
            {
                AppendLog("[P-Core Pinning] Đang tắt (QEMU dùng toàn bộ luồng CPU được cấp).\n",
                          "[P-Core Pinning] Disabled (QEMU schedules across all allocated host threads).\n", MacTheme.TextSecondary);
                return;
            }
            bool isHybrid = (_host != null && _host.ECores > 0 && _host.PCoreMask > 0);
            int totalThreads = Environment.ProcessorCount;
            ulong allMask = (totalThreads > 0 && totalThreads < 64)
                ? ((1UL << totalThreads) - 1UL)
                : 0x0FFFFFFFUL;
            bool usePCoreMask = isHybrid && (_cfg == null || _cfg.Cores <= _host.PThreads);
            ulong mask = usePCoreMask ? _host.PCoreMask : allMask;
            int count = 0;
            foreach (var proc in Process.GetProcesses())
            {
                try
                {
                    if (proc.ProcessName.IndexOf("qemu", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        if (usePCoreMask) proc.ProcessorAffinity = (IntPtr)(long)mask;
                        proc.PriorityClass = ProcessPriorityClass.High;
                        AppendLog(
                            usePCoreMask
                                ? string.Format("[CPU Tuning] Đã ghim PID {0} ({1}) vào P-Core (mask 0x{2:X}) + High Priority.\n", proc.Id, proc.ProcessName, mask)
                                : string.Format("[CPU Tuning] Đã đặt High Priority cho PID {0} ({1}).\n", proc.Id, proc.ProcessName),
                            usePCoreMask
                                ? string.Format("[CPU Tuning] Pinned PID {0} ({1}) to P-Cores (mask 0x{2:X}) + High Priority.\n", proc.Id, proc.ProcessName, mask)
                                : string.Format("[CPU Tuning] Set High Priority on PID {0} ({1}).\n", proc.Id, proc.ProcessName), MacTheme.Green);
                        count++;
                    }
                }
                catch { }
            }
            if (count == 0)
                AppendLog("[P-Core Pinning] Chưa có tiến trình QEMU nào đang chạy.\n",
                          "[P-Core Pinning] No running QEMU process found.\n", MacTheme.Amber);
        }

        private void OpenShareFolder()
        {
            try
            {
                Directory.CreateDirectory(_shareRoot);
                Process.Start("explorer.exe", _shareRoot);
                AppendLog("[MacVM Drop] Đã mở thư mục chung: " + _shareRoot + "\n",
                          "[MacVM Drop] Opened shared folder: " + _shareRoot + "\n", MacTheme.Blue);
            }
            catch (Exception ex) { AppendLog("[Lỗi thư mục] " + ex.Message + "\n", "[Folder Error] " + ex.Message + "\n", MacTheme.Red); }
        }

        // ===== Embedded MacVM Drop + WebDAV + ClipBridge + Tools Server =====
        private void StartDropServer()
        {
            Task.Run(() =>
            {
                try
                {
                    Directory.CreateDirectory(_shareRoot);
                    _dropListener = new HttpListener();
                    _dropListener.Prefixes.Add("http://127.0.0.1:" + _sharePort + "/");
                    _dropListener.Start();
                    AppendLog(string.Format("[MacVM Drop + ClipBridge] http://10.0.2.2:{0} <-> {1}\n", _sharePort, _shareRoot), MacTheme.Green);
                    while (_dropListener.IsListening)
                    {
                        var ctx = _dropListener.GetContext();
                        ThreadPool.QueueUserWorkItem(_ => HandleDropRequest(ctx));
                    }
                }
                catch (Exception ex)
                {
                    AppendLog("[MacVM Drop] Cổng " + _sharePort + " đang bận: " + ex.Message + "\n",
                              "[MacVM Drop] Port " + _sharePort + " busy: " + ex.Message + "\n", MacTheme.Amber);
                }
            });
        }

        private static string SafeFileName(string name)
        {
            name = Path.GetFileName(name ?? "");
            foreach (var c in Path.GetInvalidFileNameChars()) name = name.Replace(c, '_');
            if (name == "" || name == "." || name == "..") throw new Exception("Invalid filename");
            return name;
        }

        private void HandleDropRequest(HttpListenerContext ctx)
        {
            var req = ctx.Request;
            var res = ctx.Response;
            try
            {
                if (ClipBridge.Handle(ctx)) return;
                string m = req.HttpMethod;
                string p = req.Url.AbsolutePath;

                if (m == "OPTIONS")
                {
                    res.AddHeader("DAV", "1, 2");
                    res.AddHeader("Allow", "OPTIONS, GET, HEAD, PUT, DELETE, PROPFIND, MKCOL, LOCK, UNLOCK");
                    res.AddHeader("MS-Authoritative-Via", "DAV");
                    res.StatusCode = 200;
                    res.Close();
                    return;
                }
                if (m == "PROPFIND") { HandleWebDavPropFind(req, res, p); return; }
                if (m == "LOCK" || m == "UNLOCK")
                {
                    res.StatusCode = 200;
                    SendHttp(res, "<?xml version=\"1.0\" encoding=\"utf-8\"?><D:prop xmlns:D=\"DAV:\"><D:lockdiscovery/></D:prop>", "application/xml; charset=utf-8");
                    return;
                }

                if (p.StartsWith("/tools/") || p.StartsWith("/sync/")) { HandleToolsRequest(req, res, m, p); return; }
                if (p == "/" && m == "GET") SendHttp(res, DropHtmlPage(), "text/html; charset=utf-8");
                else if (p == "/list") SendHttp(res, DropJsonList(), "application/json; charset=utf-8");
                else if (p.StartsWith("/f/") && (m == "GET" || m == "HEAD"))
                {
                    var f = Path.Combine(_shareRoot, SafeFileName(Uri.UnescapeDataString(p.Substring(3))));
                    if (!File.Exists(f)) { res.StatusCode = 404; res.Close(); return; }
                    res.ContentType = "application/octet-stream";
                    res.AddHeader("Content-Disposition", "attachment; filename*=UTF-8''" + Uri.EscapeDataString(Path.GetFileName(f)));
                    using (var fs = File.OpenRead(f))
                    {
                        res.ContentLength64 = fs.Length;
                        if (m == "GET") fs.CopyTo(res.OutputStream, 1 << 20);
                    }
                    res.Close();
                    AppendLog("[MacVM Drop] Win -> Mac: " + Path.GetFileName(f) + "\n", MacTheme.Blue);
                }
                else if (p == "/up" && (m == "PUT" || m == "POST"))
                {
                    string q = req.Url.Query.TrimStart('?'), raw = "";
                    foreach (var kv in q.Split('&')) if (kv.StartsWith("name=")) raw = kv.Substring(5);
                    var name = SafeFileName(Uri.UnescapeDataString(raw.Replace('+', ' ')));
                    var f = Path.Combine(_shareRoot, name);
                    var tmp = f + ".part";
                    using (var fs = File.Create(tmp)) req.InputStream.CopyTo(fs, 1 << 20);
                    if (File.Exists(f)) File.Delete(f);
                    File.Move(tmp, f);
                    SendHttp(res, "ok", "text/plain");
                    AppendLog("[MacVM Drop] Mac -> Win: C:\\MacVM-Share\\" + name + "\n", MacTheme.Green);
                }
                else if (p == "/clip" && m == "GET") { _agentSeen = DateTime.Now; SendHttp(res, ClipGet().Replace("\r\n", "\n"), "text/plain; charset=utf-8"); }
                else if (p == "/clip")
                {
                    string t;
                    using (var r = new StreamReader(req.InputStream, Encoding.UTF8)) t = r.ReadToEnd();
                    ClipSet(t.Replace("\r\n", "\n").Replace("\n", "\r\n"));
                    _agentSeen = DateTime.Now;
                    SendHttp(res, "ok", "text/plain");
                }
                else if (p == "/agent.sh") SendHttp(res, DropClipAgent(), "text/plain; charset=utf-8");
                else if (m == "PUT" && p.Length > 1)
                {
                    var name = SafeFileName(Uri.UnescapeDataString(p.TrimStart('/')));
                    var f = Path.Combine(_shareRoot, name);
                    using (var fs = File.Create(f)) req.InputStream.CopyTo(fs, 1 << 20);
                    res.StatusCode = 201;
                    res.Close();
                    AppendLog("[WebDAV] Mac -> Win: C:\\MacVM-Share\\" + name + "\n", MacTheme.Green);
                }
                else if ((m == "GET" || m == "HEAD") && p.Length > 1)
                {
                    var f = Path.Combine(_shareRoot, SafeFileName(Uri.UnescapeDataString(p.TrimStart('/'))));
                    if (!File.Exists(f)) { res.StatusCode = 404; res.Close(); return; }
                    res.ContentType = "application/octet-stream";
                    using (var fs = File.OpenRead(f))
                    {
                        res.ContentLength64 = fs.Length;
                        if (m == "GET") fs.CopyTo(res.OutputStream, 1 << 20);
                    }
                    res.Close();
                }
                else { res.StatusCode = 404; res.Close(); }
            }
            catch (Exception ex)
            {
                try { res.StatusCode = 500; SendHttp(res, ex.Message, "text/plain"); } catch { }
            }
        }

        private void HandleWebDavPropFind(HttpListenerRequest req, HttpListenerResponse res, string path)
        {
            string depth = req.Headers["Depth"] ?? "1";
            var sb = new StringBuilder();
            sb.Append("<?xml version=\"1.0\" encoding=\"utf-8\"?><D:multistatus xmlns:D=\"DAV:\">");
            string clean = Uri.UnescapeDataString(path.Trim('/'));
            if (string.IsNullOrEmpty(clean))
            {
                sb.Append("<D:response><D:href>/</D:href><D:propstat><D:prop><D:resourcetype><D:collection/></D:resourcetype><D:displayname>MacVM-Share</D:displayname></D:prop><D:status>HTTP/1.1 200 OK</D:status></D:propstat></D:response>");
                if (depth != "0")
                {
                    foreach (var f in new DirectoryInfo(_shareRoot).GetFiles())
                    {
                        if (f.Name.EndsWith(".part")) continue;
                        sb.AppendFormat("<D:response><D:href>/{0}</D:href><D:propstat><D:prop><D:resourcetype/><D:displayname>{1}</D:displayname><D:getcontentlength>{2}</D:getcontentlength><D:getlastmodified>{3:R}</D:getlastmodified></D:prop><D:status>HTTP/1.1 200 OK</D:status></D:propstat></D:response>",
                            Uri.EscapeDataString(f.Name), System.Security.SecurityElement.Escape(f.Name), f.Length, f.LastWriteTimeUtc);
                    }
                }
            }
            else
            {
                var f = new FileInfo(Path.Combine(_shareRoot, SafeFileName(clean)));
                if (!f.Exists) { res.StatusCode = 404; res.Close(); return; }
                sb.AppendFormat("<D:response><D:href>/{0}</D:href><D:propstat><D:prop><D:resourcetype/><D:displayname>{1}</D:displayname><D:getcontentlength>{2}</D:getcontentlength><D:getlastmodified>{3:R}</D:getlastmodified></D:prop><D:status>HTTP/1.1 200 OK</D:status></D:propstat></D:response>",
                    Uri.EscapeDataString(f.Name), System.Security.SecurityElement.Escape(f.Name), f.Length, f.LastWriteTimeUtc);
            }
            sb.Append("</D:multistatus>");
            res.StatusCode = 207;
            SendHttp(res, sb.ToString(), "application/xml; charset=utf-8");
        }

        private string GuestFile(string name) { return Path.Combine(_appDir, "guest", name); }

        private string ToolsVersion()
        {
            try
            {
                var b = Encoding.UTF8.GetBytes(File.ReadAllText(GuestFile("loop.sh")) + ClipBridge.AgentJs());
                using (var md5 = System.Security.Cryptography.MD5.Create())
                    return BitConverter.ToString(md5.ComputeHash(b)).Replace("-", "").Substring(0, 10).ToLower();
            }
            catch { return "0"; }
        }

        private string SyncPath(string b64)
        {
            string t = (b64 ?? "").Replace('-', '+').Replace('_', '/');
            while (t.Length % 4 != 0) t += "=";
            string rel = Encoding.UTF8.GetString(Convert.FromBase64String(t));
            string full = _shareRoot;
            foreach (var seg in rel.Split('/'))
            {
                if (seg.Length == 0) continue;
                full = Path.Combine(full, SafeFileName(seg));
            }
            full = Path.GetFullPath(full);
            if (!full.StartsWith(Path.GetFullPath(_shareRoot).TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase))
                throw new Exception("Path outside share root");
            return full;
        }

        private static bool SyncSkip(string name)
        {
            return name.EndsWith(".part") || name.StartsWith(".macvm-") || name == ".DS_Store" || name.StartsWith("._")
                || name.Equals("Thumbs.db", StringComparison.OrdinalIgnoreCase) || name.Equals("desktop.ini", StringComparison.OrdinalIgnoreCase);
        }

        private static long Epoch(DateTime utc) { return (long)(utc - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds; }

        private void HandleToolsRequest(HttpListenerRequest req, HttpListenerResponse res, string m, string p)
        {
            _agentSeen = DateTime.Now;
            if (p == "/tools/version") { SendHttp(res, ToolsVersion(), "text/plain"); return; }
            if (p == "/tools/prefs")
            {
                string prefs = string.Format("mouse={0} noupdate={1}", _cfg.PcMouseMode ? 1 : 0, _cfg.BlockAutoUpdate ? 1 : 0);
                SendHttp(res, prefs, "text/plain");
                return;
            }
            if (p == "/tools/loop.sh")
            {
                string sh = File.ReadAllText(GuestFile("loop.sh"), Encoding.UTF8).Replace("__VERSION__", ToolsVersion()).Replace("\r\n", "\n");
                SendHttp(res, sh, "text/plain; charset=utf-8");
                return;
            }
            if (p == "/tools/hello" || p == "/tools/log")
            {
                string t;
                using (var r = new StreamReader(req.InputStream, Encoding.UTF8)) t = r.ReadToEnd();
                if (p == "/tools/hello")
                {
                    AppendLog("[MacVM Tools] Đã kết nối (" + t + ").\n",
                              "[MacVM Tools] Connected (" + t + ").\n", MacTheme.Green);
                }
                else
                {
                    string vi = t, en = t;
                    if (t.StartsWith("Xoa ben Win (vao Thung rac): "))
                    {
                        string fName = t.Substring("Xoa ben Win (vao Thung rac): ".Length);
                        vi = "Đã xóa bên Windows (vào Thùng rác): " + fName;
                        en = "Deleted on Windows (moved to Recycle Bin): " + fName;
                    }
                    else if (t.StartsWith("Xoa ben Mac (vao Thung rac): "))
                    {
                        string fName = t.Substring("Xoa ben Mac (vao Thung rac): ".Length);
                        vi = "Đã xóa bên macOS (vào Thùng rác): " + fName;
                        en = "Deleted on macOS (moved to Trash): " + fName;
                    }
                    else if (t.EndsWith(" da ket noi"))
                    {
                        string head = t.Substring(0, t.Length - " da ket noi".Length);
                        vi = head + " đã kết nối";
                        en = head + " connected";
                    }
                    AppendLog("[MacVM Tools] " + vi + "\n", "[MacVM Tools] " + en + "\n", MacTheme.Teal);
                }
                SendHttp(res, "ok", "text/plain");
                return;
            }
            if (p == "/sync/list")
            {
                Directory.CreateDirectory(_shareRoot);
                var sb = new StringBuilder();
                string root = Path.GetFullPath(_shareRoot).TrimEnd('\\') + "\\";
                foreach (var path in Directory.EnumerateFiles(_shareRoot, "*", SearchOption.AllDirectories))
                {
                    var fi = new FileInfo(path);
                    if (SyncSkip(fi.Name)) continue;
                    if ((fi.Attributes & (FileAttributes.Hidden | FileAttributes.System)) != 0) continue;
                    string rel = fi.FullName.Substring(root.Length).Replace('\\', '/');
                    if (rel.IndexOf('\t') >= 0 || rel.IndexOf('\n') >= 0) continue;
                    sb.Append(rel).Append('\t').Append(fi.Length).Append('\t').Append(Epoch(fi.LastWriteTimeUtc)).Append('\n');
                }
                SendHttp(res, sb.ToString(), "text/plain; charset=utf-8");
                return;
            }
            string f = SyncPath(req.QueryString["p"]);
            if (p == "/sync/mt") { SendHttp(res, File.Exists(f) ? Epoch(File.GetLastWriteTimeUtc(f)).ToString() : "", "text/plain"); return; }
            if (p == "/sync/f" && m == "GET")
            {
                if (!File.Exists(f)) { res.StatusCode = 404; res.Close(); return; }
                res.ContentType = "application/octet-stream";
                using (var fs = new FileStream(f, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                {
                    res.ContentLength64 = fs.Length;
                    fs.CopyTo(res.OutputStream, 1 << 20);
                }
                res.Close();
                return;
            }
            if (p == "/sync/f" && m == "PUT")
            {
                Directory.CreateDirectory(Path.GetDirectoryName(f));
                string tmp = f + ".part";
                using (var fs = File.Create(tmp)) req.InputStream.CopyTo(fs, 1 << 20);
                if (File.Exists(f)) File.Delete(f);
                File.Move(tmp, f);
                long mt;
                if (long.TryParse(req.QueryString["mt"], out mt))
                    File.SetLastWriteTimeUtc(f, new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(mt));
                SendHttp(res, "ok", "text/plain");
                return;
            }
            if (p == "/sync/f" && m == "DELETE")
            {
                if (File.Exists(f))
                    Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(f, Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs,
                        Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin);
                SendHttp(res, "ok", "text/plain");
                return;
            }
            res.StatusCode = 404;
            res.Close();
        }

        private void AttachToolsDiskAndSmbios()
        {
            var parts = new List<string>();
            string iso = Path.Combine(_appDir, "macvm-tools-clipboard.iso");
            if (File.Exists(iso))
            {
                string qemuIso = iso.Replace(",", ",,");
                parts.Add("-drive 'id=mvtools,if=none,media=cdrom,readonly=on,format=raw,file=" + qemuIso + "' -device ide-cd,bus=sata.5,drive=mvtools");
            }
            else
                AppendLog("[MacVM Tools] Thiếu file " + iso + "\n", "[MacVM Tools] Missing " + iso + "\n", MacTheme.Amber);

            // Real SMBIOS Type 17 RAM speed & DDR type
            if (_cfg.PassRealSmbiosRam && _host != null)
            {
                string smbiosMem = _host.SmbiosMemArgs();
                if (!string.IsNullOrEmpty(smbiosMem)) parts.Add(smbiosMem);
            }

            // (#1) Pass real host CPU brand string via QEMU -global x86_64-cpu.model-id so machdep.cpu.brand_string + RestrictEvents revcpu=1 show real CPU name in About This Mac
            if (_cfg.PassRealCpuName && _host != null && !string.IsNullOrEmpty(_host.CpuName))
            {
                string cleanCpu = _host.CpuName.Replace("'", "").Replace("\"", "");
                parts.Add("-global 'x86_64-cpu.model-id=" + cleanCpu + "'");
            }

            // UTC RTC clock sync so macOS and Windows time never drift 7 hours apart
            parts.Add("-rtc base=utc");

            if (parts.Count > 0)
                RunReimsSync("set " + _cfg.VmName + " --extra-args \"" + string.Join(" ", parts.ToArray()) + "\"");
        }

        private void ShowToolsStatus()
        {
            bool on = (DateTime.UtcNow - ClipBridge.LastClipboardPollUtc).TotalSeconds < 10
                   || (DateTime.Now - _agentSeen).TotalSeconds < 15;
            if (on)
                AppendLog("[MacVM Tools] Đang kết nối: copy/dán file Explorer ↔ Finder, chữ & ảnh 2 chiều + đồng bộ ~/MacVM-Share <-> C:\\MacVM-Share + Chuột PC & Chống tắt màn hình.\n",
                          "[MacVM Tools] Connected: 2-way Explorer ↔ Finder file/text/image copy-paste + auto folder sync ~/MacVM-Share <-> C:\\MacVM-Share + PC Mouse & Anti-sleep.\n",
                          MacTheme.Green);
            else
                AppendLog("[MacVM Tools] Chưa kết nối. Trong macOS: mở đĩa MACVM_SETUP ngoài Desktop và bấm đúp 'Install MacVM Tools.terminal' (1 lần duy nhất).\n",
                          "[MacVM Tools] Not connected yet. Inside macOS: open MACVM_SETUP on Desktop and double-click 'Install MacVM Tools.terminal' (one-time setup).\n",
                          MacTheme.Amber);
        }

        private void WatchAgentAfterStart()
        {
            Task.Delay(TimeSpan.FromMinutes(3)).ContinueWith(_ =>
            {
                if ((DateTime.Now - _agentSeen).TotalMinutes > 3) ShowToolsStatus();
            });
        }

        private void ShowCreditsDialog()
        {
            using (var dlg = new Form())
            {
                dlg.Text = Tr("Giới thiệu & Cảm ơn tác giả nguồn", "About & Upstream Credits");
                dlg.ClientSize = new Size(540, 355);
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.BackColor = MacTheme.Canvas;
                dlg.ForeColor = MacTheme.TextPrimary;
                dlg.Font = new Font("Segoe UI", 9f);
                dlg.HandleCreated += delegate { MacTheme.ApplyDarkTitleBar(dlg.Handle); };

                var card = new MacCard { Location = new Point(16, 16), Size = new Size(508, 280) };
                var ic = new MacAppIcon { Location = new Point(18, 18) };
                var t1 = new Label { Text = "MacNest VM", Font = new Font("Segoe UI Semibold", 13f, FontStyle.Bold), ForeColor = MacTheme.TextPrimary, Location = new Point(62, 14), AutoSize = true };
                var t2 = new Label
                {
                    Text = Tr("v1.1.5 · Bản chính thức cho Radeon đã kiểm thử", "v1.1.5 · Stable release for tested Radeon hardware"),
                    Font = new Font("Segoe UI Semibold", 9f, FontStyle.Bold),
                    ForeColor = MacTheme.Blue,
                    Location = new Point(63, 38),
                    AutoSize = true
                };

                var body = new Label
                {
                    Location = new Point(18, 70),
                    Size = new Size(472, 194),
                    ForeColor = MacTheme.TextSecondary,
                    Font = new Font("Segoe UI", 8.75f),
                    UseMnemonic = false,
                    Text = Tr(
                        "Chân thành cảm ơn các tác giả & dự án mã nguồn mở đã tạo nên nền tảng cốt lõi cho bộ công cụ này:\n\n" +
                        "• steelbrain — tác giả reims-vgpu & metal2vulkan\n" +
                        "  (https://github.com/steelbrain/reims-vgpu · Metal 3 → Vulkan 1.4 vGPU & reims-ctl)\n\n" +
                        "• QEMU Project — trình ảo hóa qemu-system-x86_64 & WHPX backend\n\n" +
                        "• Acidanthera — OpenCorePkg, Lilu & RestrictEvents\n\n" +
                        "• Đóng gói Windows, bản vá Blender/C4D/Photoshop Metal, HiDPI Retina, nhập file macOS offline, thanh theo dõi tiến trình trực tiếp & MacVMStudio by HauTranVN (v2.3).",
                        "Special thanks to the open-source authors and projects powering this stack:\n\n" +
                        "• steelbrain — creator of reims-vgpu & metal2vulkan\n" +
                        "  (https://github.com/steelbrain/reims-vgpu · Metal 3 → Vulkan 1.4 vGPU & reims-ctl)\n\n" +
                        "• QEMU Project — qemu-system-x86_64 & WHPX hypervisor backend\n\n" +
                        "• Acidanthera — OpenCorePkg, Lilu & RestrictEvents\n\n" +
                        "• Windows installer, Blender/C4D/Photoshop Metal patches, HiDPI Retina, offline macOS image import, live progress monitor & MacVMStudio by HauTranVN (v2.3).")
                };

                card.Controls.AddRange(new Control[] { ic, t1, t2, body });
                var btnOk = new MacButton { Text = Tr("Đóng", "Close"), Location = new Point(424, 308), Size = new Size(100, 32), FillColor = MacTheme.Blue };
                btnOk.Click += (s, e) => dlg.Close();
                dlg.Controls.AddRange(new Control[] { card, btnOk });
                dlg.ShowDialog(this);
            }
        }

        private static void SendHttp(HttpListenerResponse res, string s, string type)
        {
            var b = Encoding.UTF8.GetBytes(s);
            res.ContentType = type;
            res.ContentLength64 = b.Length;
            res.OutputStream.Write(b, 0, b.Length);
            res.Close();
        }

        private static string EscJson(string s) { return s.Replace("\\", "\\\\").Replace("\"", "\\\""); }

        private string DropJsonList()
        {
            var sb = new StringBuilder("[");
            bool first = true;
            foreach (var f in new DirectoryInfo(_shareRoot).GetFiles())
            {
                if (f.Name.EndsWith(".part")) continue;
                if (!first) sb.Append(",");
                first = false;
                sb.AppendFormat("{{\"n\":\"{0}\",\"s\":{1},\"t\":\"{2:yyyy-MM-dd HH:mm}\"}}", EscJson(f.Name), f.Length, f.LastWriteTime);
            }
            return sb.Append("]").ToString();
        }

        private static string ClipGet()
        {
            string r = "";
            var t = new Thread(() => { try { if (Clipboard.ContainsText()) r = Clipboard.GetText(); } catch { } });
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            t.Join();
            return r;
        }

        private static void ClipSet(string s)
        {
            var t = new Thread(() => { try { if (!string.IsNullOrEmpty(s)) Clipboard.SetText(s); } catch { } });
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            t.Join();
        }

        private string DropClipAgent()
        {
            return "#!/bin/sh\n" +
                "export LANG=en_US.UTF-8\n" +
                "S=http://10.0.2.2:" + _sharePort + "\n" +
                "last=\"$(pbpaste)\"\n" +
                "while true; do\n" +
                "  m=\"$(pbpaste)\"\n" +
                "  if [ \"$m\" != \"$last\" ]; then printf '%s' \"$m\" | curl -s -m 3 -X POST --data-binary @- $S/clip >/dev/null; last=\"$m\"\n" +
                "  else w=\"$(curl -s -m 3 $S/clip)\"; if [ -n \"$w\" ] && [ \"$w\" != \"$last\" ]; then printf '%s' \"$w\" | pbcopy; last=\"$w\"; fi; fi\n" +
                "  sleep 1\n" +
                "done\n";
        }

        private static string DropHtmlPage()
        {
            return @"<!doctype html><html><head><meta charset='utf-8'><title>MacVM Drop · MacNest VM</title>
<meta name='viewport' content='width=device-width'>
<style>body{font:15px -apple-system,BlinkMacSystemFont,sans-serif;background:#141417;color:#f5f5f7;max-width:860px;margin:28px auto;padding:0 16px}
.card{background:#202026;border:1px solid #32323a;border-radius:14px;padding:20px;margin-bottom:18px}
#drop{border:2px dashed #0a84ff;border-radius:12px;padding:38px;text-align:center;cursor:pointer;background:#0a84ff12}
#drop.on{border-color:#30d158;background:#30d15820}
table{width:100%;border-collapse:collapse;margin-top:12px}td{padding:10px 8px;border-bottom:1px solid #303038}
a{color:#32ade6;text-decoration:none;font-weight:500}.bar{height:6px;background:#30d158;width:0;border-radius:3px;margin-top:4px}
.job{margin:8px 0;font-size:13px}footer{color:#8e8e98;font-size:12px;text-align:center;margin-top:16px}</style></head><body>
<h2>MacNest VM Dropzone &middot; Windows &harr; macOS</h2>
<div class='card'>
  <div id='drop'><b>Drop files here to send to Windows (C:\MacVM-Share)</b><br><small>Click to browse &middot; Finder WebDAV: Cmd+K &rarr; http://10.0.2.2:18765</small></div>
  <input type='file' id='pick' multiple hidden>
  <div id='jobs'></div>
</div>
<div class='card'>
  <h3>Files in C:\MacVM-Share (Click to download to macOS)</h3>
  <table id='t'></table>
</div>
<footer>MacNest VM 1.1.5 &middot; Powered by reims-vgpu, QEMU &amp; OpenCore</footer>
<script>
const d=document.getElementById('drop'),pk=document.getElementById('pick');
d.onclick=()=>pk.click();pk.onchange=()=>[...pk.files].forEach(up);
d.ondragover=e=>{e.preventDefault();d.classList.add('on')};d.ondragleave=()=>d.classList.remove('on');
d.ondrop=e=>{e.preventDefault();d.classList.remove('on');[...e.dataTransfer.files].forEach(up)};
function sz(b){return b>1e9?(b/1e9).toFixed(2)+' GB':b>1e6?(b/1e6).toFixed(1)+' MB':(b/1e3).toFixed(1)+' KB'}
function up(f){const j=document.createElement('div');j.className='job';j.innerHTML=f.name+' <div class=bar></div>';
document.getElementById('jobs').appendChild(j);const x=new XMLHttpRequest();
x.upload.onprogress=e=>j.querySelector('.bar').style.width=(e.loaded/e.total*100)+'%';
x.onload=()=>{j.firstChild.textContent='✓ Sent: '+f.name;load()};x.onerror=()=>j.firstChild.textContent='✗ Error: '+f.name;
x.open('PUT','/up?name='+encodeURIComponent(f.name));x.send(f)}
async function load(){const l=await(await fetch('/list')).json();
document.getElementById('t').innerHTML=l.map(f=>`<tr><td><a href='/f/${encodeURIComponent(f.n)}'>⬇ ${f.n.replace(/[&<>""']/g,c=>'&#'+c.charCodeAt(0)+';')}</a></td><td>${sz(f.s)}</td><td>${f.t}</td></tr>`).join('')||'<tr><td>C:\\MacVM-Share is empty</td></tr>'}
load();setInterval(load,2500);
</script></body></html>";
        }

        [STAThread]
        public static void Main()
        {
            Application.ThreadException += (s, e) =>
            {
                try { File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "crash.log"), e.Exception.ToString()); } catch { }
            };
            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            {
                try { File.WriteAllText(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "crash.log"), e.ExceptionObject.ToString()); } catch { }
            };
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }
}
