using Vanara.Windows.Forms;
using Vanara.Windows.Shell;

namespace ExplorerWorkspace;

public class PaneControl : UserControl
{
    public ExplorerBrowser Browser { get; private set; }
    private readonly TreeView _treeView;
    private readonly SplitContainer _split;
    private ShellItem? _currentItem;
    private bool _suppressTreeSelect;

    public event Action<string>? FolderNavigated;

    public PaneControl()
    {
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
        Browser.PaneVisibility.Commands = PaneVisibilityState.Hide;
        Browser.ViewMode = ExplorerBrowserViewMode.Details;
        Browser.Navigated += BrowserNavigated;
        Browser.NavigationFailed += (_, e) => System.Diagnostics.Debug.WriteLine($"Nav failed: {e?.FailedLocation?.ParsingName}");
        _split.Panel2.Controls.Add(Browser);

        Controls.Add(_split);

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

    private void BrowserNavigated(object? sender, ExplorerBrowser.NavigatedEventArgs e)
    {
        var item = e?.NewLocation;
        if (item == null) return;
        _currentItem = item;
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

    public void ApplyDefaultSplit()
    {
        if (_split.Width <= 0) return;
        var target = (int)(_split.Width * 0.20);
        target = Math.Max(100, Math.Min(target, _split.Width - 350));
        try { _split.SplitterDistance = target; } catch { }
    }

    public string CurrentPath => _currentItem?.ParsingName ?? "";
}
