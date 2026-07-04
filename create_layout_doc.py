from pathlib import Path
from openpyxl import Workbook
from openpyxl.styles import Font, PatternFill, Border, Side, Alignment
from openpyxl.utils import get_column_letter

OUT = Path(r"C:\Users\iasta\Desktop\ExplorerWorkspace\layout_documentation.xlsx")

wb = Workbook()

# ── Colors ──
DARK = "1B2A4A"
BLUE = "2E5C8A"
TEAL = "00A896"
GRAY = "F0F2F5"
WHITE = "FFFFFF"
HDR_FONT = Font(bold=True, color=WHITE, size=11)
HDR_FILL = PatternFill("solid", fgColor=DARK)
SUB_FILL = PatternFill("solid", fgColor=GRAY)
SUB_FONT = Font(bold=True, color=DARK, size=10)
BODY_FONT = Font(size=10)
THIN = Border(
    left=Side(style="thin", color=DARK),
    right=Side(style="thin", color=DARK),
    top=Side(style="thin", color=DARK),
    bottom=Side(style="thin", color=DARK),
)

def style_header(ws, row, max_col):
    for c in range(1, max_col + 1):
        cell = ws.cell(row=row, column=c)
        cell.font = HDR_FONT
        cell.fill = HDR_FILL
        cell.alignment = Alignment(horizontal="center", vertical="center")
        cell.border = THIN

def style_row(ws, row, max_col, fill=None):
    for c in range(1, max_col + 1):
        cell = ws.cell(row=row, column=c)
        cell.font = BODY_FONT
        cell.border = THIN
        if fill:
            cell.fill = fill

def style_sub(ws, row, max_col):
    for c in range(1, max_col + 1):
        cell = ws.cell(row=row, column=c)
        cell.font = SUB_FONT
        cell.fill = SUB_FILL
        cell.border = THIN

# ══════════════════════════════════════════════
# Sheet 1: Form1 Structure Tree
# ══════════════════════════════════════════════
ws1 = wb.active
ws1.title = "Form1 Structure"
HEADERS1 = ["Level", "Control Name", "Type", "Parent", "Dock", "Height (px)", "Width (px)", "X", "Y", "Visible", "% of Form Height", "Notes"]
ws1.column_dimensions["A"].width = 8
ws1.column_dimensions["B"].width = 24
ws1.column_dimensions["C"].width = 20
ws1.column_dimensions["D"].width = 20
ws1.column_dimensions["E"].width = 10
ws1.column_dimensions["F"].width = 12
ws1.column_dimensions["G"].width = 12
ws1.column_dimensions["H"].width = 8
ws1.column_dimensions["I"].width = 8
ws1.column_dimensions["J"].width = 10
ws1.column_dimensions["K"].width = 16
ws1.column_dimensions["L"].width = 40
ws1.append(HEADERS1)
style_header(ws1, 1, len(HEADERS1))

DATA1 = [
    # (level, name, type, parent, dock, h, w, x, y, vis, pct, notes)
    ("1", "Form1", "Form", "—", "—", "800", "1280", "0", "0", "True", "100%", "Main window — client area 1280x800"),
    ("  1.1", "ribbon", "ToolStrip", "Form1", "Top", "70", "1280", "0", "0", "True", "8.75%", "Menu + nav buttons: File, Home, View, Back, Forward, Up, Refresh, Workspace, 2 Pane, 4 Pane"),
    ("    1.1.1", "File ▼", "ToolStripDropDownButton", "ribbon", "—", "—", "—", "—", "—", "True", "—", "Contains Exit"),
    ("    1.1.2", "Home", "ToolStripButton", "ribbon", "—", "—", "—", "—", "—", "True", "—", ""),
    ("    1.1.3", "View", "ToolStripButton", "ribbon", "—", "—", "—", "—", "—", "True", "—", ""),
    ("    1.1.4", "Separator", "ToolStripSeparator", "ribbon", "—", "—", "—", "—", "—", "True", "—", "Visual divider"),
    ("    1.1.5", "Back", "ToolStripButton", "ribbon", "—", "—", "—", "—", "—", "True", "—", "Not yet wired"),
    ("    1.1.6", "Forward", "ToolStripButton", "ribbon", "—", "—", "—", "—", "—", "True", "—", "Not yet wired"),
    ("    1.1.7", "Up", "ToolStripButton", "ribbon", "—", "—", "—", "—", "—", "True", "—", "Not yet wired"),
    ("    1.1.8", "Refresh", "ToolStripButton", "ribbon", "—", "—", "—", "—", "—", "True", "—", "Not yet wired"),
    ("    1.1.9", "Separator", "ToolStripSeparator", "ribbon", "—", "—", "—", "—", "—", "True", "—", "Visual divider"),
    ("    1.1.10", "Workspace:", "ToolStripLabel", "ribbon", "—", "—", "—", "—", "—", "True", "—", "Label"),
    ("    1.1.11", "_wsCombo", "ToolStripComboBox", "ribbon", "—", "—", "200", "—", "—", "True", "—", "Workspace profile selector"),
    ("    1.1.12", "Separator", "ToolStripSeparator", "ribbon", "—", "—", "—", "—", "—", "True", "—", "Visual divider"),
    ("    1.1.13", "2 Pane", "ToolStripButton", "ribbon", "—", "—", "—", "—", "—", "True", "—", "Switch to 2-pane layout"),
    ("    1.1.14", "4 Pane", "ToolStripButton", "ribbon", "—", "—", "—", "—", "—", "True", "—", "Switch to 4-pane layout"),
    ("  1.2", "addressBar", "ToolStrip", "Form1", "Top", "70", "1280", "0", "70", "True", "8.75%", "Address bar: shows current folder path"),
    ("    1.2.1", "_addressLabel", "ToolStripLabel", "addressBar", "—", "—", "—", "—", "—", "True", "—", "📁 C:\\Users\\iasta\\..."),
    ("  1.3", "_splitV", "SplitContainer", "Form1", "Fill", "660", "1280", "0", "140", "True", "82.5%", "Vertical split — contains 2 or 4 panes"),
    ("    1.3.1", "Panel1 (Left)", "SplitterPanel", "_splitV", "Fill", "660", "~640", "0", "0", "True", "50% of remaining W", "Contains PaneControl[0]"),
    ("      1.3.1.1", "_panes[0]", "PaneControl", "Panel1", "Fill", "660", "~640", "0", "0", "True", "100%", "Left pane — navigates independently"),
    ("        1.3.1.1.1", "_split", "SplitContainer", "_panes[0]", "Fill", "660", "~640", "0", "0", "True", "100%", "Inner split: TreeView | ExplorerBrowser"),
    ("          1.3.1.1.1.1", "Panel1 (Nav)", "SplitterPanel", "_split", "Fill", "660", "~318", "0", "0", "True", "~50% of pane", "Contains TreeView"),
    ("            1.3.1.1.1.1.1", "_treeView", "TreeView", "Panel1", "Fill", "660", "~318", "0", "0", "True", "100%", "Navigation pane — folder tree (Desktop, C:, D:, Documents, Downloads)"),
    ("          1.3.1.1.1.2", "Panel2 (Content)", "SplitterPanel", "_split", "Fill", "660", "~318", "~322", "0", "True", "~50% of pane", "Contains ExplorerBrowser"),
    ("            1.3.1.1.1.2.1", "Browser[0]", "ExplorerBrowser", "Panel2", "Fill", "660", "~318", "0", "0", "True", "100%", "Native file list — Details view, no command bar, no navigation pane"),
    ("    1.3.2", "Panel2 (Right)", "SplitterPanel", "_splitV", "Fill", "660", "~635", "~645", "0", "True", "50% of remaining W", "Contains PaneControl[1]"),
    ("      1.3.2.1", "_panes[1]", "PaneControl", "Panel2", "Fill", "660", "~635", "0", "0", "True", "100%", "Right pane — same structure as left"),
]

for i, row in enumerate(DATA1, 2):
    for j, val in enumerate(row, 1):
        ws1.cell(row=i, column=j, value=val)
    style_row(ws1, i, len(HEADERS1))
    level = str(row[0]).strip()
    if level in ("1",):
        style_sub(ws1, i, len(HEADERS1))

ws1.freeze_panes = "A2"

# ══════════════════════════════════════════════
# Sheet 2: Screen Space Summary
# ══════════════════════════════════════════════
ws2 = wb.create_sheet("Screen Space Map")
HEADERS2 = ["Section", "Control", "Height (px)", "% of Form Height", "Y Start", "Y End", "Notes"]
ws2.column_dimensions["A"].width = 32
ws2.column_dimensions["B"].width = 24
ws2.column_dimensions["C"].width = 14
ws2.column_dimensions["D"].width = 18
ws2.column_dimensions["E"].width = 10
ws2.column_dimensions["F"].width = 10
ws2.column_dimensions["G"].width = 50
ws2.append(HEADERS2)
style_header(ws2, 1, len(HEADERS2))

SPACE = [
    ("Ribbon (Menu + Toolbar)", "ribbon (ToolStrip)", "70", "8.75%", "0", "70", "File, Home, View tabs + Back, Forward, Up, Refresh, Workspace, 2/4 Pane"),
    ("Address Bar", "addressBar (ToolStrip)", "70", "8.75%", "70", "140", "📁 current folder path — single label"),
    ("Top Chrome Total", "—", "140", "17.5%", "0", "140", "Combined ribbon + address bar"),
    ("", "", "", "", "", "", ""),
    ("SplitContainer _splitV", "Content area (Fill)", "660", "82.5%", "140", "800", "Remaining space after top bars"),
    ("  ─ Left Pane (Panel1)", "", "", "", "", "", "~640px wide (50% of form width)"),
    ("    TreeView (Nav Pane)", "_treeView", "660", "82.5%", "140", "800", "~318px wide — Desktop, C:, D:, Documents, Downloads"),
    ("    ExplorerBrowser (Content)", "Browser[0]", "660", "82.5%", "140", "800", "~318px wide — file list, column headers, details view"),
    ("  ─ Right Pane (Panel2)", "", "", "", "", "", "~635px wide (50% of form width)"),
    ("    TreeView (Nav Pane)", "_treeView", "660", "82.5%", "140", "800", "~315px wide — same structure as left"),
    ("    ExplorerBrowser (Content)", "Browser[1]", "660", "82.5%", "140", "800", "~315px wide — file list, column headers, details view"),
    ("", "", "", "", "", "", ""),
    ("Total Form Height", "Form1 client area", "800", "100%", "0", "800", "1280 x 800 default window size"),
]

for i, row in enumerate(SPACE, 2):
    for j, val in enumerate(row, 1):
        ws2.cell(row=i, column=j, value=val)
    style_row(ws2, i, len(HEADERS2))
    if row[0] == "Top Chrome Total":
        style_sub(ws2, i, len(HEADERS2))
    if row[0] == "Total Form Height":
        style_sub(ws2, i, len(HEADERS2))

ws2.freeze_panes = "A2"

# ══════════════════════════════════════════════
# Sheet 3: PaneControl Internal
# ══════════════════════════════════════════════
ws3 = wb.create_sheet("PaneControl Internal")
HEADERS3 = ["Level", "Control", "Type", "Dock", "Height (px)", "% of PaneControl", "Notes"]
ws3.column_dimensions["A"].width = 10
ws3.column_dimensions["B"].width = 24
ws3.column_dimensions["C"].width = 20
ws3.column_dimensions["D"].width = 10
ws3.column_dimensions["E"].width = 14
ws3.column_dimensions["F"].width = 18
ws3.column_dimensions["G"].width = 50
ws3.append(HEADERS3)
style_header(ws3, 1, len(HEADERS3))

PC = [
    ("1", "PaneControl", "UserControl", "Fill", "660", "100%", "One instance per pane. Contains only _split."),
    ("  1.1", "_split", "SplitContainer", "Fill", "660", "100%", "Inner splitter between Nav Tree and File List"),
    ("    1.1.1", "Panel1", "SplitterPanel", "Fill", "660", "100%", "Navigation pane (TreeView)"),
    ("      1.1.1.1", "_treeView", "TreeView", "Fill", "660", "100%", "Native WinForms tree. Populated with Desktop, Drives, Documents, Downloads. Lazy-loads subdirectories on expand."),
    ("    1.1.2", "Panel2", "SplitterPanel", "Fill", "660", "100%", "Content pane (ExplorerBrowser)"),
    ("      1.1.2.1", "Browser", "ExplorerBrowser", "Fill", "660", "100%", "Vanara wrapper for IExplorerBrowser COM. NoHeaderInAllViews, Navigation=Hide, Commands=Hide, ViewMode=Details."),
]

for i, row in enumerate(PC, 2):
    for j, val in enumerate(row, 1):
        ws3.cell(row=i, column=j, value=val)
    style_row(ws3, i, len(HEADERS3))
    if row[0].strip() == "1":
        style_sub(ws3, i, len(HEADERS3))

ws3.freeze_panes = "A2"

# ══════════════════════════════════════════════
# Sheet 4: Removed / Historical
# ══════════════════════════════════════════════
ws4 = wb.create_sheet("Removed Controls")
HEADERS4 = ["Control", "Type", "Previous Location", "Reason Removed"]
ws4.column_dimensions["A"].width = 24
ws4.column_dimensions["B"].width = 20
ws4.column_dimensions["C"].width = 24
ws4.column_dimensions["D"].width = 60
ws4.append(HEADERS4)
style_header(ws4, 1, len(HEADERS4))

REMOVED = [
    ("header", "Panel (H=30, Dock=Top)", "PaneControl.Controls[0]", "Replaced by Form1 Ribbon + Address Bar. Caused duplicate breadcrumb overlap."),
    ("navFlow", "FlowLayoutPanel (W=135, Dock=Left)", "header.Controls[3]", "Per-pane nav buttons (◀▶▲⌂↻). Duplicated Form1 Ribbon nav buttons."),
    ("_btnBack", "Button (W=26, H=26)", "navFlow.Controls[0]", "Back — moved to Form1 Ribbon."),
    ("_btnForward", "Button (W=26, H=26)", "navFlow.Controls[1]", "Forward — moved to Form1 Ribbon."),
    ("_btnUp", "Button (W=26, H=26)", "navFlow.Controls[2]", "Up — moved to Form1 Ribbon."),
    ("_btnHome", "Button (W=26, H=26)", "navFlow.Controls[3]", "Home — not yet placed in Form1."),
    ("_btnRefresh", "Button (W=26, H=26)", "navFlow.Controls[4]", "Refresh — moved to Form1 Ribbon."),
    ("_breadcrumb", "FlowLayoutPanel (Dock=Fill)", "header.Controls[2]", "Breadcrumb path (Desktop › Documents). Duplicated Form1 Address Bar."),
    ("_addressEdit", "TextBox (Dock=Fill, Hidden)", "header.Controls[1]", "Editable path field. Duplicated Form1 Address Bar."),
    ("_searchBox", "TextBox (W=160, Dock=Right)", "header.Controls[0]", "Per-pane search. Not yet re-implemented in Form1."),
]

for i, row in enumerate(REMOVED, 2):
    for j, val in enumerate(row, 1):
        ws4.cell(row=i, column=j, value=val)
    style_row(ws4, i, len(HEADERS4))

ws4.freeze_panes = "A2"

# ══════════════════════════════════════════════
# Sheet 5: ExplorerBrowser Config
# ══════════════════════════════════════════════
ws5 = wb.create_sheet("ExplorerBrowser Config")
HEADERS5 = ["Property", "Value", "Effect"]
ws5.column_dimensions["A"].width = 40
ws5.column_dimensions["B"].width = 30
ws5.column_dimensions["C"].width = 60
ws5.append(HEADERS5)
style_header(ws5, 1, len(HEADERS5))

CFG = [
    ("Dock", "Fill", "Fills entire Panel2 of inner SplitContainer"),
    ("AlwaysNavigate", "true", "Allows re-navigation to same folder"),
    ("NoPersistViewState", "true", "Does not persist view state between sessions"),
    ("ContentFlags", "NoHeaderInAllViews | NoBrowserViewState", "Hides column header area (Name, Date Modified) in all views"),
    ("PaneVisibility.Navigation", "Hide", "Hides the folder tree inside ExplorerBrowser"),
    ("PaneVisibility.Commands", "Hide", "Hides command bar (Organize, Include in library, Share)"),
    ("ViewMode", "Details", "Details view with sortable columns"),
]

for i, row in enumerate(CFG, 2):
    for j, val in enumerate(row, 1):
        ws5.cell(row=i, column=j, value=val)
    style_row(ws5, i, len(HEADERS5))

wb.save(OUT)
print(f"Created: {OUT}")
