using System;
using System.Collections.Generic;

namespace Ac.Evaluation.Documents
{
    /// <summary>A connection type; attributes are named as in the built-in list (Transitive, Symmetric, Reflexive).</summary>
    public sealed class ConnectionTypeEntry
    {
        public string Name { get; init; } = string.Empty;

        public string? Rule { get; init; }

        public IReadOnlyList<string> Attributes { get; init; } = Array.Empty<string>();
    }
}
