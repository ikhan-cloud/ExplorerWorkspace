using Vanara.Windows.Forms;
using Vanara.Windows.Shell;

namespace ExplorerWorkspace;

public class PaneControl : UserControl
{
    public ExplorerBrowser Browser { get; private set; }
    private readonly TreeView _treeView;
    private readonly SplitContainer _split;
    private readonly Button _btnBack, _btnForward, _btnUp, _btnHome, _btnRefresh;
    private readonly FlowLayoutPanel _breadcrumb;
    private readonly TextBox _addressEdit;
    private readonly TextBox _searchBox;
    private ShellItem? _currentItem;
    private bool _suppressTreeSelect;

    public event Action<string>? FolderNavigated;

    public PaneControl()
    {
        _btnBack = new Button { Text = "\u25C0", Width = 26, Height = 26, FlatStyle = FlatStyle.Flat, TabStop = false };
        _btnForward = new Button { Text = "\u25B6", Width = 26, Height = 26, FlatStyle = FlatStyle.Flat, TabStop = false };
        _btnUp = new Button { Text = "\u25B2", Width = 26, Height = 26, FlatStyle = FlatStyle.Flat, TabStop = false };
        _btnHome = new Button { Text = "\u2302", Width = 26, Height = 26, FlatStyle = FlatStyle.Flat, TabStop = false };
        _btnRefresh = new Button { Text = "\u21BB", Width = 26, Height = 26, FlatStyle = FlatStyle.Flat, TabStop = false };
        _btnBack.Enabled = false;
        _btnForward.Enabled = false;

        _btnBack.Click += (_, _) => { Browser.NavigateBack(); UpdateNavButtons(); };
        _btnForward.Click += (_, _) => { Browser.NavigateForward(); UpdateNavButtons(); };
        _btnUp.Click += (_, _) => NavigateUp();
        _btnHome.Click += (_, _) => NavigateHome();
        _btnRefresh.Click += (_, _) => RefreshBrowser();

        var navFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Left,
            Width = 135,
            Height = 30,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
        };
        navFlow.Controls.AddRange(new Control[] { _btnBack, _btnForward, _btnUp, _btnHome, _btnRefresh });

        _searchBox = new TextBox
        {
            Width = 160,
            Dock = DockStyle.Right,
            Font = new Font("Segoe UI", 9F),
        };
        _searchBox.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter) PerformSearch();
        };

        _addressEdit = new TextBox
        {
            Dock = DockStyle.Fill,
            Visible = false,
            Font = new Font("Segoe UI", 9F),
        };
        _addressEdit.KeyDown += (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                var path = _addressEdit.Text.Trim();
                if (Directory.Exists(path))
                    NavigateTo(new ShellItem(path));
                ShowBreadcrumb();
                e.SuppressKeyPress = true;
            }
            else if (e.KeyCode == Keys.Escape)
            {
                ShowBreadcrumb();
                e.SuppressKeyPress = true;
            }
        };
        _addressEdit.LostFocus += (_, _) => ShowBreadcrumb();

        _breadcrumb = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = new Padding(4, 2, 4, 0),
        };
        _breadcrumb.Click += (_, _) => ShowAddressEdit();

        var header = new Panel { Height = 30, Dock = DockStyle.Top };
        header.Controls.AddRange(new Control[] { _searchBox, _addressEdit, _breadcrumb, navFlow });

        _split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            SplitterWidth = 4,
        };

        _treeView = new TreeView
        {
            Dock = DockStyle.Fill,
            ShowLines = true,
            Font = new Font("Segoe UI", 9F),
            HideSelection = false,
            BorderStyle = BorderStyle.None,
        };
        _treeView.BeforeExpand += TreeBeforeExpand;
        _treeView.AfterSelect += TreeAfterSelect;
        _split.Panel1.Controls.Add(_treeView);

        Browser = new ExplorerBrowser
        {
            Dock = DockStyle.Fill,
            AlwaysNavigate = true,
            NoPersistViewState = true,
            ContentFlags = ExplorerBrowserContentSectionOptions.NoHeaderInAllViews |
                           ExplorerBrowserContentSectionOptions.NoBrowserViewState,
        };
        Browser.PaneVisibility.Navigation = PaneVisibilityState.Hide;
        Browser.ViewMode = ExplorerBrowserViewMode.Details;
        Browser.Navigated += BrowserNavigated;
        Browser.NavigationFailed += (_, e) => System.Diagnostics.Debug.WriteLine($"Nav failed: {e?.FailedLocation?.ParsingName}");
        _split.Panel2.Controls.Add(Browser);

        Controls.AddRange(new Control[] { _split, header });

        PopulateTree();

        HandleCreated += (_, _) =>
        {
            var path = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
            var item = new ShellItem(path);
            NavigateTo(item);
        };
    }

    public void NavigateTo(ShellItem item)
    {
        if (item == null) return;
        _currentItem = item;
        Browser.Navigate(item);
        UpdateBreadcrumb(item);
        UpdateNavButtons();
        SelectTreeItem(item);
        if (item.ParsingName is not null)
            FolderNavigated?.Invoke(item.ParsingName);
    }

    public void NavigateToPath(string path)
    {
        if (!string.IsNullOrEmpty(path) && Directory.Exists(path))
            NavigateTo(new ShellItem(path));
    }

    private void NavigateUp()
    {
        if (_currentItem == null) return;
        try
        {
            var parent = _currentItem.Parent;
            if (parent != null) NavigateTo(parent);
        }
        catch { }
    }

    private void NavigateHome()
    {
        var home = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
        NavigateTo(new ShellItem(home));
    }

    private void RefreshBrowser()
    {
        if (_currentItem == null) return;
        var path = _currentItem.ParsingName;
        if (string.IsNullOrEmpty(path)) return;
        Browser.AlwaysNavigate = true;
        Browser.Navigate(new ShellItem(path));
        Browser.AlwaysNavigate = false;
    }

    private void PerformSearch()
    {
        var query = _searchBox.Text.Trim();
        if (string.IsNullOrEmpty(query) || _currentItem == null) return;
        var path = _currentItem.ParsingName;
        if (string.IsNullOrEmpty(path)) return;
        Browser.AlwaysNavigate = true;
        Browser.Navigate(new ShellItem(path));
        Browser.AlwaysNavigate = false;
    }

    private void UpdateNavButtons()
    {
        _btnBack.Enabled = Browser.History.CanNavigateBackward;
        _btnForward.Enabled = Browser.History.CanNavigateForward;
    }

    private void UpdateBreadcrumb(ShellItem item)
    {
        _breadcrumb.Controls.Clear();
        var segments = new List<ShellItem>();
        var cur = item;
        while (cur != null)
        {
            segments.Insert(0, cur);
            try { cur = cur.Parent; } catch { break; }
        }
        foreach (var seg in segments)
        {
            if (_breadcrumb.Controls.Count > 0)
            {
                _breadcrumb.Controls.Add(new Label
                {
                    Text = "\u203A",
                    AutoSize = true,
                    Padding = new Padding(3, 0, 3, 0),
                    ForeColor = Color.Gray,
                });
            }
            var lbl = new LinkLabel
            {
                Text = seg.Name,
                AutoSize = true,
                LinkColor = Color.FromArgb(32, 32, 32),
                ActiveLinkColor = Color.DodgerBlue,
                VisitedLinkColor = Color.FromArgb(32, 32, 32),
                LinkBehavior = LinkBehavior.HoverUnderline,
            };
            var captured = seg;
            lbl.LinkClicked += (_, _) => NavigateTo(captured);
            _breadcrumb.Controls.Add(lbl);
        }
        _addressEdit.Text = item.ParsingName ?? "";
    }

    private void ShowAddressEdit()
    {
        _breadcrumb.Visible = false;
        _addressEdit.Visible = true;
        _addressEdit.Focus();
        _addressEdit.SelectAll();
    }

    private void ShowBreadcrumb()
    {
        _addressEdit.Visible = false;
        _breadcrumb.Visible = true;
    }

    private void BrowserNavigated(object? sender, ExplorerBrowser.NavigatedEventArgs e)
    {
        var item = e?.NewLocation;
        if (item == null) return;
        _currentItem = item;
        UpdateBreadcrumb(item);
        UpdateNavButtons();
        SelectTreeItem(item);
        if (item.ParsingName is not null)
            FolderNavigated?.Invoke(item.ParsingName);
    }

    public void PopulateTree()
    {
        _treeView.Nodes.Clear();
        var desktop = new TreeNode("Desktop") { Tag = "Desktop" };
        _treeView.Nodes.Add(desktop);

        foreach (var drive in DriveInfo.GetDrives().Where(d => d.IsReady))
        {
            var node = new TreeNode(drive.Name.TrimEnd('\\')) { Tag = drive.RootDirectory.FullName };
            node.Nodes.Add(new TreeNode(""));
            desktop.Nodes.Add(node);
        }

        var docs = new TreeNode("Documents") { Tag = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments) };
        docs.Nodes.Add(new TreeNode(""));
        desktop.Nodes.Add(docs);

        var downloads = new TreeNode("Downloads") { Tag = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads") };
        downloads.Nodes.Add(new TreeNode(""));
        desktop.Nodes.Add(downloads);

        desktop.Expand();
    }

    private void TreeBeforeExpand(object? sender, TreeViewCancelEventArgs e)
    {
        var node = e.Node;
        if (node == null) return;
        if (node.Nodes.Count != 1 || node.Nodes[0].Text != "") return;
        node.Nodes.Clear();
        var path = node.Tag as string;
        if (string.IsNullOrEmpty(path) || path == "Desktop") return;
        try
        {
            foreach (var dir in new DirectoryInfo(path).GetDirectories())
            {
                try
                {
                    if ((dir.Attributes & FileAttributes.Hidden) == 0)
                    {
                        var child = new TreeNode(dir.Name) { Tag = dir.FullName };
                        child.Nodes.Add(new TreeNode(""));
                        node.Nodes.Add(child);
                    }
                }
                catch { }
            }
        }
        catch { }
    }

    private void TreeAfterSelect(object? sender, TreeViewEventArgs e)
    {
        if (_suppressTreeSelect) return;
        var path = e.Node?.Tag as string;
        if (!string.IsNullOrEmpty(path) && Directory.Exists(path))
            NavigateTo(new ShellItem(path));
    }

    private void SelectTreeItem(ShellItem item)
    {
        _suppressTreeSelect = true;
        try
        {
            var path = item.ParsingName ?? "";
            TreeNode? best = null;
            var bestLen = 0;
            foreach (TreeNode node in GetAllNodes(_treeView.Nodes))
            {
                var p = node.Tag as string;
                if (p != null && path.StartsWith(p, StringComparison.OrdinalIgnoreCase) && p.Length > bestLen)
                {
                    best = node;
                    bestLen = p.Length;
                }
            }
            if (best != null)
            {
                best.EnsureVisible();
                _treeView.SelectedNode = best;
            }
        }
        finally { _suppressTreeSelect = false; }
    }

    private static IEnumerable<TreeNode> GetAllNodes(TreeNodeCollection nodes)
    {
        foreach (TreeNode node in nodes)
        {
            yield return node;
            foreach (var child in GetAllNodes(node.Nodes))
                yield return child;
        }
    }

    public string CurrentPath => _currentItem?.ParsingName ?? "";
}
