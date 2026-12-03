using System.Collections.Generic;
using System.Linq;
using Ac.Knowledge.Aggregates;
using Ac.Knowledge.ValueObjects;

namespace Ac.Desktop.ViewModels.Editors
{
    /// <summary>Turns a set of attribute ids into check boxes and back.</summary>
    public static class AttributeChoices
    {
        /// <summary>One check box per attribute of the knowledge base, in id order; those in <paramref name="selected"/> are checked.</summary>
        public static IReadOnlyList<AttributeChoice> Create(KnowledgeBase knowledgeBase, IReadOnlySet<AttributeId> selected)
        {
            return knowledgeBase.Attributes
                .OrderBy(attribute => attribute.Id.Value)
                .Select(attribute => new AttributeChoice(attribute.Id.Value, attribute.Name, selected.Contains(attribute.Id)))
                .ToList();
        }

        public static AttributeId[] Selected(IEnumerable<AttributeChoice> choices)
        {
            return choices
                .Where(choice => choice.IsSelected)
                .Select(choice => new AttributeId(choice.Id))
                .ToArray();
        }
    }
}
