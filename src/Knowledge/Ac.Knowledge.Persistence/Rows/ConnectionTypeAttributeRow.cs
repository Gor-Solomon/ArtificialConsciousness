namespace Ac.Knowledge.Persistence.Rows
{
    /// <summary>One row of [connection].[ConnectionTypeAttributes]: an attribute attached to a connection type.</summary>
    public sealed class ConnectionTypeAttributeRow
    {
        public int ConnectionTypeId { get; set; }

        public int AttributeId { get; set; }
    }
}
