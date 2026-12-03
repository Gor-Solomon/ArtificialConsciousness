using System.IO;
using Ac.Knowledge.Aggregates;
using Ac.Knowledge.Entities;
using Ac.Knowledge.ValueObjects;

namespace Ac.Cli.Commands
{
    /// <summary>"ac show": lists the nodes and connections of one graph.</summary>
    public sealed class ShowCommand : ICommand
    {
        private readonly KnowledgeBase _knowledgeBase;
        private readonly TextWriter _output;

        public ShowCommand(KnowledgeBase knowledgeBase, TextWriter output)
        {
            _knowledgeBase = knowledgeBase;
            _output = output;
        }

        public int Execute(string argument)
        {
            Graph graph = GraphLookup.FindOrThrow(_knowledgeBase, argument);
            _output.WriteLine(graph.Name + (graph.IsAbstract ? " (abstract)" : string.Empty) + " - " + graph.Description);

            foreach (Node node in _knowledgeBase.Nodes)
            {
                if (node.GraphId != graph.Id)
                {
                    continue;
                }

                string value = node.Data == null ? string.Empty : " = " + node.Data;
                string entry = graph.EntryNodeId == node.Id ? " [entry]" : string.Empty;
                _output.WriteLine("  " + node.Id.ToString().PadRight(4) + " " + node.Name + value + entry);
            }

            foreach (Connection connection in _knowledgeBase.Connections)
            {
                if (connection.GraphId != graph.Id)
                {
                    continue;
                }

                Edge edge = _knowledgeBase.GetEdgeFrom(connection, connection.NodeAId)
                    ?? _knowledgeBase.GetEdgeFrom(connection, connection.NodeBId)!;
                string overrides = connection.OverridesId.HasValue ? "   overrides " + connection.OverridesId.Value : string.Empty;
                _output.WriteLine(
                    "  " + connection.Id.ToString().PadRight(4) + " "
                    + _knowledgeBase.GetNode(edge.FromNodeId).Name
                    + " --" + edge.Type.Name + " (" + edge.Weight + ")--> "
                    + _knowledgeBase.GetNode(edge.ToNodeId).Name
                    + overrides);
            }

            return ExitCodes.Success;
        }
    }
}
