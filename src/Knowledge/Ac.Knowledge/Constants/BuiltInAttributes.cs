using System.Collections.Generic;
using Ac.Knowledge.Entities;
using Ac.Knowledge.ValueObjects;

namespace Ac.Knowledge.Constants
{
    /// <summary>
    /// Attribute ids that are part of the 2019 data contract (<c>AttributesTypesEnum</c>).
    /// The gap between 5 and 12 is preserved deliberately.
    /// </summary>
    public static class BuiltInAttributes
    {
        public static readonly AttributeId Transitive = new AttributeId(1);
        public static readonly AttributeId Symmetric = new AttributeId(2);
        public static readonly AttributeId Reflexive = new AttributeId(3);
        public static readonly AttributeId Abstract = new AttributeId(4);
        public static readonly AttributeId Instance = new AttributeId(5);
        public static readonly AttributeId EntryNode = new AttributeId(12);

        private static readonly AttributeDescription[] Descriptions =
        {
            new AttributeDescription(Transitive, "Transitive", "a R b and b R c imply a R c"),
            new AttributeDescription(Symmetric, "Symmetric", "a R b implies b R a"),
            new AttributeDescription(Reflexive, "Reflexive", "a R a holds for every a"),
            new AttributeDescription(Abstract, "Abstract", "A concept that is not itself an instance"),
            new AttributeDescription(Instance, "Instance", "A concrete individual"),
            new AttributeDescription(EntryNode, "Entry node", "The node that stands for its graph"),
        };

        public static IReadOnlyList<AttributeDescription> All
        {
            get { return Descriptions; }
        }

        /// <summary>True for the six attributes of the 2019 contract. They cannot be renamed or deleted.</summary>
        public static bool IsBuiltIn(AttributeId attributeId)
        {
            foreach (AttributeDescription description in Descriptions)
            {
                if (description.Id == attributeId)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
