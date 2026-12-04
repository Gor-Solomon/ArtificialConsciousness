# 0007 — Derived relations and weight chains

Status: accepted · 2026-12-04

## Context

Connection types carry the built-in attributes Transitive, Symmetric and Reflexive (ids 1–3, the 2019 contract), but
nothing used them. Milestone task 3.3 asks for the relations they imply, derived on demand and never stored, each
listing the stored connections it came from. Task 3.4 asks for one documented rule for the strength of a chain. ADR
0001 left that rule open.

## Decision

- **Derived on demand, never stored.** `RelationClosure` (Reasoning) computes, for one connection type, every stored
  relation plus those its attributes imply. `IReasoner.Relates` and `GetClosure` expose it. The database is untouched.
- **Symmetric:** a stored `a R b` gives `b R a`, resting on the same connection (read backwards, step kind `Reversed`).
- **Transitive:** `a R b` and `b R c` give `a R c`, resting on both connections in path order. Chains are followed to a
  fixed point. A chain never closes back on its start: `a R a` is never derived by transitivity, so a symmetric and
  transitive "Is Brother" does not make anyone their own brother.
- **Reflexive:** `a R a` holds for every node. `Relates` answers yes for any node; the closure lists it for the nodes
  the type's connections touch, since listing every node of the knowledge base helps no one.
- **One relation per ordered pair.** A stored relation always wins, whatever its weight: it is a fact, the rest is
  inference. Among derived ones: the strongest, then the one resting on fewest connections, then the lowest connection
  ids. The result is the same on every run.
- **Weight of a chain = product, scaled to 0–100** (`Weight.Then`): 80 then 50 is 40; 90, 90, 90 is 72.9. A chain is
  never stronger than its weakest link, and a link of weight 0 makes the chain 0. Symmetric reuse keeps the weight.

## Consequences

- Property tests over random graphs pin the behaviour: closing twice changes nothing; removing the attributes removes
  exactly the derived relations; symmetric-and-transitive closure is symmetric; no chain beats its weakest link.
- The closure is recomputed per query. That is fine at benchmark size (tens of connections); at stage 2 (500+), cache
  it per knowledge-base version.

## Rejected

- **Minimum of the weights.** Simple, but a long chain of 90s would be as strong as one link of 90; length should cost.
- **Storing derived connections.** They would go stale whenever a source changed, and the schema has no way to mark
  a row as derived.
