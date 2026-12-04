# 0008 — The agent tool loop is written by hand

Status: accepted · 2026-12-04

## Context

Milestone task 6.1 asks for the loop that lets a language model use the kernel through tools: send the conversation
and the tool definitions, run the tools the model asks for, send the results back, and stop on a final answer, a step
limit or a token limit. The experiments (E2–E7) need to see every step, tool call and limit, and the code must not
depend on one provider. The model chosen for now is local Ollama `qwen3.5:4b`, a small model that will often call
tools badly.

## Decision

- **Own loop, `Ac.Agents.Running.AgentLoop`, over `IChatClient` from `Microsoft.Extensions.AI.Abstractions`.** The
  library's `FunctionInvokingChatClient` is not used: it hides the steps the experiments must record. The client given
  to the loop must not invoke tools itself.
- **Every run ends in an `AgentRun`, never in an exception.** Its `Outcome` is one of `Answered`, `EmptyResponse`,
  `StepLimitReached`, `TokenLimitReached`, `ModelFailed`. The run also holds the full transcript, one `AgentStep` per
  model call, every `ToolInvocation`, and the tokens spent. The only exception that escapes is cancellation the caller
  asked for.
- **Tool problems go back to the model as the tool's result, and the run goes on.** An unknown tool gets
  "Unknown tool 'x'. Available tools: …"; arguments that cannot be read or bound, or a tool that throws, get
  "Tool 'x' failed: …". The model can then correct itself, and the invocation records the status (`UnknownTool`,
  `Failed`) for scoring.
- **A step is one model call.** All tool calls in one reply are run in order and answered in one tool message. The
  calls are answered even when a limit then stops the run, so the transcript never ends on a call without its result
  and can be continued or replayed.
- **The token budget counts every model call of the run** (the provider's total, else input plus output). The run stops
  once the total reaches the budget, unless the reply that reached it is already the final answer: that answer is kept,
  since its tokens are already spent.
- **Model settings pass through.** The caller's `ChatOptions` (model id, temperature, provider-specific settings such as
  Ollama's `think: false`) are copied for every call, and the loop sets only the tools and the tool mode on the copy.

## Consequences

- The six cases task 6.1 names (no tool call, one call, three chained calls, unknown tool, tool throws, step limit) and
  the other outcomes are tested against a scripted fake model, with no network.
- Checked once by hand against the real model (2026-12-04): `qwen3.5:4b` called the tool, got `1`, and answered `1`
  for "How many ears does Van Gogh have?", in 2 steps and 714 tokens. Recorded replays for CI are task 6.5.
- Tools run one after another. Parallel tool calls can come later, if a tool is ever slow enough to matter.

## Rejected

- **`FunctionInvokingChatClient`.** It does the same work, but its steps and failures are internal; recording them
  would mean wrapping it in middleware that rebuilds what this loop already sees.
- **Stopping the run on the first tool error.** A small model makes such errors often; one bad argument would end a
  run that the next step could have recovered.
