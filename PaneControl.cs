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
    private readonly Dictionary<string, int> _iconCache = new();
    private static readonly string ComputerFolderClsid = "::{20D04FE0-3AEA-1069-A2D8-08002B30309D}";
    private static readonly string NetworkFolderClsid = "::{F02C1A0D-BE21-4350-88B0-7367FC96EF3C}";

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
            ShowLines = false,
            ShowRootLines = false,
            Font = new Font("Segoe UI", 10.5F),
            ItemHeight = 26,
            HideSelection = false,
            BorderStyle = BorderStyle.None,
            ImageList = new ImageList { ColorDepth = ColorDepth.Depth32Bit, ImageSize = new Size(24, 24) },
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
            var path = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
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
        if (string.IsNullOrEmpty(path)) return;
        if (path.StartsWith("::"))
        {
            try { NavigateTo(new ShellItem(path)); } catch { }
            return;
        }
        if (Directory.Exists(path))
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
        _treeView.ImageList.Images.Clear();
        _iconCache.Clear();

        // ── User profile shortcut folders ──
        AddNode("Home", Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), true);
        AddNode("Desktop", Environment.GetFolderPath(Environment.SpecialFolder.Desktop), true);
        AddNode("Documents", Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), true);
        AddNode("Downloads", Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads"), true);
        AddNode("Pictures", Environment.GetFolderPath(Environment.SpecialFolder.MyPictures), true);
        AddNode("Music", Environment.GetFolderPath(Environment.SpecialFolder.MyMusic), true);
        AddNode("Videos", Environment.GetFolderPath(Environment.SpecialFolder.MyVideos), true);

        // ── This PC (virtual folder with drives) ──
        {
            var idx = CacheIcon(ComputerFolderClsid);
            var node = new TreeNode("This PC") { Tag = ComputerFolderClsid, ImageIndex = idx, SelectedImageIndex = idx };
            foreach (var drive in DriveInfo.GetDrives().Where(d => d.IsReady))
                node.Nodes.Add(CreateFileSystemNode(drive.Name.TrimEnd('\\'), drive.RootDirectory.FullName));
            _treeView.Nodes.Add(node);
        }

        // ── Network (virtual folder) ──
        {
            var idx = CacheIcon(NetworkFolderClsid);
            var node = new TreeNode("Network") { Tag = NetworkFolderClsid, ImageIndex = idx, SelectedImageIndex = idx };
            node.Nodes.Add(new TreeNode("")); // lazy placeholder
            _treeView.Nodes.Add(node);
        }
    }

    private void AddNode(string label, string path, bool addPlaceholder)
    {
        var idx = CacheIcon(path);
        var node = new TreeNode(label) { Tag = path, ImageIndex = idx, SelectedImageIndex = idx };
        if (addPlaceholder)
            node.Nodes.Add(new TreeNode(""));
        _treeView.Nodes.Add(node);
    }

    private TreeNode CreateFileSystemNode(string label, string path)
    {
        var idx = CacheIcon(path);
        var node = new TreeNode(label) { Tag = path, ImageIndex = idx, SelectedImageIndex = idx };
        node.Nodes.Add(new TreeNode(""));
        return node;
    }

    private int CacheIcon(string path)
    {
        if (_iconCache.TryGetValue(path, out var idx)) return idx;

        try
        {
            if (path.StartsWith("::"))
            {
                using var item = new ShellItem(path, true);
                var fi = item.FileInfo;
                if (fi != null)
                {
                    using var hIcon = fi.GetIcon(ShellIconType.Large);
                    _treeView.ImageList.Images.Add(hIcon is not null ? HIconToIcon(hIcon) : (Icon)SystemIcons.WinLogo.Clone());
                }
                else
                {
                    _treeView.ImageList.Images.Add((Icon)SystemIcons.WinLogo.Clone());
                }
            }
            else
            {
                using var hIcon = ShellImageList.GetSystemIcon(path, ShellImageSize.Large);
                _treeView.ImageList.Images.Add(hIcon is { IsInvalid: false }
                    ? HIconToIcon(hIcon)
                    : (Icon)SystemIcons.WinLogo.Clone());
            }
        }
        catch
        {
            _treeView.ImageList.Images.Add((Icon)SystemIcons.WinLogo.Clone());
        }

        idx = _treeView.ImageList.Images.Count - 1;
        _iconCache[path] = idx;
        return idx;
    }

    private static Icon HIconToIcon(Vanara.PInvoke.User32.SafeHICON hIcon)
    {
        var handle = hIcon.DangerousGetHandle();
        if (handle == IntPtr.Zero)
            return (Icon)SystemIcons.WinLogo.Clone();
        using var temp = Icon.FromHandle(handle);
        return (Icon)temp.Clone();
    }

    private void TreeBeforeExpand(object? sender, TreeViewCancelEventArgs e)
    {
        var node = e.Node;
        if (node == null) return;
        if (node.Nodes.Count != 1 || node.Nodes[0].Text != "") return;

        var tag = node.Tag as string;
        if (string.IsNullOrEmpty(tag) || tag.StartsWith("::")) return;

        node.Nodes.Clear();
        try
        {
            foreach (var dir in new DirectoryInfo(tag).GetDirectories())
            {
                try
                {
                    if ((dir.Attributes & FileAttributes.Hidden) == 0)
                        node.Nodes.Add(CreateFileSystemNode(dir.Name, dir.FullName));
                }
                catch { }
            }
        }
        catch { }
    }

    private void TreeAfterSelect(object? sender, TreeViewEventArgs e)
    {
        if (_suppressTreeSelect) return;
        var tag = e.Node?.Tag as string;
        if (string.IsNullOrEmpty(tag)) return;

        if (tag.StartsWith("::"))
        {
            NavigateToVirtualFolder(tag);
            return;
        }
        if (Directory.Exists(tag))
            NavigateTo(new ShellItem(tag));
    }

    private void NavigateToVirtualFolder(string clsid)
    {
        if (string.Equals(clsid, ComputerFolderClsid, StringComparison.OrdinalIgnoreCase) ||
            string.Equals(clsid, NetworkFolderClsid, StringComparison.OrdinalIgnoreCase))
        {
            try { NavigateTo(new ShellItem(clsid)); } catch { }
            return;
        }
        try { NavigateTo(new ShellItem(clsid)); } catch { }
    }

    private void SelectTreeItem(ShellItem item)
    {
        _suppressTreeSelect = true;
        try
        {
            var path = item.ParsingName ?? "";

            // Virtual folder matching by CLSID
            if (path.StartsWith("::"))
            {
                foreach (TreeNode node in GetAllNodes(_treeView.Nodes))
                {
                    if (node.Tag is string tag && tag.StartsWith("::") &&
                        string.Equals(tag, path, StringComparison.OrdinalIgnoreCase))
                    {
                        node.EnsureVisible();
                        _treeView.SelectedNode = node;
                        return;
                    }
                }
            }

            // Prefix matching for file system paths
            TreeNode? best = null;
            var bestLen = 0;
            foreach (TreeNode node in GetAllNodes(_treeView.Nodes))
            {
                var p = node.Tag as string;
                if (p != null && !p.StartsWith("::") &&
                    path.StartsWith(p, StringComparison.OrdinalIgnoreCase) && p.Length > bestLen)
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

    public static string GetFriendlyName(string path)
    {
        if (string.IsNullOrEmpty(path)) return path;
        if (path.StartsWith("::"))
        {
            if (path.Contains("20D04FE0-3AEA-1069-A2D8-08002B30309D", StringComparison.OrdinalIgnoreCase))
                return "This PC";
            if (path.Contains("F02C1A0D-BE21-4350-88B0-7367FC96EF3C", StringComparison.OrdinalIgnoreCase))
                return "Network";
            return path;
        }
        return path;
    }
}
