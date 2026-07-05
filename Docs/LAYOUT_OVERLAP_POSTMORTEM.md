# Layout Overlap Post-Mortem

## 1. Issue Summary

The Explorer Workspace application suffered from a persistent UI overlap bug
where the top chrome sections (ribbon/menu, address bar) were visually clipped
or hidden under each other and under the file pane area. The status bar was
also hidden or partially visible.

**Visible symptoms across multiple builds:**

- Ribbon/menu buttons appeared half-hidden under the address bar
- Address bar path text was clipped or covered by the file pane area
- File panes (TreeView + ExplorerBrowser) appeared to start at Y=0
- The spacer/gap section was never visibly present
- Status bar was invisible or only a sliver showed at the bottom
- Diagnostics printed "correct" WinForms bounds that did not match the visual
  rendering on screen

**Key frustration:**
Multiple builds claimed "no bounds overlap" in diagnostic output, while the
onscreen rendering still showed clipped/hidden UI elements. This disconnect
between logical WinForms bounds and actual visual rendering was the core
confusion that wasted multiple fix cycles.

---

## 2. Timeline of Failed Fixes

### 2.1 Increasing Top Chrome Heights

- Ribbon was increased from 30px to 60px
- Address bar was increased from 26px to 50px
- A 30px blank spacer Panel was added between address bar and `_splitV`

**Why it did not fully solve the issue:**
The controls were stacked using `Dock = Top` directly on `Form1.Controls`.
Dock=Top assigns the lowest Dock=Top slot to the *last-added* control, making
Y-ordering counterintuitive. Increasing heights only changed the total
chrome height but did not fix the stacking order or the underlying overlap
mechanism.

### 2.2 Root TableLayoutPanel (4-row attempt)

Replaced individual Dock=Top controls with a root `TableLayoutPanel` with
4 rows: 60px (ribbon), 50px (address), 30px (spacer), 100% (content).

**Why it did not fully solve the issue:**
The TLP layout was mathematically correct (diagnostics showed correct bounds),
but visual rendering still showed overlap. Two factors contributed:

1. **ToolStrip internal rendering offset:**
   `ToolStrip` with `Dock = Fill` inside a TLP cell still rendered its items
   at Y=3 (a built-in offset for grip/overflow space), not at Y=0. This 3px
   offset per row accumulated across the chrome, making sections appear
   compressed relative to each other.

2. **Panel default Margin = (3, 3, 3, 3):**
   Every `Panel` added to the TLP had a default 3px margin on all sides,
   stealing 6px of height per row (3 top + 3 bottom). A 45px cell rendered
   only 39px of visible Panel. This compounded across rows, making the
   entire chrome shorter than expected and the workspace/content area start
   lower than intended.

### 2.3 SplitContainer Wrapper Panel

Added an intermediate `Panel` (`_contentArea`) in the content TLP cell and
placed `_splitV` inside it instead of directly in the TLP.

**Why it did not solve the issue:**
The wrapper panel did not address the ToolStrip rendering offset or the
default Margin problem. The layout was structurally correct but still
visually clipped for the same reasons as before.

### 2.4 ExplorerBrowser Native HWND Re-Constraint

Added code to force `ExplorerBrowser.Location = (0, 0)` and
`ExplorerBrowser.Size = Parent.ClientSize` after layout settled.

**Why it did not fully solve the issue:**
The ExplorerBrowser native HWND was not actually mispositioned — the
diagnostics showed it inside the correct parent bounds. The visual clipping
was caused by the ToolStrip rendering artifacts, not by the ExplorerBrowser
escaping its parent. This fix addressed a symptom that did not exist.

### 2.5 DoubleBuffered = true

Added `DoubleBuffered = true` to the Form to fix native control layering.

**Why it did not solve the issue:**
The issue was not a double-buffering problem. Native control Z-order was
working correctly. The visual problem was ToolStrip item offset within its
parent Panel.

### 2.6 Runtime Diagnostics (bounds dumps)

Added extensive `Debug.WriteLine` diagnostics printing Top/Bottom/Height of
every section and PaneControl.

**Why it did not solve the issue:**
The diagnostics consistently showed correct bounds (e.g., ribbon at T=3,
address at T=63, content at T=108). These numbers were mathematically
non-overlapping. However, the *visual appearance* of ToolStrip items within
those bounds still looked clipped because ToolStrip items render with an
internal offset. The diagnostics measured the Panel bounds, not the visual
content bounds. This mismatch led to the false conclusion that "the layout
is correct" when it was not visually acceptable.

### 2.7 PaneControl Investigation

Inspected PaneControl.cs for leftover layout code, headers, or ToolStrips.

**Why it did not solve the issue:**
PaneControl.cs was already clean — no headers, no ToolStrips, no extra
controls. It already had the correct structure:
`PaneControl → SplitContainer → TreeView + ExplorerBrowser`.
The overlap problem was entirely in Form1's chrome, not in PaneControl.

---

## 3. Root Causes

### A. ToolStrip Internal Rendering Offset

`ToolStrip` (and `MenuStrip`/`StatusStrip`) have a built-in 3px rendering
offset. Even with:

```csharp
AutoSize = false
Dock = DockStyle.Fill
GripStyle = ToolStripGripStyle.Hidden
Margin = Padding.Empty
Padding = Padding.Empty
```

The ToolStrip items render at Y=3 within the ToolStrip bounds, and the
ToolStrip itself renders 3px inside its parent Panel. This means a ToolStrip
in a 60px TLP cell only has 54px of visible content, starting 3px from the
top and ending 3px before the bottom. With multiple stacked ToolStrips, the
cumulative offset makes the layout appear compressed even when bounds do not
overlap.

### B. Panel Default Margin (3px)

Every WinForms `Panel` has a default `Margin` of `(3, 3, 3, 3)`. When a
Panel is placed inside a TableLayoutPanel cell with `Dock = Fill`, the cell
allocates the full row height, but the Panel's margin reduces its visible
client area by 6px vertically (3 top + 3 bottom). A 45px row becomes 39px
of visible Panel. A 28px row becomes 22px. This made the status bar
invisible or too small to read.

### C. ToolStrip Background Renders Over Parent

ToolStrip does not have a transparent background by default. When placed
inside a Panel, the ToolStrip's own background covers the Panel's background.
If the ToolStrip is smaller than the Panel (due to internal offsets), the
uncovered area shows the Panel's background — but the ToolStrip items are
closer together than the cell height suggests, giving a "compressed" visual.

### D. Diagnostic Bounds vs. Visual Content

The diagnostics printed the bounds of the Panel controls (which fill the TLP
cells), not the bounds of the actual visible items (ToolStrip buttons, text).
The Panels were correctly positioned and non-overlapping. The ToolStrip
*items* inside them were also non-overlapping in terms of pixel coordinates,
but the visual whitespace around them was uneven, making the layout look
"wrong." The diagnostics were technically correct but misleading.

### E. Status Bar Row Too Small

The initial status bar row was 25px. With a 3px Panel margin, the visible
area was only 19px. With 6px vertical padding on the label, the "Ready"
text was barely visible or invisible. This was fixed by increasing the row
to 65px and removing the Panel margin.

### F. No Single Fix Target

Multiple variables were changed simultaneously (ToolStrip vs. Panel, row
heights, margins, gap, TLP structure) without isolating which change
actually fixed the issue. The problem was ultimately a combination of
ToolStrip rendering offset + Panel default margin + insufficient row
height. Removing ToolStrip eliminated the rendering offset, removing the
default margin recovered the lost 6px per row, and increasing row heights
provided enough visual buffer for the content to be readable.

---

## 4. What Finally Fixed It

The final Revision 2 layout uses:

1. **No ToolStrip/MenuStrip/StatusStrip anywhere in Form1 chrome.**
   Replaced with regular `Panel` + `FlowLayoutPanel` + `Button`/`Label`/
   `ComboBox`. These controls have no internal rendering offset.

2. **One root TableLayoutPanel (`_masterLayout`) with fixed row heights.**
   No Dock=Top stacking directly on Form1.Controls.

3. **Five fixed rows:**
   - Row 0: 85px — top menu (Panel + FlowLayoutPanel + controls)
   - Row 1: 60px — address bar (Panel + Label)
   - Row 2: 15px — visible gap (Panel, Gainsboro BackColor)
   - Row 3: 100% — workspace (Panel holding `_splitV`)
   - Row 4: 65px — status bar (Panel + Label, WhiteSmoke BackColor,
     Margin = Padding.Empty)

4. **Explicit `Margin = Padding.Empty` on the status Panel** to recover
   the 6px lost to the default margin.

5. **`_splitV` (SplitContainer) locked inside the workspace row** via a
   dedicated `_workspacePanel`. It does not escape into the chrome area.

6. **PaneControl kept minimal:**
   ```
   PaneControl
   └── SplitContainer
       ├── TreeView (20% default width)
       └── ExplorerBrowser (80% default width)
   ```

7. **TreeView default width set to 20%** of pane via
   `PaneControl.ApplyDefaultSplit()`.

---

## 5. Final Stable Layout (Revision 2)

```
Form1
└── masterLayout (TableLayoutPanel, Dock=Fill, 5 rows)
    ├── Row 0: topMenuPanel       H=85px
    ├── Row 1: addressPanel       H=60px
    ├── Row 2: gapPanel           H=15px (Gainsboro)
    ├── Row 3: workspacePanel     H=100%
    │   └── _splitV (SplitContainer)
    │       ├── Panel1 → wrapper → PaneControl[0]
    │       └── Panel2 → wrapper → PaneControl[1]
    └── Row 4: statusPanel        H=65px (WhiteSmoke, "Ready")
```

PaneControl internal structure:
```
PaneControl
└── SplitContainer _split
    ├── Panel1: TreeView   (20%, min 100px)
    └── Panel2: ExplorerBrowser (80%, min 350px)
```

Approximate measurements at 1280×800 window:
| Section        | Top  | Bottom | Height |
|----------------|------|--------|--------|
| Top menu       | 0    | 85     | 85     |
| Address bar    | 85   | 145    | 60     |
| Gap            | 145  | 160    | 15     |
| Workspace      | 160  | ~632   | ~472   |
| Status bar     | ~632 | 697    | 65     |

---

## 6. Lessons Learned

1. **Do not trust runtime bounds alone if the screenshot shows visual
   clipping.** Diagnostics measure control bounds, not visual content
   rendering. ToolStrip items render with an internal 3px offset that
   bounds dumps do not capture.

2. **Do not use ToolStrip/MenuStrip/StatusStrip for custom workspace
   layouts.** These controls have built-in rendering offsets, grip areas,
   overflow buttons, and theme-dependent padding that make pixel-perfect
   positioning unreliable. Use Panel + FlowLayoutPanel + Button/Label
   instead.

3. **Do not mix Form1 layout fixes with PaneControl redesign.**
   Investigate one layer at a time. The overlap was entirely in Form1's
   chrome; PaneControl was clean from the start.

4. **Do not modify PaneControl unless absolutely necessary.**
   It is a stable component. Every unnecessary change risks breaking the
   TreeView-ExplorerBrowser relationship.

5. **Do not use Dock=Top stacking directly on Form1 for complex layouts.**
   Dock=Top assigns Y=0 to the *last* Dock=Top control added, which is
   counterintuitive. Use a root TableLayoutPanel with explicit row heights.

6. **Use a root TableLayoutPanel with fixed rows for top-level layout.**
   This guarantees each section has a fixed, predictable height regardless
   of content or theme.

7. **Freeze working layouts immediately with Git tags.**
   `v2-revision-stable` provides a clean recovery point. Without it, every
   new feature risks regressing the layout.

8. **Make one small change per commit.**
   Large refactors make it impossible to identify which change fixed the
   issue. The final fix involved three concrete changes: (a) remove ToolStrip,
   (b) add `Margin = Padding.Empty` to the status Panel, (c) increase status
   row to 65px. Each could have been a separate commit.

9. **Take screenshots after each layout change.**
   Visual evidence is more reliable than diagnostic numbers when dealing
   with native control rendering.

---

## 7. Future Rule

> **Do not change the Revision 2 root layout unless a new major version is
> intentionally started.**
>
> The approved Revision 2 structure (5-row TableLayoutPanel, no ToolStrip
> in chrome, PaneControl as a thin wrapper) is frozen.
>
> Future features must be added inside the existing structure only:
>
> - Add new controls to existing rows
> - Add new columns or nested layouts inside a row
> - Do not add new rows that overlap or steal space from existing chrome
> - Do not reintroduce ToolStrip/MenuStrip in the top-level chrome
> - Do not modify PaneControl's SplitContainer → TreeView + ExplorerBrowser
>   structure
>
> If the root layout must change, start a new major version branch from
> `v2-revision-stable`, do the layout work first, freeze it as
> `v3-revision-stable`, then add features on top.

---

## 8. Recovery Information

| Item               | Value                                      |
|--------------------|--------------------------------------------|
| Tag name           | `v2-revision-stable`                        |
| Latest commit hash | `074546d` ("feat: set TreeView default width to 20% per pane") |
| Branch             | `v2-navigation`                            |
| Build result       | 0 errors, 0 warnings                       |
| Screenshot         | Not available (model cannot view images)    |
| Config path        | `%APPDATA%\ExplorerWorkspace\profiles.json` |
