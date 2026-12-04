# 0004 — Rule language scope

Status: accepted · 2026-12-03 · implemented and clarified 2026-12-04 (see the end)

## Context

A connection type has a `ConnectionRule` string that must hold before a connection of that type may be created. The research gives exactly one rule (thesis §6.4, defence slide 15):

```
a:Human & b:Human & a.Mother = b.Mother & a.Father = b.Father
```

The thesis calls this second-order logic. It is not: it is a first-order conjunction of type tests and equalities over named neighbours. Nothing quantifies over relations.

## Decision

The language supports **exactly what the Brother rule needs**, and nothing more until a test needs it:

| Form | Meaning |
|---|---|
| `a`, `b` | The two endpoints of the proposed connection |
| `x:G` | x IS A graph G, transitively (uses the reasoner from ADR 0003) |
| `x.N` | The node x connects to whose name is N, resolved with inheritance and overrides |
| `l = r` | Both sides resolve to the same node |
| `p & q` | Both hold |

Evaluation returns true or false **plus the reason**: the first failing clause and the values it compared. If a side cannot be resolved, the clause fails as "undetermined", and the result names the missing property.

## Consequences

- A parser with position-accurate errors and a small syntax tree is enough. No general logic engine.
- `|`, `!`, quantifiers, numeric comparison and weight thresholds are out of scope. Each needs its own ADR and a test case that motivates it.

## Rejected

- **Embedding a Prolog or Datalog engine.** It is more expressive, but it adds a dependency to the kernel (forbidden), and it hides the derivation format that later stages rely on.

## Clarifications from the implementation (2026-12-04)

- **`x.N` follows the connection whose type is named N**, not the node named N: `a.Mother` is the node that a's
  "Mother" connection points to, with the same inheritance and overrides as properties (`IReasoner.GetRelated`). The
  wording above ("the node x connects to whose name is N") cannot satisfy the Brother rule: under ADR 0002 each
  sibling's node named "Mother" would be a different node, so `a.Mother = b.Mother` could never hold.
- **`a` is where the direction starts, `b` where it ends.** Each direction of a connection whose type has a rule is
  checked on its own.
- **Names may be quoted** (`a:"Van Gogh"`), because graph and type names contain spaces. Names are letters, digits
  and `_`, in any script, so Armenian names work.
- **Where it is enforced.** The Knowledge context stores rules but cannot evaluate them, because evaluation needs the
  reasoner. It calls an `IConnectionRuleChecker` that hosts install (`KnowledgeBase.UseRuleChecker`; the desktop app,
  the CLI and the benchmark do). A connection whose type has a rule is **refused when no checker is installed**
  (`RuleNotChecked`): an unchecked rule never passes silently. A new or changed rule must parse (`InvalidRule`).
- **Loading does not enforce rules.** A rule depends on other data (a's mother) that may change after the connection
  was written, so a stored row can become invalid without being touched. `ac check` reports such rows, and rules that
  do not parse, and exits with code 5.
