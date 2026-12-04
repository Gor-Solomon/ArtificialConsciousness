using System;
using System.Collections.Generic;

namespace Ac.Evaluation.Documents
{
    /// <summary>The benchmark world as stored in world.json. Graphs, properties and relations are added in file order.</summary>
    public sealed class WorldDocument
    {
        public string Version { get; init; } = string.Empty;

        public string Description { get; init; } = string.Empty;

        public IReadOnlyList<ConnectionTypeEntry> ConnectionTypes { get; init; } = Array.Empty<ConnectionTypeEntry>();

        public IReadOnlyList<GraphEntry> Graphs { get; init; } = Array.Empty<GraphEntry>();

        public IReadOnlyList<PropertyEntry> Properties { get; init; } = Array.Empty<PropertyEntry>();

        public IReadOnlyList<RelationEntry> Relations { get; init; } = Array.Empty<RelationEntry>();
    }
}
