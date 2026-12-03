namespace Ac.Knowledge.Persistence.Rows
{
    /// <summary>One row of [connection].[ConnectionType].</summary>
    public sealed class ConnectionTypeRow
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string? ConnectionRule { get; set; }
    }
}
