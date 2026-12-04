# ArtificialConsciousness
A desktop program which tries to mimic human knowledge representation and creates a semantic network.

## Run it

Needs the .NET 10 SDK and SQL Server with the `ACDatabase` database (connection string in
`AcDatabase.DefaultConnectionString`; set `AC_CONNECTION_STRING` to use another).

```
dotnet run --project src/Hosts/Ac.Desktop                  # the desktop app: Graphs, Nodes, Connections, Connection Types, Attributes
dotnet run --project src/Hosts/Ac.Cli -- ask "ears of Van Gogh"   # the command-line tool
dotnet run --project src/Hosts/Ac.Cli -- check            # connections in ACDatabase that break their type's rule (read-only)
dotnet run --project src/Hosts/Ac.Cli -- bench            # score the reasoner on benchmark v0 (48 questions, invented world)
dotnet test                                                # every test
```

Connection types can carry a rule that every new connection must satisfy, such as the thesis Brother rule
`a:Human & b:Human & a.Mother = b.Mother & a.Father = b.Father` ([ADR 0004](docs/adr/0004-rule-language-scope.md)),
and the attributes Symmetric, Transitive and Reflexive, from which relations are derived on demand
([ADR 0007](docs/adr/0007-closure-and-weight-chains.md)).

## Layout

One solution, `ArtificialConsciousness.sln`, organised by bounded context:

| Folder | What |
| --- | --- |
| `src/Knowledge/Ac.Knowledge` | The domain: graphs, nodes, full-duplex connections, inheritance and overrides, with every rule enforced |
| `src/Knowledge/Ac.Knowledge.Persistence` | EF Core over the ACDatabase schema |
| `src/Knowledge/Ac.Database` | The database schema of record (SQL project, builds a dacpac) |
| `src/Knowledge/Ac.Knowledge.Samples` | The thesis example: Human and Van Gogh |
| `src/Reasoning/Ac.Reasoning` | Answers questions by walking the graph, with a derivation for each answer; derived relations; the rule language |
| `src/Evaluation/Ac.Evaluation` | Loads a benchmark, answers it, scores it |
| `src/Agents/Ac.Agents` | Language-model agents over the kernel: the tool loop, with every step, tool call and limit recorded ([ADR 0008](docs/adr/0008-hand-written-agent-loop.md)) |
| `evals/benchmark/v0` | Benchmark v0: an invented world and 48 questions with the answer key |
| `src/Hosts/Ac.Desktop`, `Ac.Desktop.ViewModels` | The WPF desktop app and its tested view models |
| `src/Hosts/Ac.Cli` | The `ac` command-line tool |
| `tests/` | One test project per context |

Design decisions are in [docs/adr](docs/adr). The original 2019 WPF app (.NET Framework, EF6) is kept in Git history
under the tag `v0-2019`.


Copyright © 2019 Polymindware.
