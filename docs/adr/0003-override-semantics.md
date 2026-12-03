# 0003 — Inheritance and override semantics

Status: accepted · 2026-12-03

## Context

Thesis ch. 5 (defence slide 7): Van Gogh IS A Human. Human has ears = 2 and a profession; Van Gogh overrides ears to 1 and profession to painter by storing connections whose `OverwritesId` points at Human's connections. The thesis gives no resolution algorithm, and its worked example points the overrides at the wrong ids (corrected in `Ac.Knowledge.Samples.HumanVanGogh`). The 2019 code cleared `OverwritesId` on every save, so overrides never worked.

## Decision

**Storage rules (validated on insert):**

- An overriding connection must belong to a graph (`OverrideWithoutGraph`).
- It may only override a connection that belongs to a **strict ancestor** of that graph through IS A (`OverrideTargetNotInAncestor`).
- A base connection can be overridden at most once per graph (`DuplicateOverride`).

**Resolution of "property P of graph X":**

1. Walk X, then its parent, then its grandparent, following IS A from each entry node.
2. At each level, look at the edges leaving the entry node, excluding IS A edges and any connection already replaced by an override in a more-derived graph.
3. An edge *supplies* P if its target node is named P (case-insensitive), or if it overrides a connection that supplies P. So an override may rename its target ("Ear" replacing "Ears").
4. The **nearest level that supplies P wins**. Exactly one supplier gives `Determined`, with the value taken from the target node's `Data`. Two or more at the same level give `Ambiguous`. None at any level gives `Undetermined`, which is never "false".
5. The derivation lists every IS A connection walked, the supplying connection, and the full chain of connections it replaced.

## Consequences

- Overrides pass down: a grandchild of Human sees Van Gogh's ears = 1.
- A derived graph that defines P **without** an override still shadows the ancestor (rule 4). The override is then not required for correctness, but it records the intent and makes the replacement show up in the derivation. A later check could warn when shadowing happens without an override.
- Every answer is reproducible from the ids it cites, which a later grounding check depends on.

## Rejected

- **Override only, no shadowing.** Answering "ambiguous" whenever a child redefines a property without an override is stricter, but it punishes the most natural way to write data.
- **Copy-down inheritance** (materialising inherited connections into the child). Simple to query, but it duplicates rows and loses the "inherited from" information.
