# 0001 — Weight scale

Status: accepted · 2026-12-03

## Context

Each direction of a connection has a weight. The 2019 schema stores it as `decimal(19,5)` with default 0. The thesis (§6.4) introduces weights so relations can be partial rather than true/false (trust, for example, is "partly" rather than "yes or no"), and its examples use values between 0 and 100. Nothing states the range.

## Decision

- Storage stays `decimal(19,5)`. The schema is not changed.
- The meaningful range is **0–100 inclusive**. `Weight` rejects anything outside it with `DomainError.WeightOutOfRange`.
- 100 means "fully holds", 0 means "present but carries no strength". A direction that does not exist is expressed by its type (ADR 0002), never by weight 0.

## Consequences

- Hand-entered or imported data with out-of-range weights fails loudly on load instead of skewing traversal.
- How weights combine along a path is deliberately left to a later ADR (milestone task 3.4).

## Rejected

- **0–1 probability scale.** Cleaner mathematically, but it disagrees with every example in the thesis and would require converting stored data.
- **Unbounded weights.** They make thresholds such as "ignore links weaker than 20" meaningless across graphs.
