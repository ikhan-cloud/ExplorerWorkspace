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
    private readonly Panel[] _navBars = new Panel[4];
    private readonly Button[] _navBtnBack = new Button[4];
    private readonly Button[] _navBtnForward = new Button[4];
    private readonly Button[] _navBtnUp = new Button[4];
    private readonly Button[] _navBtnRefresh = new Button[4];
    private readonly Label[] _navLabels = new Label[4];
    private SplitContainer? _splitV;
    private SplitContainer? _splitH1;
    private SplitContainer? _splitH2;
    private int _paneCount = 2;
    private int _activePaneIndex;
    private bool _afterInit;
    private readonly ToolStripComboBox _wsCombo;
    private readonly ToolStripLabel _addressLabel;
    private readonly WorkspaceProfiles _profiles;

    private static readonly Color ActiveBorder = ColorTranslator.FromHtml("#2E5C8A");
    private static readonly Color InactiveBorder = ColorTranslator.FromHtml("#E0E0E0");
    private static readonly Color NavBarBack = Color.FromArgb(248, 248, 248);
    private const int BorderPad = 3;

    public Form1()
    {
        _profiles = new WorkspaceProfiles();
        _profiles.Load();

        Text = "Explorer Workspace";
        Size = new Size(1280, 800);
        MinimumSize = new Size(600, 400);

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

            _navBars[i] = new Panel
            {
                Dock = DockStyle.Top,
                Height = 28,
                BackColor = NavBarBack,
            };
            var flow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                Padding = new Padding(2, 2, 0, 2),
            };

            _navBtnBack[i] = new Button { Text = "\u25C0", Width = 26, Height = 22, FlatStyle = FlatStyle.Flat };
            _navBtnForward[i] = new Button { Text = "\u25B6", Width = 26, Height = 22, FlatStyle = FlatStyle.Flat };
            _navBtnUp[i] = new Button { Text = "\u2191", Width = 26, Height = 22, FlatStyle = FlatStyle.Flat };
            _navBtnRefresh[i] = new Button { Text = "\u21BB", Width = 26, Height = 22, FlatStyle = FlatStyle.Flat };
            _navLabels[i] = new Label
            {
                AutoSize = true,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(4, 0, 0, 0),
                Text = "",
            };

            flow.Controls.AddRange(new Control[] { _navBtnBack[i], _navBtnForward[i], _navBtnUp[i], _navBtnRefresh[i], _navLabels[i] });
            _navBars[i].Controls.Add(flow);

            var tlp = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                GrowStyle = TableLayoutPanelGrowStyle.FixedSize,
            };
            tlp.RowStyles.Clear();
            tlp.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            tlp.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            tlp.Controls.Add(_navBars[i], 0, 0);
            tlp.Controls.Add(_panes[i], 0, 1);
            _wrapperPanels[i].Controls.Add(tlp);

            _panes[i].Browser.PaneVisibility.Preview = Vanara.Windows.Forms.PaneVisibilityState.Hide;

            var idx = i;
            _panes[i].Enter += (_, _) => SetActivePane(idx);
            _panes[i].MouseDown += (_, _) => SetActivePane(idx);
            _panes[i].FolderNavigated += _ => UpdatePaneNavState(idx);
            TrackPaneFocus(_panes[i], idx);
            TrackNavFocus(i, idx);
        }

        for (var i = 0; i < 4; i++)
        {
            var idx = i;
            _navBtnBack[i].Click += (_, _) => DoPaneBack(idx);
            _navBtnForward[i].Click += (_, _) => DoPaneForward(idx);
            _navBtnUp[i].Click += (_, _) => DoPaneUp(idx);
            _navBtnRefresh[i].Click += (_, _) => DoPaneRefresh(idx);
        }

        // ── Ribbon (simplified) ──
        var ribbon = new ToolStrip { AutoSize = false, Height = 30 };

        var fileBtn = new ToolStripDropDownButton("File");
        fileBtn.DropDownItems.Add("Exit", null, (_, _) => Close());
        ribbon.Items.Add(fileBtn);

        var wsLabel = new ToolStripLabel("  Workspace:");
        ribbon.Items.Add(wsLabel);

        _wsCombo = new ToolStripComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200 };
        _wsCombo.SelectedIndexChanged += (_, _) => LoadProfile();
        ribbon.Items.Add(_wsCombo);

        ribbon.Items.Add(new ToolStripSeparator());

        var btn2 = new ToolStripButton("2 Pane");
        btn2.Click += (_, _) => SetPaneCount(2);
        ribbon.Items.Add(btn2);

        var btn4 = new ToolStripButton("4 Pane");
        btn4.Click += (_, _) => SetPaneCount(4);
        ribbon.Items.Add(btn4);

        // ── Address Bar (added first so Ribbon gets Y=0) ──
        var addressBar = new ToolStrip { AutoSize = false, Height = 26 };
        _addressLabel = new ToolStripLabel("  \uD83D\uDCC1 ");
        addressBar.Items.Add(_addressLabel);
        Controls.Add(addressBar);

        Controls.Add(ribbon);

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
                DumpLayout();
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

    private void TrackNavFocus(int paneIdx, int activeIdx)
    {
        foreach (Control c in GetAllControls(_navBars[paneIdx]))
            c.MouseDown += (_, _) => SetActivePane(activeIdx);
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
        if (!_panes[idx].Visible) return;
        try { _navBtnBack[idx].Enabled = _panes[idx].Browser.History.CanNavigateBackward; }
        catch { _navBtnBack[idx].Enabled = false; }
        try { _navBtnForward[idx].Enabled = _panes[idx].Browser.History.CanNavigateForward; }
        catch { _navBtnForward[idx].Enabled = false; }
        var path = _panes[idx].CurrentPath;
        _navBtnUp[idx].Enabled = !string.IsNullOrEmpty(path) && Directory.GetParent(path) != null;
        _navBtnRefresh[idx].Enabled = !string.IsNullOrEmpty(path);
        _navLabels[idx].Text = path;

        if (idx == _activePaneIndex)
            UpdateAddressBar();
    }

    private void UpdateAddressBar()
    {
        var path = _panes[_activePaneIndex].CurrentPath;
        _addressLabel.Text = string.IsNullOrEmpty(path) ? "  \uD83D\uDCC1 " : $"  \uD83D\uDCC1  {path}";
    }

    // ── Layout diagnostics ──

    private void DumpLayout()
    {
        var formH = ClientSize.Height;
        var formW = ClientSize.Width;
        var lines = new List<string>
        {
            "=== LAYOUT DIAGNOSTIC (all coords relative to Form1 client) ===",
            $"Form1  T=0 L=0 W={formW} H={formH} B={formH}",
        };
        foreach (Control c in Controls)
        {
            if (c is ToolStrip ribbon && ribbon.Items.Count > 0 && ribbon.Items[0].Text == "File")
                lines.Add($"Ribbon  pt=({c.Left},{c.Top}) sz=({c.Width}x{c.Height}) B={c.Bottom} Dock={c.Dock}");
            else if (c is ToolStrip addr)
                lines.Add($"AddrBar pt=({c.Left},{c.Top}) sz=({c.Width}x{c.Height}) B={c.Bottom} Dock={c.Dock}");
            else if (c == _splitV)
                lines.Add($"_splitV pt=({c.Left},{c.Top}) sz=({c.Width}x{c.Height}) B={c.Bottom} Dock={c.Dock}");
        }

        var r = Controls.OfType<ToolStrip>().FirstOrDefault(ts => ts.Items.Count > 0 && ts.Items[0].Text == "File");
        var a = Controls.OfType<ToolStrip>().FirstOrDefault(ts => ts.Items.Count > 0 && ts.Items[0] is ToolStripLabel && ts != r);

        lines.Add("");
        lines.Add("=== Stacking Order (Y-axis) ===");
        lines.Add($"  Y=0      Form1 top edge");
        lines.Add($"  Y={a?.Bottom ?? -1}     AddrBar.Bottom  (H={a?.Height ?? -1})");
        lines.Add($"  Y={r?.Bottom ?? -1}     Ribbon.Bottom   (H={r?.Height ?? -1})");
        lines.Add($"  Y={_splitV?.Top ?? -1}     _splitV.Top");

        if (_splitV != null && a != null)
            lines.Add($"  Gap check: _splitV.Top({_splitV.Top}) - AddrBar.Bottom({a.Bottom}) = {_splitV.Top - a.Bottom}px (expected 0)");
        if (_splitV != null && r != null)
            lines.Add($"  Gap check: _splitV.Top({_splitV.Top}) - Ribbon.Bottom({r.Bottom}) = {_splitV.Top - r.Bottom}px (expected 0)");

        lines.Add("");
        lines.Add("=== Wrapper / inner Panel children (parent-relative coords) ===");
        for (var i = 0; i < 4; i++)
        {
            if (!_panes[i].Visible) continue;
            var w = _wrapperPanels[i];
            var wr = w.DisplayRectangle;
            var tlp = w.Controls.Count > 0 ? w.Controls[0] as TableLayoutPanel : null;
            lines.Add($"  wrapper[{i}]  pt=({w.Left},{w.Top}) sz=({w.Width}x{w.Height}) B={w.Bottom} " +
                       $"DisplayRect=({wr.X},{wr.Y},{wr.Width}x{wr.Height}) Pad={w.Padding.All}");
            if (tlp != null)
            {
                var tr = tlp.DisplayRectangle;
                lines.Add($"    tlp[{i}]      pt=({tlp.Left},{tlp.Top}) sz=({tlp.Width}x{tlp.Height}) B={tlp.Bottom} " +
                           $"DisplayRect=({tr.X},{tr.Y},{tr.Width}x{tr.Height}) Cols={tlp.ColumnCount} Rows={tlp.RowCount}");
            }
            lines.Add($"      navBar[{i}]    pt=({_navBars[i].Left},{_navBars[i].Top}) sz=({_navBars[i].Width}x{_navBars[i].Height}) " +
                       $"B={_navBars[i].Bottom} H={_navBars[i].Height} Dock={_navBars[i].Dock}");
            lines.Add($"      pane[{i}]      pt=({_panes[i].Left},{_panes[i].Top}) sz=({_panes[i].Width}x{_panes[i].Height}) " +
                       $"B={_panes[i].Bottom} H={_panes[i].Height} Dock={_panes[i].Dock}");
            var pass = _panes[i].Top >= _navBars[i].Bottom;
            lines.Add($"      CHECK: pane.Top({_panes[i].Top}) >= navBar.Bottom({_navBars[i].Bottom}) ? {(pass ? "PASS" : "FAIL")}");
        }

        var dumpPath = Path.Combine(Path.GetTempPath(), "explorer_layout_dump.txt");
        File.WriteAllText(dumpPath, string.Join("\r\n", lines));
        Debug.WriteLine($"Layout dump written to {dumpPath}");
    }

    // ── Layout ──

    private void RebuildLayout()
    {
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
            _splitV.Panel1.Controls.Add(_wrapperPanels[0]);
            _splitV.Panel2.Controls.Add(_wrapperPanels[1]);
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
            _splitH1.Panel1.Controls.Add(_wrapperPanels[0]);
            _splitH1.Panel2.Controls.Add(_wrapperPanels[2]);

            _splitH2 = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, SplitterWidth = 5 };
            _splitH2.SplitterMoved += (_, _) => _profiles.SplitterH2 = _splitH2.SplitterDistance;
            _splitH2.Panel1.Controls.Add(_wrapperPanels[1]);
            _splitH2.Panel2.Controls.Add(_wrapperPanels[3]);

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
        for (var i = 0; i < 4; i++)
            _panes[i].Visible = i < count;
        RebuildLayout();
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
