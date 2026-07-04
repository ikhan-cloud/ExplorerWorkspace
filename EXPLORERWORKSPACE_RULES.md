# ExplorerWorkspace — Project Rules

These rules apply ONLY when working inside:

`C:\Users\iasta\Desktop\ExplorerWorkspace`

---

## UI CHANGE PROCESS

Before ANY UI modification:

1. Read `layout_documentation.xlsx`.
2. Produce a Change Proposal containing:

```
A. Current Layout
B. Proposed Layout
C. Components affected
D. Size changes
E. Files modified
F. ASCII mockup
G. Risk level (Low / Medium / High)
H. Rollback plan
```

3. STOP and wait for approval.
4. No code may be written before approval.
5. After any layout modification, update `layout_documentation.xlsx`.

---

## PROTECTED FILES

| File | Status |
|------|--------|
| `PaneControl.cs` | **Protected** — changes forbidden without explicit approval |

### PaneControl Frozen Structure

```
PaneControl
└── SplitContainer
    ├── TreeView
    └── ExplorerBrowser
```

Do not modify PaneControl structure.
Do not reintroduce: header, breadcrumb, addressEdit, searchBox, navFlow.
Do not add duplicate navigation systems.

Any modification to PaneControl.cs requires a Change Proposal and explicit approval.

---

## EXPLORERBROWSER CONFIGURATION (frozen)

- Dock = Fill
- AlwaysNavigate = true
- NoPersistViewState = true
- ContentFlags = NoHeaderInAllViews | NoBrowserViewState
- PaneVisibility.Navigation = Hide
- PaneVisibility.Commands = Hide
- ViewMode = Details

---

## WORKSPACE PERSISTENCE (frozen)

- `WorkspaceProfiles` class in Form1.cs
- JSON at `%APPDATA%\ExplorerWorkspace\profiles.json`
- Do not modify save/load logic
