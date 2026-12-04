namespace Ac.Reasoning.Derivations
{
    /// <summary>Why a stored connection appears in a derivation.</summary>
    public enum StepKind
    {
        /// <summary>An IS A connection followed from a graph to its parent.</summary>
        Inherits,

        /// <summary>The connection that supplied the answer.</summary>
        Supplies,

        /// <summary>An inherited connection that was replaced and therefore not used.</summary>
        Overridden,
        /// <summary>A stored connection read backwards, because its type is Symmetric (ADR 0007).</summary>
        Reversed,
    }
}
