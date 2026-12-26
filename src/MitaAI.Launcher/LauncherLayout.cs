using System.Diagnostics;
using System.Drawing.Drawing2D;
using static MitaAI.Launcher.LauncherTheme;

namespace MitaAI.Launcher;

public sealed partial class MainForm
{
    private static readonly string[] Titles = ["Home", "AI & Models", "Personality", "Voice", "Memory", "Game & Keys", "Diagnostics"];
    private static readonly string[] Symbols = ["\uE80F", "\uE8BD", "\uE77B", "\uE767", "\uE81C", "\uE7FC", "\uE9D9"];
    private readonly LaunchButton[] navigation = new LaunchButton[Titles.Length], tiles = new LaunchButton[3];
    private readonly Panel[] pages = new Panel[Titles.Length];
    private readonly List<(int page, int top, int height, Label caption, Control field, Control? extra)> rows = [];
    private readonly int[] ends = new int[Titles.Length];
    private readonly ToolTip tips = new();
    private readonly Banner banner = new();
    private readonly System.Windows.Forms.Timer poll = new() { Interval = 2500 };
    private LaunchButton minimize = null!, restore = null!, close = null!, homePlay = null!, discard = null!, diagnostics = null!;
    private ComboBox interactionKey = null!, historyKey = null!;
    private NumericUpDown range = null!, promptCount = null!;
    private Label session = null!, sampleStatus = null!;
    private int page, sideWidth, margin, head, bottom;
    private float unit;
    private bool full, initialized, loading, dirty;
    private Rectangle windowBounds;
    private string ModeFile => Path.Combine(testing ? gameDirectory :
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MitaAI", "window-mode.local");
    private int S(float n) => (int)Math.Round(unit * n);

    private void InitializeUi()
    {
        SuspendLayout();
        Text = "MitaAI Launcher";
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Night;
        ForeColor = Ink;
        DoubleBuffered = true;
        KeyPreview = true;
        StartPosition = FormStartPosition.Manual;
        MinimumSize = new Size(840, 560);
        var screen = Screen.FromPoint(Cursor.Position);
        var area = screen.WorkingArea;
        int w = Math.Min(1290, area.Width - 40), h = Math.Min(820, area.Height - 40);
        windowBounds = new Rectangle(area.X + (area.Width - w) / 2, area.Y + (area.Height - h) / 2, w, h);
        bool startFull = true;
        try { startFull = testing || !File.Exists(ModeFile) || File.ReadAllText(ModeFile) != "window"; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        full = startFull;
        FormBorderStyle = full ? FormBorderStyle.None : FormBorderStyle.Sizable;
        Bounds = full ? screen.Bounds : windowBounds;
        for (int i = 0; i < Titles.Length; i++)
        {
            int index = i;
            navigation[i] = new LaunchButton(Titles[i], () => Navigate(index), ButtonLook.Navigation, Symbols[i]);
            tips.SetToolTip(navigation[i], Titles[i]);
            Controls.Add(navigation[i]);
            pages[i] = new Panel { AutoScroll = true, BackColor = PanelFill, Visible = false };
            Controls.Add(pages[i]);
        }
        minimize = new("Minimize", () => WindowState = FormWindowState.Minimized, ButtonLook.Chrome, "\uE921");
        restore = new("Toggle full screen", ToggleFull, ButtonLook.Chrome, "\uE73F");
        close = new("Close", Close, ButtonLook.Chrome, "\uE8BB");
        tips.SetToolTip(restore, "Toggle full screen  ·  F11");
        homePlay = new("Play MiSide", LaunchGame, ButtonLook.Primary, "\uE768");
        banner.Controls.Add(homePlay);
        diagnostics = new("View diagnostics", () => Navigate(6), ButtonLook.Link, "\uE72A");
        discard = new("Discard", () => { if (AllowDiscard()) Reload(); });
        btnSave = new LaunchButton("Save settings", () => SaveConfig(), ButtonLook.Plain);
        btnLaunch = new LaunchButton("Play MiSide", LaunchGame, ButtonLook.Primary, "\uE768");
        Controls.AddRange([minimize, restore, close, banner, diagnostics, discard, btnSave, btnLaunch]);
        int[] targets = [1, 3, 4];
        for (int i = 0; i < 3; i++)
        {
            int dest = targets[i];
            tiles[i] = new LaunchButton(i == 0 ? "AI provider" : Titles[dest], () => Navigate(dest), ButtonLook.Tile, Symbols[dest])
            { Accent = i == 0 ? Hex(0xbea1ff) : i == 1 ? Pink : Mint };
            Controls.Add(tiles[i]);
        }
        BuildPages();
        foreach (var row in rows)
        {
            void Changed(object? sender, EventArgs e)
            {
                if (!loading && initialized)
                {
                    dirty = true;
                    if (row.page is 1 or 2) ResetTest();
                    if (sender == cmbProvider || sender == txtEndpoint) localOffline = false;
                    UpdateHome();
                }
            }
            switch (row.field)
            {
                case TextBox t when !t.ReadOnly: t.TextChanged += Changed; break;
                case ComboBox c: c.SelectedIndexChanged += Changed; c.TextChanged += Changed; break;
                case NumericUpDown n: n.ValueChanged += Changed; break;
                case CheckBox b: b.CheckedChanged += Changed; break;
            }
        }
        FormClosing += (_, e) => { if (e.CloseReason == CloseReason.UserClosing && !AllowDiscard()) e.Cancel = true; };
        poll.Tick += (_, _) => { if (WindowState != FormWindowState.Minimized) RefreshSession(); };
        Shown += (_, _) => { RefreshSession(); poll.Start(); };
        ResumeLayout(false);
    }

    private void BuildPages()
    {
        static ComboBox Pick(params string[] values)
        {
            var c = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, FlatStyle = FlatStyle.Flat, BackColor = InputBg, ForeColor = Ink };
            c.Items.AddRange(values);
            return c;
        }
        static TextBox Input(bool multi = false) => new()
        {
            BackColor = InputBg,
            ForeColor = Ink,
            BorderStyle = BorderStyle.FixedSingle,
            Multiline = multi,
            ScrollBars = multi ? ScrollBars.Vertical : ScrollBars.None
        };
        static NumericUpDown Number(decimal min, decimal max, decimal value, int digits = 0) => new()
        {
            Minimum = min,
            Maximum = max,
            Value = value,
            DecimalPlaces = digits,
            Increment = digits == 0 ? 1 : .1m,
            BackColor = InputBg,
            ForeColor = Ink,
            BorderStyle = BorderStyle.FixedSingle
        };
        static CheckBox Toggle(string caption) => new() { Text = caption, ForeColor = Ink, UseMnemonic = false };
        static Label Note(string text = "") => new() { Text = text, ForeColor = Quiet, UseMnemonic = false, AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft };
        void Row(int index, string title, Control field, int height = 66, Control? extra = null)
        {
            var label = Note(title);
            label.ForeColor = Ink;
            field.AccessibleName = title;
            rows.Add((index, ends[index], height, label, field, extra));
            ends[index] += height;
            pages[index].Controls.AddRange([label, field]);
            if (extra != null) pages[index].Controls.Add(extra);
        }
        cmbProvider = Pick("Groq", "Gemini", "OpenRouter", "LM Studio", "Ollama", "Custom", "Fixture");
        cmbModel = Pick();
        cmbModel.DropDownStyle = ComboBoxStyle.DropDown;
        txtEndpoint = Input();
        txtApiKey = Input();
        txtApiKey.UseSystemPasswordChar = true;
        txtEndpoint.TextChanged += (_, _) =>
        {
            if (!loading && txtApiKey.TextLength > 0)
            {
                txtApiKey.Clear();
                txtApiKey.PlaceholderText = "Endpoint changed. Enter the key for this server.";
            }
        };
        btnToggleKey = new LaunchButton("Show", () =>
        {
            txtApiKey.UseSystemPasswordChar = !txtApiKey.UseSystemPasswordChar;
            btnToggleKey.Text = txtApiKey.UseSystemPasswordChar ? "Show" : "Hide";
        });
        lnkGetKey = new LinkLabel { LinkColor = Pink, ActiveLinkColor = Ink, TextAlign = ContentAlignment.MiddleLeft };
        lnkGetKey.LinkClicked += (_, _) =>
        {
            if (lnkGetKey.Tag is string url) Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        };
        cmbProvider.SelectedIndexChanged += (_, _) => OnProviderChanged();
        Row(1, "Provider", cmbProvider);
        Row(1, "Model", cmbModel);
        Row(1, "Endpoint URL", txtEndpoint);
        Row(1, "API key", txtApiKey, 52, btnToggleKey);
        Row(1, "", lnkGetKey, 50);
        btnTest = new LaunchButton("Test connection", async () => await TestConnectionAsync());
        lblTestStatus = Note();
        txtTestOutput = Input(true);
        txtTestOutput.ReadOnly = true;
        Row(1, "Connection", lblTestStatus, 68, btnTest);
        Row(1, "Test reply", txtTestOutput, 114);
        Row(1, "Privacy", Note("Testing sends your persona and a short greeting to this endpoint. Saved conversations are excluded."), 82);

        cmbPersonality = Pick("Classic Mita", "Playful Mita", "Caring Mita", "Custom prompt");
        txtSystemPrompt = Input(true);
        cmbPersonality.SelectedIndexChanged += (_, _) => OnPersonalityPresetChanged();
        txtSystemPrompt.TextChanged += (_, _) =>
        {
            if (!loading && txtSystemPrompt.Text != ClassicMitaPrompt && txtSystemPrompt.Text != PlayfulMitaPrompt &&
                txtSystemPrompt.Text != CaringMitaPrompt) cmbPersonality.SelectedIndex = 3;
        };
        numMaxTokens = Number(10, 500, 120);
        Row(2, "Personality preset", cmbPersonality);
        Row(2, "System prompt", txtSystemPrompt, 240);
        Row(2, "Maximum reply tokens", numMaxTokens);
        Row(2, "Reply language", Note("Add a language preference to the prompt. Russian replies support speech. Other languages use subtitles."), 82);

        chkVoiceEnabled = Toggle("Enable local Russian speech");
        numVoiceVolume = Number(0, 100, 80);
        cmbVoiceSteps = Pick("32 steps · Default quality", "24 steps · Balanced", "16 steps · Fast");
        Row(3, "F5 voice", chkVoiceEnabled);
        Row(3, "Speech volume (%)", numVoiceVolume);
        Row(3, "Generation quality", cmbVoiceSteps);
        sampleStatus = Note("Play a saved Russian sample with the selected step count.");
        Row(3, "Preview", sampleStatus, 86, new LaunchButton("Play sample", PreviewSample));
        Row(3, "Playback", Note("Samples use their recorded volume. No model is loaded for previews."), 72,
            new LaunchButton("Stop sample", () => { sample.Stop(); sampleStatus.Text = "Preview stopped."; }));

        chkMemoryEnabled = Toggle("Remember conversations across sessions");
        promptCount = Number(0, 6, 6);
        chkContextPrompt = Toggle("Include observed room and scene in AI requests");
        lblMemoryStatus = Note();
        btnClearMemory = new LaunchButton("Clear memory", ClearSavedMemory);
        Row(4, "Conversation memory", chkMemoryEnabled);
        Row(4, "Restored messages", promptCount);
        Row(4, "Room context", chkContextPrompt);
        Row(4, "Saved locally", lblMemoryStatus, 96, btnClearMemory);
        Row(4, "Shared with AI", Note("With memory on, saved facts and recent complete exchanges can go to the selected provider. Zero restored messages still allows saved facts."), 104);

        txtGamePath = Input();
        txtGamePath.ReadOnly = true;
        btnBrowseGame = new LaunchButton("Browse", BrowseGame);
        lblGameStatus = Note();
        string[] keys = Enumerable.Range('A', 26).Select(x => ((char)x).ToString()).ToArray();
        interactionKey = Pick(keys);
        historyKey = Pick(keys);
        range = Number(.8m, 3, 2, 1);
        Row(5, "Game folder", txtGamePath, 72, btnBrowseGame);
        Row(5, "Installation", lblGameStatus, 84);
        Row(5, "Talk to Mita", interactionKey);
        Row(5, "Chat history", historyKey);
        Row(5, "Interaction range (m)", range);
        Row(5, "Window mode", Note("F11 toggles full screen. Escape returns to windowed mode."), 76, new LaunchButton("Toggle F11", ToggleFull));

        session = Note();
        session.TextAlign = ContentAlignment.TopLeft;
        chkContextDiagnostics = Toggle("Log room on interaction and Ctrl+F9");
        Row(6, "Current session", session, 248);
        Row(6, "Room diagnostics", chkContextDiagnostics);
        Row(6, "Capture a room", Note("In game, close chat and history, then press Ctrl+F9. Raw room codes are shown without guessing their meaning."), 92);
        Row(6, "Support", Note("Copy status and timings without messages, room names, credentials or paths."), 90,
            new LaunchButton("Copy report", CopyReport));
    }

    private void Navigate(int next)
    {
        page = next;
        foreach (var nav in navigation) { nav.Selected = nav == navigation[page]; nav.Invalidate(); }
        for (int i = 1; i < pages.Length; i++) pages[i].Visible = i == page;
        banner.Visible = diagnostics.Visible = page == 0;
        foreach (var tile in tiles) tile.Visible = page == 0;
        if (page != 1) { txtApiKey.UseSystemPasswordChar = true; btnToggleKey.Text = "Show"; }
        UpdateHome();
        Arrange();
    }

    private void ToggleFull()
    {
        if (WindowState == FormWindowState.Minimized) return;
        var monitor = Screen.FromControl(this);
        if (!full) windowBounds = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
        WindowState = FormWindowState.Normal;
        full = !full;
        FormBorderStyle = full ? FormBorderStyle.None : FormBorderStyle.Sizable;
        Bounds = full ? monitor.Bounds : windowBounds;
        if (!Screen.AllScreens.Any(s => s.WorkingArea.IntersectsWith(Bounds))) Location = monitor.WorkingArea.Location;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(ModeFile)!);
            File.WriteAllText(ModeFile, full ? "full" : "window");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        Arrange();
    }

    protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
    {
        if (keyData == Keys.F11 || (full && keyData == Keys.Escape && !Controls.OfType<Panel>()
            .SelectMany(p => p.Controls.OfType<ComboBox>()).Any(c => c.DroppedDown))) { ToggleFull(); return true; }
        if (keyData == (Keys.Control | Keys.S)) { if (dirty) SaveConfig(); return true; }
        return base.ProcessCmdKey(ref msg, keyData);
    }
}
