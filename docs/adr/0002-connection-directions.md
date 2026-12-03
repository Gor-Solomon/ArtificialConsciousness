# 0002 — Connection directions and endpoints

Status: accepted · 2026-12-03

## Context

The final 2019 design made connections "full duplex": one row holds node A, node B, a type and weight for A→B, and a type and weight for B→A (`A2BConnectionTypeId`, `B2AConnectionTypeId`, `WeightA2B`, `WeightB2A`). Both type columns are `NOT NULL`, so a one-way relation still needs a type for the missing direction. A connection may also belong to a graph (`GraphId`, nullable).

## Decision

1. **A direction typed `None` does not exist.** Traversal never follows it. A connection with both directions `None` is rejected (`NoUsableDirection`).
2. **Endpoint rule.** Each endpoint either belongs to the connection's graph, or is the **entry node** of its own graph, because an entry node stands for its graph (thesis §6.1). A connection with no graph links two graphs, so both endpoints must be entry nodes. Violations raise `EndpointOutsideGraph`.
3. Traversal reads a connection as one or two `Edge`s and returns them in connection-id order, so results are deterministic.

## Consequences

- "Van Gogh IS A Human" is stored in the Van Gogh graph and points at Human's entry node. Pointing at an inner node of another graph, such as Human's "Ears", is refused, which stops graphs from reaching into each other's internals.
- The `None` type must exist in every knowledge base. It is identified by name (`ConnectionType.NoneName`), as is `IS A`. If names prove fragile, a later ADR can promote them to reserved ids.

## Rejected

- **Nullable direction columns.** Cleaner, but it changes the schema, which is preserved by rule.
- **Weight 0 meaning "absent".** It conflates "exists, but weak" with "does not exist" (see ADR 0001).
