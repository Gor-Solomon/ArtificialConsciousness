namespace Ac.Knowledge.Persistence.Rows
{
    /// <summary>One row of [graph].[Graph]. The 2019 column EnteryNodeId keeps its spelling in the database.</summary>
    public sealed class GraphRow
    {
        public int Id { get; set; }

        public string? Name { get; set; }

        public int? EntryNodeId { get; set; }

        public string? Description { get; set; }

        public bool IsAbstract { get; set; }
    }
}
