# 0006 — The desktop app on the kernel

Status: accepted · 2026-12-04

## Context

Migration phase 3 moves the 2019 WPF screens (Graphs, Nodes, Connections, Connection Types, Attributes) onto the
.NET 10 kernel. The 2019 app had its own model, AutoMapper profiles and services on Entity Framework 6, and could
save data the kernel refuses. The new app must have one model, the kernel's, and must not be able to write a state
that the next load would reject.

## Decision

- **Two projects.** `Ac.Desktop.ViewModels` (plain `net10.0`, no WPF) holds every screen's behaviour and is tested on
  any OS, including the Linux CI. `Ac.Desktop` (`net10.0-windows`, WPF, MahApps.Metro 2) holds only XAML views,
  message boxes, the modal window and the wiring. Views are chosen by `DataTemplate`, so view models never create views.
- **One workspace.** `KnowledgeWorkspace` loads the whole knowledge base once. Each Save or Delete is applied to a copy
  (`KnowledgeBase.Copy()`), the copy is saved in one transaction, and only then does it replace what the screens show.
  A change the kernel refuses (a `DomainException`) or the database rejects leaves both the screens and the database
  unchanged, and the user sees the kernel's own message.
- **Microsoft.Extensions.DependencyInjection** replaces Unity; there is no AutoMapper. `Program.Main` loads the database
  before the first window opens and exits with a clear message if it cannot.

Deliberate differences from the 2019 screens, each forced by a kernel rule or a safety concern:

| 2019 | Now | Why |
| --- | --- | --- |
| Delete removed at once | Delete asks first | Every change goes straight to the database |
| A node could move to another graph | The graph is chosen when the node is created | The kernel has no move (connections are checked against their graph) |
| The overridden connection was typed as an id | It is chosen from a list | No dangling ids |
| Attributes were added as grid rows | They are check boxes | Same data, no empty or duplicate rows |
| Built-in attributes were editable | They are read-only | ADR contract: ids 1–5 and 12 |
| An entry node could be cleared | It can be set or changed, not cleared | ADR 0005 |

## Consequences

- Saving rewrites the database from the knowledge base each time. That is fine at today's size (tens of rows) and
  should be revisited, with change tracking, once the agents write in bulk.
- The 2019 app is no longer needed to edit data. Phase 4 deleted it; the tag `v0-2019` keeps it in Git history.

## Rejected

- **Porting the 2019 BLL models and AutoMapper profiles.** Two models of the same thing is what the migration removes.
- **CommunityToolkit.Mvvm.** Its source generators hide the properties and commands; the small base classes here are
  plain, explicit C#.
