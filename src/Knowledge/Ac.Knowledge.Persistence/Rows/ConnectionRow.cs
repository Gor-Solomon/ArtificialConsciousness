namespace Ac.Knowledge.Persistence.Rows
{
    /// <summary>One row of [connection].[Connection]. The 2019 column OverwritesId keeps its spelling in the database.</summary>
    public sealed class ConnectionRow
    {
        public int Id { get; set; }

        public int NodeAId { get; set; }

        public int NodeBId { get; set; }

        public int A2BConnectionTypeId { get; set; }

        public int B2AConnectionTypeId { get; set; }

        public decimal WeightA2B { get; set; }

        public decimal WeightB2A { get; set; }

        public int? OverridesId { get; set; }

        public int? GraphId { get; set; }
    }
}
