using System.Drawing.Drawing2D;
using static MitaAI.Launcher.LauncherTheme;

namespace MitaAI.Launcher;

public sealed partial class MainForm
{
    private Font? fieldFont;

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (initialized && WindowState != FormWindowState.Minimized) Arrange();
    }

    private void Arrange()
    {
        int w = ClientSize.Width, h = ClientSize.Height;
        if (w < 500 || h < 360) return;
        unit = Math.Clamp(Math.Min(w / 1110f, h / 720f), .72f, Math.Max(1.65f, DeviceDpi / 96f));
        bool compact = w < 1100;
        sideWidth = S(compact ? 84 : 218);
        margin = S(34);
        head = S(80);
        bottom = h - S(76);
        int left = sideWidth + margin, width = w - left - margin;
        SuspendLayout();
        void Place(Control c, int x, int y, int cx, int cy)
        {
            if (c is LaunchButton b) b.Unit = unit;
            c.SetBounds(x, y, cx, cy);
        }
        for (int i = 0; i < navigation.Length; i++)
        {
            navigation[i].Compact = compact;
            int y = 100 + 52 * i + (i > 0 ? 52 : 0) + (i > 4 ? 52 : 0);
            Place(navigation[i], S(15), S(y), sideWidth - 2 * S(15), S(46));
        }
        close.Visible = full;
        minimize.Visible = full;
        restore.Glyph = full ? "\uE73F" : "\uE740";
        Place(close, w - S(61), S(21), S(40), S(38));
        Place(restore, w - S(full ? 103 : 61), S(21), S(40), S(38));
        Place(minimize, w - S(145), S(21), S(40), S(38));

        int cardY = bottom - S(174);
        int heroHeight = cardY - S(82) - head;
        banner.Unit = unit;
        Place(banner, left, head, width, heroHeight);
        Place(homePlay, S(46), heroHeight / 2 + S(63), S(205), S(51));
        Place(diagnostics, w - margin - S(178), cardY - S(59), S(178), S(44));
        int gap = S(16), cw = (width - 2 * gap) / 3;
        for (int i = 0; i < 3; i++) Place(tiles[i], left + (cw + gap) * i, cardY, i == 2 ? width - 2 * (cw + gap) : cw, S(148));

        int right = w - margin;
        Place(btnLaunch, right - S(196), bottom + S(15), S(196), S(46));
        right -= page == 0 ? 0 : S(208);
        Place(btnSave, right - S(152), bottom + S(15), S(152), S(46));
        Place(discard, right - S(270), bottom + S(15), S(106), S(46));
        if (page > 0)
        {
            var panel = pages[page];
            panel.SuspendLayout();
            panel.AutoScrollPosition = Point.Empty;
            panel.SetBounds(left, head, width, bottom - head - S(22));
            int usable = width - S(60) - SystemInformation.VerticalScrollBarWidth;
            int split = Math.Min(S(240), usable / 3);
            var old = fieldFont;
            if (old == null || Math.Abs(old.Size - 15 * unit) > .2f)
            {
                fieldFont = Face(15 * unit);
                foreach (var row in rows) row.caption.Font = row.field.Font = fieldFont;
                old?.Dispose();
            }
            foreach (var row in rows.Where(r => r.page == page))
            {
                int y = S(22 + row.top), height = S(row.height);
                row.caption.SetBounds(S(28), y + S(6), split - S(10), S(36));
                int extra = row.extra != null ? S(178) : 0;
                var field = row.field;
                int fieldWidth = field is NumericUpDown ? S(148) : usable - split - extra;
                bool stretch = field is Label or CheckBox or TextBox { Multiline: true };
                Place(field, S(28) + split, y + (stretch ? 0 : S(11)), fieldWidth, stretch ? height - S(14) : S(34));
                if (row.extra != null) Place(row.extra, S(28) + usable - S(162), y + S(4), S(162), S(40));
            }
            panel.AutoScrollMinSize = new Size(0, S(36 + ends[page]));
            panel.ResumeLayout(true);
        }
        ResumeLayout(true);
        Invalidate(true);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (!initialized || unit == 0) return;
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        int w = ClientSize.Width, h = ClientSize.Height, left = sideWidth + margin;
        using var sideBrush = new SolidBrush(Side);
        using var line = new Pen(Rule);
        g.FillRectangle(sideBrush, 0, 0, sideWidth, h);
        g.DrawLine(line, sideWidth, 0, sideWidth, h);
        g.DrawLine(line, sideWidth, bottom, w, bottom);
        bool compact = navigation[0].Compact;
        void Label(string s, int x, int y, int width, int height, int size, Color c, bool bold = false) =>
            LabelAt(g, s, new(x, y, width, height), size * unit, c, bold);
        // Pixel heart with a two-pixel highlight.
        string[] pixels = ["01100110", "11111111", "11111111", "11111111", "01111110", "00111100", "00011000"];
        using var pink = new SolidBrush(Pink);
        for (int y = 0; y < 7; y++)
            for (int x = 0; x < 8; x++)
                if (pixels[y][x] == '1') g.FillRectangle(y == 1 && x is 1 or 2 ? Brushes.White : pink,
                    S(26 + x * 4), S(29 + y * 4), S(26 + x * 4 + 4) - S(26 + x * 4), S(29 + y * 4 + 4) - S(29 + y * 4));
        if (!compact)
        {
            Label("MitaAI", S(70), S(20), S(135), S(42), 26, Ink, true);
            Label("C O M P A N I O N", S(29), S(165), S(170), S(26), 11, Quiet, true);
            Label("S Y S T E M", S(29), S(425), S(170), S(26), 11, Quiet, true);
            Label("MitaAI Plugin", S(29), bottom + S(12), sideWidth - S(38), S(24), 14, Ink, true);
            Label(pluginVersion, S(29), bottom + S(35), sideWidth - S(38), S(24), 13, Quiet);
        }
        Label(Titles[page], left, 0, S(285), head, 26, Ink, true);
        int statusX = w - S(full ? 312 : 228);
        using var dot = new SolidBrush(running ? Mint : Quiet);
        g.FillEllipse(dot, statusX, head / 2 - S(4), S(8), S(8));
        Label(running ? "Game running" : "Game closed", statusX + S(17), 0, S(136), head, 14, running ? Mint : Quiet, true);
        g.DrawLine(line, statusX + S(147), S(27), statusX + S(147), S(53));
        if (page == 0)
            Label("Quick settings", left, tiles[0].Top - S(59), S(280), S(44), 21, Ink, true);
        if (page == 0 && !dirty)
        {
            int x = left;
            void Shortcut(string key, string action, int width)
            {
                int keyWidth = S(key.Length > 1 ? 80 : 30);
                var rect = new Rectangle(x, bottom + S(24), keyWidth, S(28));
                Box(g, rect, PanelFill, S(6), Rule);
                LabelAt(g, key, rect, 13 * unit, Ink, true, true);
                Label(action, x + keyWidth + S(9), bottom, S(width), S(76), 14, Quiet);
                x += keyWidth + S(width + 22);
            }
            Shortcut(interactionKey.Text, "Talk to Mita", 84);
            Shortcut(historyKey.Text, "History", 60);
            if (chkContextDiagnostics.Checked) Shortcut("Ctrl + F9", "Room scan", 90);
        }
        else
        {
            string state = dirty ? (running ? "Unsaved changes · Restart game after saving" : "Unsaved changes")
                : restartNeeded && running ? "Saved · Restart MiSide to apply" : "All changes saved";
            Label(state, left, bottom, Math.Max(0, (dirty ? discard.Left : btnSave.Left) - left - S(10)), S(76), 14, dirty ? Pink : Quiet);
        }
    }

    private void UpdateHome()
    {
        if (!initialized) return;
        string action = running ? "Return to game" : "Play MiSide";
        btnLaunch.Text = homePlay.Text = action;
        btnLaunch.Visible = page != 0;
        discard.Visible = dirty;
        btnSave.Visible = page != 0 || dirty;
        btnSave.Enabled = dirty;
        string description = running && restartNeeded ? "Restart MiSide to apply saved changes." :
            running ? "Your MiSide session is open." :
            !File.Exists(Path.Combine(gameDirectory, "MiSideFull.exe")) ? "Choose your MiSide folder in Game & Keys." :
            localOffline ? "Local server offline · AI replies unavailable" : "Talk to Mita in her world.";
        if (description != banner.Description) { banner.Description = description; banner.Invalidate(); }
        void Tile(int i, string value, string detail)
        {
            var tile = tiles[i];
            if (tile.Value == value && tile.Detail == detail) return;
            tile.Value = value;
            tile.Detail = detail;
            tile.AccessibleName = tile.Text + " " + value + " " + detail;
            tile.Invalidate();
        }
        Tile(0, cmbProvider.Text, localOffline ? "Local server offline" : cmbModel.Text);
        Tile(1, chkVoiceEnabled.Checked ? "Russian" : "Text only", chkVoiceEnabled.Checked ?
            $"F5  ·  {GetSelectedVoiceSteps()} steps  ·  {numVoiceVolume.Value}% volume" : "Voice disabled");
        Tile(2, chkMemoryEnabled.Checked ? "Enabled" : "Disabled", memorySummary);
        Invalidate();
    }
}
