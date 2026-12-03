using System;
using System.Collections.Generic;
using System.Linq;
using Ac.Knowledge.Aggregates;

namespace Ac.Knowledge.Samples
{
    /// <summary>A comparable text form of everything in a knowledge base, used to check that two are equal.</summary>
    public static class KnowledgeBaseSnapshot
    {
        public static IReadOnlyList<string> Describe(KnowledgeBase knowledgeBase)
        {
            ArgumentNullException.ThrowIfNull(knowledgeBase);

            List<string> lines = new List<string>();
            lines.AddRange(knowledgeBase.Attributes.Select(a => "A " + a.Id + " " + a.Name + " " + a.Description));
            lines.AddRange(knowledgeBase.ConnectionTypes.Select(t => "T " + t.Id + " " + t.Name + " " + t.Rule + " " + string.Join(",", t.AttributeIds.OrderBy(i => i.Value))));
            lines.AddRange(knowledgeBase.Graphs.Select(g => "G " + g.Id + " " + g.Name + " " + g.Description + " " + g.EntryNodeId + " " + g.IsAbstract));
            lines.AddRange(knowledgeBase.Nodes.Select(n => "N " + n.Id + " " + n.Name + " " + n.GraphId + " " + n.Data + " " + string.Join(",", n.AttributeIds.OrderBy(i => i.Value))));
            lines.AddRange(knowledgeBase.Connections.Select(c =>
                "C " + c.Id + " " + c.NodeAId + ">" + c.NodeBId + " " + c.AToB.TypeId + "/" + c.AToB.Weight + " " + c.BToA.TypeId + "/" + c.BToA.Weight + " " + c.OverridesId + " " + c.GraphId));
            lines.Sort(StringComparer.Ordinal);
            return lines;
        }
    }
}
