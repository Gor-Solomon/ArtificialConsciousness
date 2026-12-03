using Ac.Knowledge.Entities;

namespace Ac.Knowledge.ValueObjects
{
    /// <summary>A graph reached by following IS A, together with the IS A edge that reached it.</summary>
    public sealed class Ancestor
    {
        public Ancestor(Graph graph, Edge via)
        {
            Graph = graph;
            Via = via;
        }

        public Graph Graph { get; }

        public Edge Via { get; }
    }
}
