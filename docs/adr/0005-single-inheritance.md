# 0005 — Single inheritance, no cycles

Status: accepted · 2026-12-03

## Context

IS A links graphs: a connection of type `IS A` from one graph's entry node to another graph's entry node. The research never discusses multiple inheritance, and the only example has one parent. With overrides (ADR 0003), several parents would need a precedence rule (C3 linearisation or similar) that nothing in the research motivates.

## Decision

- A graph has **at most one IS A parent**. A second one is rejected (`SecondInheritanceParent`).
- IS A must start at an entry node (`InheritanceSourceNotEntryNode`) and end at an entry node (`InheritanceTargetNotEntryNode`).
- Cycles, including a graph that IS A itself, are rejected on insert (`InheritanceCycle`). The ancestor walk still guards against cycles, in case data is loaded through a path that skipped validation.
- A graph's entry node can be set only once (`EntryNodeAlreadySet`). Re-pointing it would silently re-point every IS A link into the graph. The 2019 console app did exactly that on every run.

## Consequences

- Ancestry is a chain, so "nearest level wins" in ADR 0003 is well defined.
- Modelling "Van Gogh is a Human and a Painter" needs a workaround for now, such as a "Profession" property. This is a known limit and the first candidate for revision.

## Rejected

- **Multiple inheritance with declaration-order precedence.** It is easy to implement, but it produces surprising answers, and there is no test case for it yet.
