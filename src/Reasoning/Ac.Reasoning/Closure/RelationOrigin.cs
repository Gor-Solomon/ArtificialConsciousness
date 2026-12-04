namespace Ac.Reasoning.Closure
{
    /// <summary>Why a relation holds: it is stored, or a connection type attribute derives it (ADR 0007).</summary>
    public enum RelationOrigin
    {
        /// <summary>A stored direction of a connection.</summary>
        Stored,
        /// <summary>The reverse of a relation whose type is Symmetric.</summary>
        Symmetric,
        /// <summary>A chain of two or more relations whose type is Transitive.</summary>
        Transitive,
        /// <summary>"a R a", from a type that is Reflexive. It rests on no connection.</summary>
        Reflexive,
    }
}
