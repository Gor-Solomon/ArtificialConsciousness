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

        /// <summary>Returns a copy of this attribute with a new name and description.</summary>
        public AttributeDescription WithDetails(string name, string? description)
        {
            return new AttributeDescription(Id, name, description);
        }
    }
}
