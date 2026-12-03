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

Design decisions are in [docs/adr](docs/adr).


Copyright © 2019 Polymindware.
