# Recovery Guide

## Golden Commit
8344fb4

## If Layout Breaks

git checkout 8344fb4 -- Form1.cs PaneControl.cs

Rebuild.

## Symptoms Of Broken Build
- Gray empty panes
- Missing ExplorerBrowser
- Overlapping controls
- Missing file listings

## Rule
Always recover to 8344fb4 before attempting major changes.
