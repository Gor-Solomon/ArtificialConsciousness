namespace Ac.Knowledge.Persistence.Rows
{
    /// <summary>One row of [node].[Node].</summary>
    public sealed class NodeRow
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public int GraphId { get; set; }

        public string? Data { get; set; }
    }
}
