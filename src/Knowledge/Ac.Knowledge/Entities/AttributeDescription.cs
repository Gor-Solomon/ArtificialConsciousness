using Ac.Knowledge.ValueObjects;

namespace Ac.Knowledge.Entities
{
    /// <summary>Named metadata attachable to nodes and connection types.</summary>
    public sealed class AttributeDescription
    {
        public AttributeDescription(AttributeId id, string name, string? description)
        {
            Id = id;
            Name = name;
            Description = description;
        }

        public AttributeId Id { get; }

        public string Name { get; }

        public string? Description { get; }
    }
}
