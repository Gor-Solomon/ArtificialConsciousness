namespace Ac.Knowledge.Exceptions
{
    /// <summary>Every way the Knowledge context refuses an invalid state. Tests assert on these, not on messages.</summary>
    public enum DomainError
    {
        WeightOutOfRange,
        DuplicateName,
        UnknownGraph,
        UnknownNode,
        UnknownConnection,
        UnknownConnectionType,
        UnknownAttribute,
        EntryNodeNotInGraph,
        EntryNodeInUse,
        NoUsableDirection,
        EndpointOutsideGraph,
        InheritanceTargetNotEntryNode,
        InheritanceSourceNotEntryNode,
        SecondInheritanceParent,
        InheritanceCycle,
        OverrideWithoutGraph,
        OverrideTargetNotInAncestor,
        DuplicateOverride,
        DuplicateId,
        GraphNotEmpty,
        NodeHasConnections,
        ConnectionIsOverridden,
        InheritanceInUse,
        ConnectionTypeInUse,
        AttributeInUse,
        BuiltInAttributeReadOnly,
        TextTooLong,
        /// <summary>The connection breaks the rule of its type (ADR 0004).</summary>
        RuleViolated,
        /// <summary>A connection type's rule does not parse.</summary>
        InvalidRule,
        /// <summary>The type has a rule, but no rule checker is installed to evaluate it.</summary>
        RuleNotChecked,
    }
}
