namespace Ac.Knowledge.Persistence.Rows
{
    /// <summary>One row of [attributes].[AttributeDescription].</summary>
    public sealed class AttributeDescriptionRow
    {
        public int Id { get; set; }

        public string? Name { get; set; }

        public string? Description { get; set; }
    }
}
