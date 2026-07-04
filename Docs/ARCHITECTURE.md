# Architecture

## Core Components

### Form1

Responsible for:
- Main window
- Workspace selector
- Pane layout
- 2-pane mode
- 4-pane mode

### PaneControl

Responsible for:
- ExplorerBrowser hosting
- TreeView navigation
- Folder navigation

## Design Rule

Form1:
- Layout
- Toolbar
- Workspace management

PaneControl:
- Folder browsing only

## Warning

Do not redesign PaneControl without approval.
Most regressions occurred when PaneControl and Form1 were modified simultaneously.
