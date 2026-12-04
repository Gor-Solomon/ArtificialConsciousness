using System;
using System.IO;
using System.Linq;
using Ac.Evaluation.Documents;
using Ac.Knowledge.Aggregates;
using Ac.Knowledge.Constants;
using Ac.Knowledge.Entities;
using Ac.Knowledge.ValueObjects;
using Ac.Reasoning.Answers;
using Ac.Reasoning.Derivations;
using Ac.Reasoning.Rules;
using Ac.Reasoning.Services;

namespace Ac.Evaluation.Loading
{
    /// <summary>
    /// Builds a knowledge base from a <see cref="WorldDocument"/> through the kernel's own API, with the rule checker
    /// installed, so a world that breaks any rule (a sibling link the Brother rule refuses, say) does not load.
    /// </summary>
    public static class WorldBuilder
    {
        public static KnowledgeBase Build(WorldDocument world)
        {
            ArgumentNullException.ThrowIfNull(world);

            KnowledgeBase knowledgeBase = KnowledgeBase.CreateWithBuiltInAttributes();
            knowledgeBase.UseRuleChecker(new RuleChecker());

            foreach (ConnectionTypeEntry type in world.ConnectionTypes)
            {
                AttributeId[] attributes = type.Attributes.Select(name => FindAttribute(knowledgeBase, name)).ToArray();
                knowledgeBase.AddConnectionType(type.Name, type.Rule, attributes);
            }

            ConnectionType isA = RequireType(knowledgeBase, ConnectionType.IsAName);
            ConnectionType haveA = RequireType(knowledgeBase, "Have A");
            Direction absent = new Direction(RequireType(knowledgeBase, ConnectionType.NoneName).Id, Weight.Zero);

            foreach (GraphEntry entry in world.Graphs)
            {
                Graph graph = knowledgeBase.AddGraph(entry.Name, entry.Description, entry.Abstract);
                AttributeId kind = entry.Abstract ? BuiltInAttributes.Abstract : BuiltInAttributes.Instance;
                Node entryNode = knowledgeBase.AddNode(graph.Id, entry.Name, null, BuiltInAttributes.EntryNode, kind);
                knowledgeBase.SetEntryNode(graph.Id, entryNode.Id);
                if (entry.IsA != null)
                {
                    Graph parent = RequireGraph(knowledgeBase, entry.IsA);
                    knowledgeBase.AddConnection(entryNode.Id, parent.EntryNodeId!.Value, new Direction(isA.Id, Weight.Full), absent, graph.Id, null);
                }
            }

            foreach (PropertyEntry entry in world.Properties)
            {
                Graph graph = RequireGraph(knowledgeBase, entry.Graph);
                ConnectionId? overridesId = entry.Overrides ? FindInherited(knowledgeBase, graph, entry.Name) : null;
                Node node = knowledgeBase.AddNode(graph.Id, entry.Name, entry.Value);
                knowledgeBase.AddConnection(graph.EntryNodeId!.Value, node.Id, new Direction(haveA.Id, Weight.Full), absent, graph.Id, overridesId);
            }

            foreach (RelationEntry entry in world.Relations)
            {
                Graph from = RequireGraph(knowledgeBase, entry.From);
                Graph to = RequireGraph(knowledgeBase, entry.To);
                ConnectionType type = RequireType(knowledgeBase, entry.Type);
                knowledgeBase.AddConnection(
                    from.EntryNodeId!.Value,
                    to.EntryNodeId!.Value,
                    new Direction(type.Id, new Weight(entry.Weight)),
                    absent,
                    from.Id,
                    null);
            }

            return knowledgeBase;
        }

        /// <summary>The connection that the graph's parent chain supplies for <paramref name="name"/>.</summary>
        private static ConnectionId FindInherited(KnowledgeBase knowledgeBase, Graph graph, string name)
        {
            Edge? parentEdge = knowledgeBase.GetParentEdge(graph.Id);
            Graph? parent = parentEdge == null ? null : knowledgeBase.FindGraphEnteredBy(parentEdge.ToNodeId);
            PropertyAnswer? inherited = parent == null ? null : new Reasoner(knowledgeBase).GetProperty(parent.Id, name);
            if (inherited == null || inherited.Status != AnswerStatus.Determined)
            {
                throw new InvalidDataException("'" + graph.Name + "' overrides '" + name + "', but inherits no single '" + name + "' to override.");
            }

            return inherited.Derivation.Last(step => step.Kind == StepKind.Supplies).ConnectionId;
        }

        private static Graph RequireGraph(KnowledgeBase knowledgeBase, string name)
        {
            return knowledgeBase.FindGraph(name) ?? throw new InvalidDataException("No graph named '" + name + "' is listed before it is used.");
        }

        private static ConnectionType RequireType(KnowledgeBase knowledgeBase, string name)
        {
            return knowledgeBase.FindConnectionType(name) ?? throw new InvalidDataException("No connection type named '" + name + "'.");
        }

        private static AttributeId FindAttribute(KnowledgeBase knowledgeBase, string name)
        {
            AttributeDescription? attribute = knowledgeBase.FindAttribute(name);
            return attribute == null ? throw new InvalidDataException("No attribute named '" + name + "'.") : attribute.Id;
        }
    }
}
