using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text.Json;
using System.Windows.Forms;

namespace ExplorerWorkspace;

public partial class Form1 : Form
{
    private readonly PaneControl[] _panes = new PaneControl[4];
    private readonly Panel[] _wrapperPanels = new Panel[4];
    private SplitContainer? _splitV;
    private SplitContainer? _splitH1;
    private SplitContainer? _splitH2;
    private int _paneCount = 2;
    private int _activePaneIndex;
    private bool _afterInit;
    private readonly ComboBox _wsCombo;
    private readonly Label _addressLabel;
    private readonly Label _statusLabel;
    private readonly WorkspaceProfiles _profiles;
    private readonly TableLayoutPanel _masterLayout;
    private readonly Panel _workspacePanel;

    private static readonly Color ActiveBorder = ColorTranslator.FromHtml("#2E5C8A");
    private static readonly Color InactiveBorder = ColorTranslator.FromHtml("#E0E0E0");
    private const int BorderPad = 3;

    public Form1()
    {
        _profiles = new WorkspaceProfiles();
        _profiles.Load();

        Text = "iKhan-Dir";
        Size = new Size(1280, 800);
        MinimumSize = new Size(600, 400);
        DoubleBuffered = true;

        // ── Panes with per-pane nav bars ──
        for (var i = 0; i < 4; i++)
        {
            _panes[i] = new PaneControl { Dock = DockStyle.Fill };
            _panes[i].Visible = i < 2;

            _wrapperPanels[i] = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(BorderPad),
                BackColor = InactiveBorder,
            };

            _wrapperPanels[i].Controls.Add(_panes[i]);

            _panes[i].Browser.PaneVisibility.Preview = Vanara.Windows.Forms.PaneVisibilityState.Hide;

            var idx = i;
            _panes[i].Enter += (_, _) => SetActivePane(idx);
            _panes[i].MouseDown += (_, _) => SetActivePane(idx);
            _panes[i].FolderNavigated += _ => UpdatePaneNavState(idx);
            TrackPaneFocus(_panes[i], idx);
        }

        // ── Master TableLayoutPanel (5 rows) ──
        _masterLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 5,
            ColumnCount = 1,
            GrowStyle = TableLayoutPanelGrowStyle.FixedSize,
        };
        _masterLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 85F));
        _masterLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 60F));
        _masterLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 15F));
        _masterLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        _masterLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 65F));

        // ── Row 0: Top menu ──
        var topMenuPanel = new Panel { Dock = DockStyle.Fill };
        var topFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = new Padding(8, 15, 0, 0),
        };
        var fileBtn = new Button { Text = "File", Font = new Font("Segoe UI", 11F), Height = 40, FlatStyle = FlatStyle.System, AutoSize = true, Padding = new Padding(8, 0, 8, 0) };
        fileBtn.Click += (_, _) => Close();
        topFlow.Controls.Add(fileBtn);
        topFlow.Controls.Add(new Label { Text = "  Workspace:", Font = new Font("Segoe UI", 11F), AutoSize = true, TextAlign = ContentAlignment.MiddleLeft });
        _wsCombo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 220, Font = new Font("Segoe UI", 11F), FlatStyle = FlatStyle.System };
        _wsCombo.SelectedIndexChanged += (_, _) => LoadProfile();
        topFlow.Controls.Add(_wsCombo);
        var btn2 = new Button { Text = "2 Pane", Font = new Font("Segoe UI", 11F), Height = 40, FlatStyle = FlatStyle.System, AutoSize = true, Padding = new Padding(10, 0, 10, 0) };
        btn2.Click += (_, _) => SetPaneCount(2);
        topFlow.Controls.Add(btn2);
        var btn4 = new Button { Text = "4 Pane", Font = new Font("Segoe UI", 11F), Height = 40, FlatStyle = FlatStyle.System, AutoSize = true, Padding = new Padding(10, 0, 10, 0) };
        btn4.Click += (_, _) => SetPaneCount(4);
        topFlow.Controls.Add(btn4);
        topMenuPanel.Controls.Add(topFlow);
        _masterLayout.Controls.Add(topMenuPanel, 0, 0);

        // ── Row 1: Address bar ──
        var addressPanel = new Panel { Dock = DockStyle.Fill };
        _addressLabel = new Label
        {
            Dock = DockStyle.Fill,
            Text = "  \uD83D\uDCC1  ",
            Font = new Font("Segoe UI", 11F),
            TextAlign = ContentAlignment.MiddleLeft,
            Padding = new Padding(10, 0, 0, 0),
        };
        addressPanel.Controls.Add(_addressLabel);
        _masterLayout.Controls.Add(addressPanel, 0, 1);

        // ── Row 2: Gap (visible separator) ──
        var gapPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.Gainsboro };
        _masterLayout.Controls.Add(gapPanel, 0, 2);

        // ── Row 3: Workspace (holds _splitV) ──
        _workspacePanel = new Panel { Dock = DockStyle.Fill };
        _masterLayout.Controls.Add(_workspacePanel, 0, 3);

        // ── Row 4: Status bar ──
        var statusPanel = new Panel { Dock = DockStyle.Fill, BackColor = Color.WhiteSmoke, Padding = new Padding(8, 6, 8, 6), Margin = Padding.Empty };
        _statusLabel = new Label
        {
            Text = "Ready",
            AutoSize = true,
            Dock = DockStyle.Left,
            Font = new Font("Segoe UI", 10F),
            TextAlign = ContentAlignment.MiddleLeft,
        };
        statusPanel.Controls.Add(_statusLabel);
        _masterLayout.Controls.Add(statusPanel, 0, 4);

        // ── Add master layout to form ──
        Controls.Add(_masterLayout);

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
                _activePaneIndex = 0;
                SetActivePane(0);

                // Re-constrain ExplorerBrowser native HWND to parent bounds
                for (var pi = 0; pi < 4; pi++)
                {
                    if (!_panes[pi].Visible) continue;
                    var b = _panes[pi].Browser;
                    if (b is null || !b.IsHandleCreated || b.Parent is null) continue;
                    b.Location = new Point(0, 0);
                    b.Size = b.Parent.ClientSize;
                    b.Refresh();
                }

                // Capture panel references for diagnostics (closure-safe)
                var r0 = _masterLayout.GetControlFromPosition(0, 0);
                var r1 = _masterLayout.GetControlFromPosition(0, 1);
                var r2 = _masterLayout.GetControlFromPosition(0, 2);
                var r3 = _masterLayout.GetControlFromPosition(0, 3);
                var r4 = _masterLayout.GetControlFromPosition(0, 4);
                var diag = $"--- Layout Bounds ---{Environment.NewLine}masterLayout: {_masterLayout.Bounds}{Environment.NewLine}Row 0 menu:    T={r0?.Top} B={r0?.Bottom} H={r0?.Height}{Environment.NewLine}Row 1 address: T={r1?.Top} B={r1?.Bottom} H={r1?.Height}{Environment.NewLine}Row 2 gap:     T={r2?.Top} B={r2?.Bottom} H={r2?.Height}{Environment.NewLine}Row 3 workspace: T={_workspacePanel.Top} B={_workspacePanel.Bottom} H={_workspacePanel.Height}{Environment.NewLine}  _splitV (rel): T={_splitV?.Top} B={_splitV?.Bottom} H={_splitV?.Height}{Environment.NewLine}  _splitV (abs): T={_masterLayout.Top + _workspacePanel.Top + (_splitV?.Top ?? 0)}{Environment.NewLine}Row 4 status: T={r4?.Top} B={r4?.Bottom} H={r4?.Height}{Environment.NewLine}Form client: {ClientSize}";
                for (var pi = 0; pi < 4; pi++)
                {
                    if (!_panes[pi].Visible) continue;
                    var pc = _panes[pi];
                    diag += $"{Environment.NewLine}Pane[{pi}] Ctrls={pc.Controls.Count} T={pc.Top} B={pc.Bottom} H={pc.Height}";
                    if (pc.Controls.Count > 0)
                    {
                        var sc = pc.Controls[0];
                        diag += $"  [0]={sc.GetType().Name} T={sc.Top} B={sc.Bottom}";
                        if (sc is SplitContainer s)
                        {
                            diag += $"  P1.ctrls={s.Panel1.Controls.Count} P2.ctrls={s.Panel2.Controls.Count}";
                            if (s.Panel1.Controls.Count > 0) diag += $"  P1[0]={s.Panel1.Controls[0].GetType().Name}";
                            if (s.Panel2.Controls.Count > 0) diag += $"  P2[0]={s.Panel2.Controls[0].GetType().Name}";
                        }
                    }
                }
                try { File.WriteAllText(Path.Combine(Path.GetTempPath(), "explorer_layout_diag.txt"), diag); } catch { }
                Debug.WriteLine(diag);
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

    // ── Active pane system ──

    private void SetActivePane(int index)
    {
        if (index == _activePaneIndex && _wrapperPanels[index].BackColor == ActiveBorder)
            return;
        _activePaneIndex = index;
        for (var i = 0; i < 4; i++)
        {
            if (!_panes[i].Visible) continue;
            _wrapperPanels[i].BackColor = i == index ? ActiveBorder : InactiveBorder;
        }
        UpdateAddressBar();
    }

    private void TrackPaneFocus(PaneControl pane, int index)
    {
        foreach (Control c in GetAllControls(pane))
        {
            c.Enter += (_, _) => SetActivePane(index);
            c.MouseDown += (_, _) => SetActivePane(index);
        }
    }

    private static IEnumerable<Control> GetAllControls(Control parent)
    {
        foreach (Control c in parent.Controls)
        {
            yield return c;
            foreach (var child in GetAllControls(c))
                yield return child;
        }
    }

    // ── Per-pane navigation ──

    private void DoPaneBack(int idx)
    {
        try { _panes[idx].Browser.NavigateBack(); }
        catch { }
        UpdatePaneNavState(idx);
    }

    private void DoPaneForward(int idx)
    {
        try { _panes[idx].Browser.NavigateForward(); }
        catch { }
        UpdatePaneNavState(idx);
    }

    private void DoPaneUp(int idx)
    {
        try
        {
            var cur = _panes[idx].CurrentPath;
            if (string.IsNullOrEmpty(cur)) return;
            var parent = Directory.GetParent(cur);
            if (parent == null) return;
            _panes[idx].NavigateToPath(parent.FullName);
        }
        catch { }
        UpdatePaneNavState(idx);
    }

    private void DoPaneRefresh(int idx)
    {
        try
        {
            var cur = _panes[idx].CurrentPath;
            if (!string.IsNullOrEmpty(cur))
                _panes[idx].NavigateToPath(cur);
        }
        catch { }
        UpdatePaneNavState(idx);
    }

    private void UpdatePaneNavState(int idx)
    {
        if (idx == _activePaneIndex)
            UpdateAddressBar();
    }

    private void UpdateAddressBar()
    {
        var path = _panes[_activePaneIndex].CurrentPath;
        _addressLabel.Text = string.IsNullOrEmpty(path)
            ? "  \uD83D\uDCC1 "
            : $"  \uD83D\uDCC1  {PaneControl.GetFriendlyName(path)}";
    }
    // ── Layout ──

    private void RebuildLayout()
    {
        if (_splitV != null)
        {
            _splitV.Panel1.Controls.Clear();
            _splitV.Panel2.Controls.Clear();
            _workspacePanel.Controls.Remove(_splitV);
            _splitV.Dispose();
            _splitV = null;
        }
        if (_splitH1 != null)
        {
            _splitH1.Panel1.Controls.Clear();
            _splitH1.Panel2.Controls.Clear();
            _splitH1.Dispose();
            _splitH1 = null;
        }
        if (_splitH2 != null)
        {
            _splitH2.Panel1.Controls.Clear();
            _splitH2.Panel2.Controls.Clear();
            _splitH2.Dispose();
            _splitH2 = null;
        }

        if (_paneCount == 2)
        {
            _splitV = new SplitContainer { Dock = DockStyle.Fill, SplitterWidth = 5 };
            _splitV.SplitterMoved += (_, _) => _profiles.SplitterV = _splitV.SplitterDistance;
            _splitV.Panel1.Controls.Add(_wrapperPanels[0]);
            _splitV.Panel2.Controls.Add(_wrapperPanels[1]);
            _workspacePanel.Controls.Add(_splitV);
            if (_afterInit) ApplySplitterDefaults();
        }
        else
        {
            _splitV = new SplitContainer { Dock = DockStyle.Fill, SplitterWidth = 5 };
            _splitV.SplitterMoved += (_, _) => _profiles.SplitterV = _splitV.SplitterDistance;

            _splitH1 = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, SplitterWidth = 5 };
            _splitH1.SplitterMoved += (_, _) => _profiles.SplitterH1 = _splitH1.SplitterDistance;
            _splitH1.Panel1.Controls.Add(_wrapperPanels[0]);
            _splitH1.Panel2.Controls.Add(_wrapperPanels[2]);

            _splitH2 = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, SplitterWidth = 5 };
            _splitH2.SplitterMoved += (_, _) => _profiles.SplitterH2 = _splitH2.SplitterDistance;
            _splitH2.Panel1.Controls.Add(_wrapperPanels[1]);
            _splitH2.Panel2.Controls.Add(_wrapperPanels[3]);

            _splitV.Panel1.Controls.Add(_splitH1);
            _splitV.Panel2.Controls.Add(_splitH2);
            _workspacePanel.Controls.Add(_splitV);
            if (_afterInit) ApplySplitterDefaults();
        }
    }

    private void SetPaneCount(int count)
    {
        _paneCount = count;
        for (var i = 0; i < 4; i++)
            _panes[i].Visible = i < count;
        RebuildLayout();
        for (var i = 0; i < _paneCount; i++)
            _panes[i].ApplyDefaultSplit();
    }

    // ── Splitter ──

    private void ApplyLayoutDefaults() => ApplySplitterDefaults();

    private void ApplySplitterDefaults()
    {
        if (_splitV == null) return;
        try { _splitV.Panel1MinSize = 150; _splitV.Panel2MinSize = 150; } catch { }
        TrySetSplitter(_splitV, _splitV.Width / 2);
        if (_splitH1 != null)
        {
            try { _splitH1.Panel1MinSize = 100; _splitH1.Panel2MinSize = 100; } catch { }
            TrySetSplitter(_splitH1, _splitH1.Height / 2);
        }
        if (_splitH2 != null)
        {
            try { _splitH2.Panel1MinSize = 100; _splitH2.Panel2MinSize = 100; } catch { }
            TrySetSplitter(_splitH2, _splitH2.Height / 2);
        }
    }

    private static void TrySetSplitter(SplitContainer sc, int dist)
    {
        var len = sc.Orientation == Orientation.Vertical ? sc.Width : sc.Height;
        if (len <= 0) return;
        try { sc.SplitterDistance = Math.Max(sc.Panel1MinSize, Math.Min(dist, len - sc.Panel2MinSize)); } catch { }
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
        TrySetSplitter(sc, saved);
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
        if (_profiles.WindowMax) WindowState = FormWindowState.Maximized;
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
        try { RestoreWorkspace(); RestoreSplitterPositions(); }
        catch (Exception ex) { Debug.WriteLine($"LoadProfile: {ex.Message}"); SetPaneCount(2); }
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
        _activePaneIndex = 0;
        SetActivePane(0);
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
            using var doc = JsonDocument.Parse(File.ReadAllText(ConfigPath));
            var root = doc.RootElement;

            if (root.TryGetProperty("names", out var n))
                Names = n.EnumerateArray().Select(x => x.GetString() ?? "").ToArray();

            if (root.TryGetProperty("profiles", out var p))
                Profiles = p.EnumerateArray().Select(x => new ProfileData
                {
                    Name = x.GetProperty("name").GetString() ?? "",
                    Folders = x.GetProperty("folders").EnumerateArray().Select(f => f.GetString() ?? "").ToArray(),
                    PaneCount = x.TryGetProperty("panes", out var pc) ? pc.GetInt32() : 2,
                }).ToList();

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

    private void SaveAll()
    {
        var dir = Path.GetDirectoryName(ConfigPath);
        if (dir != null) Directory.CreateDirectory(dir);
        File.WriteAllText(ConfigPath, JsonSerializer.Serialize(new
        {
            names = Names,
            profiles = Profiles.Select(p => new { p.Name, folders = p.Folders, panes = p.PaneCount }),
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
