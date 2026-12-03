namespace Ac.Knowledge.Persistence.Rows
{
    /// <summary>One row of [node].[NodeAttribute]: an attribute attached to a node.</summary>
    public sealed class NodeAttributeRow
    {
        public int NodeId { get; set; }

        public int AttributeId { get; set; }
    }
}
