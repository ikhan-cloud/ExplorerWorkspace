using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text.Json;
using System.Windows.Forms;

namespace ExplorerWorkspace;

public partial class Form1 : Form
{
    private readonly PaneControl[] _panes = new PaneControl[4];
    private readonly Panel _wrapper0 = new() { Dock = DockStyle.Fill };
    private SplitContainer? _splitV;
    private SplitContainer? _splitH1;
    private SplitContainer? _splitH2;
    private int _paneCount = 2;
    private bool _afterInit;
    private readonly ToolStripComboBox _wsCombo;
    private readonly WorkspaceProfiles _profiles;
    private Button? _btnBack;

    public Form1()
    {
        _profiles = new WorkspaceProfiles();
        _profiles.Load();

        Text = "Explorer Workspace";
        Size = new Size(1280, 800);
        MinimumSize = new Size(600, 400);

        // ── Toolbar: File, Workspace, 2 Pane, 4 Pane ──
        var tb = new ToolStrip();

        var fileBtn = new ToolStripDropDownButton("File");
        fileBtn.DropDownItems.Add("Exit", null, (_, _) => Close());
        tb.Items.Add(fileBtn);

        tb.Items.Add(new ToolStripSeparator());

        _wsCombo = new ToolStripComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200 };
        _wsCombo.SelectedIndexChanged += (_, _) => LoadProfile();
        tb.Items.Add(new ToolStripLabel("  Workspace:"));
        tb.Items.Add(_wsCombo);

        tb.Items.Add(new ToolStripSeparator());

        var btn2 = new ToolStripButton("2 Pane");
        btn2.Click += (_, _) => SetPaneCount(2);
        tb.Items.Add(btn2);

        var btn4 = new ToolStripButton("4 Pane");
        btn4.Click += (_, _) => SetPaneCount(4);
        tb.Items.Add(btn4);

        Controls.Add(tb);

        // ── Panes ──
        for (var i = 0; i < 4; i++)
        {
            _panes[i] = new PaneControl { Dock = DockStyle.Fill };
            _panes[i].Visible = i < 2;
        }

        // ── Left pane toolbar wrapper ──
        _panes[0].Dock = DockStyle.Fill;
        _wrapper0.Controls.Add(BuildLeftToolbar());
        _wrapper0.Controls.Add(_panes[0]);
        _panes[0].Browser.Navigated += (_, _) => UpdateLeftToolbar();

        // Create initial layout (safe — no SplitterDistance or PanelMinSize)
        RebuildLayout();
        _afterInit = true;

        // ── Events ──
        Load += (_, _) =>
        {
            ApplyLayoutDefaults();
            RestoreWindowState();
            PopulateWorkspaceCombo();
        };

        Shown += (_, _) =>
        {
            BeginInvoke(() =>
            {
                try { RestoreWorkspace(); }
                catch (Exception ex)
                {
                    Debug.WriteLine($"Restore failed: {ex.Message}");
                    SetPaneCount(2);
                }
                RestoreSplitterPositions();
            });
        };

        FormClosing += (_, _) =>
        {
            SaveWindowState();
            for (var i = 0; i < 4; i++)
                _profiles.SetPane(i, _panes[i].CurrentPath);
            _profiles.PaneCount = _paneCount;
            _profiles.SaveCurrent();
        };
    }

    // ── Left pane toolbar ──

    private void UpdateLeftToolbar()
    {
        if (_btnBack != null)
            _btnBack.Enabled = _panes[0].Browser.History.CanNavigateBackward;
    }

    private Panel BuildLeftToolbar()
    {
        var font = new Font("Segoe UI", 11F);
        _btnBack = new Button { Text = "\u25C0", Width = 28, Height = 26, Font = font, FlatStyle = FlatStyle.Flat, Enabled = false, TabStop = false };
        _btnBack.Click += (_, _) => _panes[0].Browser.NavigateBack();

        var btnForward = new Button { Text = "\u25B6", Width = 28, Height = 26, Font = font, FlatStyle = FlatStyle.Flat, Enabled = false, TabStop = false };
        var btnUp = new Button { Text = "\u25B2", Width = 28, Height = 26, Font = font, FlatStyle = FlatStyle.Flat, Enabled = false, TabStop = false };
        var btnRefresh = new Button { Text = "\u21BB", Width = 28, Height = 26, Font = font, FlatStyle = FlatStyle.Flat, Enabled = false, TabStop = false };

        var flow = new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            Width = 120,
            Height = 28,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
        };
        flow.Controls.AddRange(new Control[] { _btnBack, btnForward, btnUp, btnRefresh });

        return new Panel { Height = 28, Dock = DockStyle.Top, Controls = { flow } };
    }

    // ── Layout ──

    private void RebuildLayout()
    {
        // Detach panes from old splitters before disposing
        if (_splitV != null)
        {
            _splitV.Panel1.Controls.Clear();
            _splitV.Panel2.Controls.Clear();
            Controls.Remove(_splitV);
            _splitV.Dispose();
            _splitV = null;
        }
        if (_splitH1 != null)
        {
            _splitH1.Panel1.Controls.Clear();
            _splitH1.Panel2.Controls.Clear();
            Controls.Remove(_splitH1);
            _splitH1.Dispose();
            _splitH1 = null;
        }
        if (_splitH2 != null)
        {
            _splitH2.Panel1.Controls.Clear();
            _splitH2.Panel2.Controls.Clear();
            Controls.Remove(_splitH2);
            _splitH2.Dispose();
            _splitH2 = null;
        }

        if (_paneCount == 2)
        {
            _splitV = new SplitContainer { Dock = DockStyle.Fill, SplitterWidth = 5 };
            _splitV.SplitterMoved += (_, _) => _profiles.SplitterV = _splitV.SplitterDistance;
            _splitV.Panel1.Controls.Add(_wrapper0);
            _splitV.Panel2.Controls.Add(_panes[1]);
            Controls.Add(_splitV);
            _splitV.BringToFront();
            if (_afterInit) ApplySplitterDefaults();
        }
        else
        {
            _splitV = new SplitContainer { Dock = DockStyle.Fill, SplitterWidth = 5 };
            _splitV.SplitterMoved += (_, _) => _profiles.SplitterV = _splitV.SplitterDistance;

            _splitH1 = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, SplitterWidth = 5 };
            _splitH1.SplitterMoved += (_, _) => _profiles.SplitterH1 = _splitH1.SplitterDistance;
            _splitH1.Panel1.Controls.Add(_wrapper0);
            _splitH1.Panel2.Controls.Add(_panes[2]);

            _splitH2 = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, SplitterWidth = 5 };
            _splitH2.SplitterMoved += (_, _) => _profiles.SplitterH2 = _splitH2.SplitterDistance;
            _splitH2.Panel1.Controls.Add(_panes[1]);
            _splitH2.Panel2.Controls.Add(_panes[3]);

            _splitV.Panel1.Controls.Add(_splitH1);
            _splitV.Panel2.Controls.Add(_splitH2);
            Controls.Add(_splitV);
            _splitV.BringToFront();
            if (_afterInit) ApplySplitterDefaults();
        }
    }

    private void SetPaneCount(int count)
    {
        _paneCount = count;
        _wrapper0.Visible = count > 0;
        for (var i = 1; i < 4; i++)
            _panes[i].Visible = i < count;
        RebuildLayout();
    }

    // ── Splitter safety ──

    private void ApplyLayoutDefaults()
    {
        ApplySplitterDefaults();
    }

    private void ApplySplitterDefaults()
    {
        if (_splitV == null) return;
        try { _splitV.Panel1MinSize = 150; _splitV.Panel2MinSize = 150; } catch { }
        try
        {
            if (_splitV.SplitterDistance < 150 || _splitV.SplitterDistance > _splitV.Width - 150)
                _splitV.SplitterDistance = _splitV.Width / 2;
        }
        catch { }
        if (_splitH1 != null)
        {
            try { _splitH1.Panel1MinSize = 100; _splitH1.Panel2MinSize = 100; } catch { }
            try
            {
                if (_splitH1.SplitterDistance < 100 || _splitH1.SplitterDistance > _splitH1.Height - 100)
                    _splitH1.SplitterDistance = _splitH1.Height / 2;
            }
            catch { }
        }
        if (_splitH2 != null)
        {
            try { _splitH2.Panel1MinSize = 100; _splitH2.Panel2MinSize = 100; } catch { }
            try
            {
                if (_splitH2.SplitterDistance < 100 || _splitH2.SplitterDistance > _splitH2.Height - 100)
                    _splitH2.SplitterDistance = _splitH2.Height / 2;
            }
            catch { }
        }
    }

    private void RestoreSplitterPositions()
    {
        TryRestoreSplitter(_splitV, _profiles.SplitterV);
        TryRestoreSplitter(_splitH1, _profiles.SplitterH1);
        TryRestoreSplitter(_splitH2, _profiles.SplitterH2);
    }

    private static void TryRestoreSplitter(SplitContainer? sc, int saved)
    {
        if (sc == null || saved <= 0) return;
        try
        {
            var length = sc.Orientation == Orientation.Vertical ? sc.Width : sc.Height;
            if (length <= 0) return;
            var clamped = Math.Max(sc.Panel1MinSize, Math.Min(saved, length - sc.Panel2MinSize));
            sc.SplitterDistance = clamped;
        }
        catch (Exception ex) { Debug.WriteLine($"Splitter restore: {ex.Message}"); }
    }

    // ── Window state ──

    private void SaveWindowState()
    {
        _profiles.WindowX = Location.X;
        _profiles.WindowY = Location.Y;
        _profiles.WindowW = Size.Width;
        _profiles.WindowH = Size.Height;
        _profiles.WindowMax = WindowState == FormWindowState.Maximized;
    }

    private void RestoreWindowState()
    {
        if (_profiles.WindowW <= 100) return;
        StartPosition = FormStartPosition.Manual;
        Location = new Point(_profiles.WindowX, _profiles.WindowY);
        Size = new Size(_profiles.WindowW, _profiles.WindowH);
        if (_profiles.WindowMax)
            WindowState = FormWindowState.Maximized;
    }

    // ── Workspace profiles ──

    private void PopulateWorkspaceCombo()
    {
        _wsCombo.Items.Clear();
        foreach (var name in _profiles.Names)
            _wsCombo.Items.Add(name);
        if (_wsCombo.Items.Count > 0)
            _wsCombo.SelectedIndex = _profiles.LastIndex >= 0 ? _profiles.LastIndex : 0;
    }

    private void LoadProfile()
    {
        if (_wsCombo.SelectedIndex < 0) return;
        _profiles.Load(_wsCombo.SelectedIndex);
        _profiles.LastIndex = _wsCombo.SelectedIndex;
        try
        {
            RestoreWorkspace();
            RestoreSplitterPositions();
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"LoadProfile failed: {ex.Message}");
            SetPaneCount(2);
        }
    }

    private void RestoreWorkspace()
    {
        _paneCount = _profiles.PaneCount;
        SetPaneCount(_paneCount);
        for (var i = 0; i < 4; i++)
        {
            var path = _profiles.GetPane(i);
            if (!string.IsNullOrEmpty(path) && Directory.Exists(path))
                _panes[i].NavigateToPath(path);
        }
    }
}

// ── Workspace Profiles ──

public class WorkspaceProfiles
{
    private static readonly string ConfigPath =
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ExplorerWorkspace", "profiles.json");

    public string[] Names { get; private set; } = Array.Empty<string>();
    public List<ProfileData> Profiles { get; private set; } = new();
    public int LastIndex { get; set; }
    public int PaneCount { get; set; } = 2;

    public int SplitterV { get; set; }
    public int SplitterH1 { get; set; }
    public int SplitterH2 { get; set; }
    public int WindowX { get; set; }
    public int WindowY { get; set; }
    public int WindowW { get; set; }
    public int WindowH { get; set; }
    public bool WindowMax { get; set; }

    private ProfileData? _current;

    public void Load()
    {
        if (!File.Exists(ConfigPath)) return;
        try
        {
            var doc = JsonDocument.Parse(File.ReadAllText(ConfigPath));
            var root = doc.RootElement;

            if (root.TryGetProperty("names", out var n))
                Names = n.EnumerateArray().Select(x => x.GetString() ?? "").ToArray();

            if (root.TryGetProperty("profiles", out var p))
            {
                Profiles = p.EnumerateArray().Select(x => new ProfileData
                {
                    Name = x.GetProperty("name").GetString() ?? "",
                    Folders = x.GetProperty("folders").EnumerateArray().Select(f => f.GetString() ?? "").ToArray(),
                    PaneCount = x.TryGetProperty("panes", out var pc) ? pc.GetInt32() : 2,
                }).ToList();
            }

            LastIndex = root.TryGetProperty("lastIndex", out var li) ? li.GetInt32() : 0;
            SplitterV = root.TryGetProperty("splitV", out var sv) ? sv.GetInt32() : 0;
            SplitterH1 = root.TryGetProperty("splitH1", out var sh1) ? sh1.GetInt32() : 0;
            SplitterH2 = root.TryGetProperty("splitH2", out var sh2) ? sh2.GetInt32() : 0;
            WindowX = root.TryGetProperty("winX", out var wx) ? wx.GetInt32() : 0;
            WindowY = root.TryGetProperty("winY", out var wy) ? wy.GetInt32() : 0;
            WindowW = root.TryGetProperty("winW", out var ww) ? ww.GetInt32() : 0;
            WindowH = root.TryGetProperty("winH", out var wh) ? wh.GetInt32() : 0;
            WindowMax = root.TryGetProperty("winMax", out var wm) && wm.GetBoolean();

            if (LastIndex >= 0 && LastIndex < Profiles.Count)
                Load(LastIndex);
        }
        catch { }
    }

    public void Load(int index)
    {
        if (index < 0 || index >= Profiles.Count) return;
        _current = Profiles[index];
        PaneCount = _current.PaneCount;
    }

    public string GetPane(int i) => _current?.Folders.Length > i ? _current.Folders[i] ?? "" : "";

    public void SetPane(int i, string path)
    {
        if (_current == null) return;
        while (_current.Folders.Length <= i)
            _current.Folders = _current.Folders.Append("").ToArray();
        _current.Folders[i] = path;
    }

    public void SaveCurrent()
    {
        if (_current == null) return;
        _current.PaneCount = PaneCount;
        SaveAll();
    }

    public void SaveNew(string name)
    {
        var data = new ProfileData
        {
            Name = name,
            Folders = new string[4],
            PaneCount = PaneCount,
        };
        for (var i = 0; i < 4; i++)
            data.Folders[i] = GetPane(i);
        Profiles.Add(data);
        Names = Profiles.Select(x => x.Name).ToArray();
        _current = data;
        LastIndex = Profiles.Count - 1;
        SaveAll();
    }

    private void SaveAll()
    {
        var dir = Path.GetDirectoryName(ConfigPath);
        if (dir != null) Directory.CreateDirectory(dir);
        File.WriteAllText(ConfigPath, JsonSerializer.Serialize(new
        {
            names = Names,
            profiles = Profiles.Select(p => new
            {
                p.Name,
                folders = p.Folders,
                panes = p.PaneCount,
            }),
            lastIndex = LastIndex,
            splitV = SplitterV,
            splitH1 = SplitterH1,
            splitH2 = SplitterH2,
            winX = WindowX,
            winY = WindowY,
            winW = WindowW,
            winH = WindowH,
            winMax = WindowMax,
            paneCount = PaneCount,
        }, new JsonSerializerOptions { WriteIndented = true }));
    }

    public class ProfileData
    {
        public string Name { get; set; } = "";
        public string[] Folders { get; set; } = Array.Empty<string>();
        public int PaneCount { get; set; } = 2;
    }
}
