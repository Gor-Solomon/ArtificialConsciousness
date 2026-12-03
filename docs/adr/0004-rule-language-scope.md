# 0004 — Rule language scope

Status: accepted (implementation in milestone task 4.x) · 2026-12-03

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
