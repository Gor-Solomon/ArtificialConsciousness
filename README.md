# ArtificialConsciousness
A desktop program which tries to mimic human knowledge representation and creates a semantic network.

## Run it

Needs the .NET 10 SDK and SQL Server with the `ACDatabase` database (connection string in
`AcDatabase.DefaultConnectionString`; set `AC_CONNECTION_STRING` to use another).

```
dotnet run --project src/Hosts/Ac.Desktop                  # the desktop app: Graphs, Nodes, Connections, Connection Types, Attributes
dotnet run --project src/Hosts/Ac.Cli -- ask "ears of Van Gogh"   # the command-line tool
dotnet test tests/Hosts/Ac.Desktop.ViewModels.Tests        # one of the test projects
```

## Layout

One solution, `ArtificialConsciousness.sln`, organised by bounded context:

| Folder | What |
| --- | --- |
| `src/Knowledge/Ac.Knowledge` | The domain: graphs, nodes, full-duplex connections, inheritance and overrides, with every rule enforced |
| `src/Knowledge/Ac.Knowledge.Persistence` | EF Core over the ACDatabase schema |
| `src/Knowledge/Ac.Database` | The database schema of record (SQL project, builds a dacpac) |
| `src/Knowledge/Ac.Knowledge.Samples` | The thesis example: Human and Van Gogh |
| `src/Reasoning/Ac.Reasoning` | Answers questions by walking the graph, with a derivation for each answer |
| `src/Hosts/Ac.Desktop`, `Ac.Desktop.ViewModels` | The WPF desktop app and its tested view models |
| `src/Hosts/Ac.Cli` | The `ac` command-line tool |
| `tests/` | One test project per context |

Design decisions are in [docs/adr](docs/adr). The original 2019 WPF app (.NET Framework, EF6) is kept in Git history
under the tag `v0-2019`.


Copyright © 2019 Polymindware.
