using System.IO;
using Ac.Knowledge.Aggregates;
using Ac.Knowledge.Entities;
using Ac.Knowledge.ValueObjects;

namespace Ac.Cli.Commands
{
    /// <summary>"ac graphs": lists every graph and its IS A parent.</summary>
    public sealed class GraphsCommand : ICommand
    {
        private readonly KnowledgeBase _knowledgeBase;
        private readonly TextWriter _output;

        public GraphsCommand(KnowledgeBase knowledgeBase, TextWriter output)
        {
            _knowledgeBase = knowledgeBase;
            _output = output;
        }

        public int Execute(string argument)
        {
            foreach (Graph graph in _knowledgeBase.Graphs)
            {
                string parent = string.Empty;
                Edge? parentEdge = _knowledgeBase.GetParentEdge(graph.Id);
                if (parentEdge != null)
                {
                    parent = "  IS A " + _knowledgeBase.FindGraphEnteredBy(parentEdge.ToNodeId)!.Name;
                }

                _output.WriteLine("  " + graph.Id.ToString().PadRight(4) + " " + graph.Name + parent);
            }

            return ExitCodes.Success;
        }
    }
}
