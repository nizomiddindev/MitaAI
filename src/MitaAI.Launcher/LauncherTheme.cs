using System.Drawing.Drawing2D;
using static MitaAI.Launcher.LauncherTheme;

namespace MitaAI.Launcher;

internal static class LauncherTheme
{
    internal static Color Hex(int n) => Color.FromArgb(255, Color.FromArgb(n));
    internal static readonly Color Night = Hex(0x121119), Side = Hex(0x191721), PanelFill = Hex(0x211e2b),
        Rule = Hex(0x36313f), Pink = Hex(0xff82ac), Ink = Hex(0xf8f5fc), Quiet = Hex(0xb4adbf), Mint = Hex(0x74e4bd);
    internal static Font Face(float pixels, bool bold = false, bool symbol = false) =>
        new(symbol ? "Segoe MDL2 Assets" : bold ? "Segoe UI Semibold" : "Segoe UI", pixels, FontStyle.Regular, GraphicsUnit.Pixel);

    internal static void LabelAt(Graphics g, string s, Rectangle r, float size, Color c, bool bold = false,
        bool center = false, bool symbol = false, bool right = false)
    {
        if (r.Width <= 0 || r.Height <= 0) return;
        using var font = Face(size, bold, symbol);
        TextRenderer.DrawText(g, s, font, r, c, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix |
            TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis |
            (center ? TextFormatFlags.HorizontalCenter : right ? TextFormatFlags.Right : TextFormatFlags.Left));
    }

    internal static GraphicsPath Rounded(Rectangle r, int radius)
    {
        var p = new GraphicsPath();
        int d = Math.Max(1, Math.Min(2 * radius, Math.Min(r.Width, r.Height)));
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    internal static void Box(Graphics g, Rectangle r, Color fill, int radius, Color? outline = null)
    {
        using var path = Rounded(r, radius);
        using var brush = new SolidBrush(fill);
        g.FillPath(brush, path);
        if (outline is Color line)
        {
            using var pen = new Pen(line);
            g.DrawPath(pen, path);
        }
    }
}

internal enum ButtonLook { Plain, Primary, Navigation, Tile, Chrome, Link }

internal sealed class LaunchButton : Button
{
    internal ButtonLook Look;
    internal string Glyph = "", Value = "", Detail = "";
    internal bool Selected, Compact;
    internal Color Accent = Pink;
    internal float Unit = 1;
    private bool hover;

    internal LaunchButton(string caption, Action action, ButtonLook look = ButtonLook.Plain, string glyph = "")
    {
        Text = caption;
        Look = look;
        Glyph = glyph;
        Cursor = Cursors.Hand;
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        BackColor = Color.Transparent;
        DoubleBuffered = true;
        Click += (_, _) => action();
        UseMnemonic = false;
    }
    protected override void OnMouseEnter(EventArgs e) { base.OnMouseEnter(e); hover = true; Invalidate(); }
    protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = false; Invalidate(); }
    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        int S(int v) => (int)Math.Round(Unit * v);
        var box = new Rectangle(1, 1, Width - 2, Height - 2);
        if (box.Width < 2 || box.Height < 2) return;
        bool over = Enabled && hover;
        Color text = Enabled ? Ink : Hex(0x898394);
        switch (Look)
        {
            case ButtonLook.Navigation:
                if (Selected || over) Box(g, box, Selected ? Hex(0x412537) : PanelFill, S(10));
                Color nav = Selected ? Pink : over ? Ink : Quiet;
                LabelAt(g, Glyph, Compact ? box : new(0, 0, S(52), Height), 19 * Unit, nav, center: true, symbol: true);
                if (!Compact) LabelAt(g, Text, new(S(52), 0, Width - S(56), Height), 15 * Unit, nav, true);
                break;
            case ButtonLook.Chrome:
                if (over) Box(g, box, Glyph == "\uE8BB" ? Hex(0xb53255) : Rule, S(7));
                LabelAt(g, Glyph, box, 15 * Unit, over ? Ink : Quiet, center: true, symbol: true);
                break;
            case ButtonLook.Link:
                LabelAt(g, Text, new(0, 0, Width - S(24), Height), 14 * Unit, over ? Ink : Pink, true, right: true);
                LabelAt(g, Glyph, new(Width - S(20), 0, S(20), Height), 13 * Unit, Pink, center: true, symbol: true);
                break;
            case ButtonLook.Tile:
                Box(g, box, over ? Hex(0x2b2536) : PanelFill, S(16), over ? Accent : Rule);
                int pad = S(20);
                Box(g, new(pad, pad, S(34), S(34)), Color.FromArgb(26, Accent), S(10));
                LabelAt(g, Glyph, new(pad, pad, S(34), S(34)), 18 * Unit, Accent, center: true, symbol: true);
                LabelAt(g, Text, new(pad + S(44), pad, Width - 2 * pad - S(61), S(34)), 14 * Unit, Quiet, true);
                LabelAt(g, "\uE76C", new(Width - pad - S(15), pad, S(16), S(34)), 13 * Unit, over ? Accent : Quiet, center: true, symbol: true);
                LabelAt(g, Value, new(pad, Height - S(75), Width - 2 * pad, S(34)), 22 * Unit, Ink, true);
                LabelAt(g, Detail, new(pad, Height - S(41), Width - 2 * pad, S(25)), 13 * Unit, Quiet);
                break;
            default:
                bool primary = Look == ButtonLook.Primary && Enabled;
                Box(g, box, primary ? (over ? Hex(0xffa5c3) : Pink) : (over ? Rule : PanelFill), S(10), primary ? null : Rule);
                if (primary) text = Hex(0x271220);
                int icon = Glyph.Length > 0 ? S(24) : 0;
                if (icon > 0) LabelAt(g, Glyph, new(S(14), 0, icon, Height), 16 * Unit, text, center: true, symbol: true);
                LabelAt(g, Text, new(icon, 0, Width - icon, Height), (primary ? 16 : 14) * Unit, text, true, true);
                break;
        }
        if (Focused && ShowFocusCues) ControlPaint.DrawFocusRectangle(g, Rectangle.Inflate(box, -4, -4), Ink, Night);
    }
}

internal sealed class Banner : Panel
{
    private readonly Bitmap image;
    internal float Unit = 1;
    internal string Description = "";
    internal Banner()
    {
        DoubleBuffered = true;
        using var stream = typeof(Banner).Assembly.GetManifestResourceStream("MitaAI.Launcher.Evening.png")!;
        using var source = Image.FromStream(stream);
        image = new Bitmap(source);
    }
    protected override void Dispose(bool disposing)
    {
        if (disposing) image.Dispose();
        base.Dispose(disposing);
    }
    protected override void OnPaint(PaintEventArgs e)
    {
        if (Width < 10 || Height < 10) return;
        int S(float n) => (int)Math.Round(n * Unit);
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        using var frame = Rounded(new(0, 0, Width - 1, Height - 1), S(20));
        g.SetClip(frame);
        float ratio = Math.Max((float)Width / image.Width, (float)Height / image.Height);
        float w = image.Width * ratio, h = image.Height * ratio;
        g.DrawImage(image, (Width - w) * .71f, (Height - h) * .42f, w, h);
        using var shade = new LinearGradientBrush(ClientRectangle, Color.FromArgb(160, 13, 9, 25), Color.Transparent, 0f);
        shade.Blend = new Blend { Positions = [0, .35f, .64f, 1], Factors = [0, .18f, 1, 1] };
        g.FillRectangle(shade, ClientRectangle);
        int x = S(46), y = Height / 2 - S(115);
        using var line = new Pen(Pink, 2 * Unit);
        g.DrawLine(line, x, y + S(12), x + S(26), y + S(12));
        LabelAt(g, "C O M P A N I O N    M O D", new(x + S(37), y, S(235), S(24)), 12 * Unit, Pink, true);
        using var title = new Font("Segoe UI", 76 * Unit, FontStyle.Bold, GraphicsUnit.Pixel);
        var flags = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;
        var at = new Point(x - S(4), y + S(18));
        TextRenderer.DrawText(g, "Mi", title, at, Ink, flags);
        at.X += TextRenderer.MeasureText(g, "Mi", title, Size.Empty, flags).Width;
        TextRenderer.DrawText(g, "Side", title, at, Pink, flags);
        LabelAt(g, Description, new(x, y + S(121), Width / 2 - x, S(27)), 16 * Unit, Ink);
    }
}
