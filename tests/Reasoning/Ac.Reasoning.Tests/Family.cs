using Ac.Knowledge.Aggregates;
using Ac.Knowledge.Entities;
using Ac.Knowledge.Samples;
using Ac.Knowledge.ValueObjects;

namespace Ac.Reasoning.Tests
{
    /// <summary>
    /// Invented people for the rule tests. Pim and Lux share mother Ora and father Bram; Kai has mother Wenna;
    /// Nix has a mother and no father; Rufus is a Dog. Every person IS A Human, except Rufus.
    /// </summary>
    public sealed class Family
    {
        public Family()
        {
            Builder = new KnowledgeBaseBuilder();
            KnowledgeBase knowledgeBase = Builder.KnowledgeBase;
            Mother = knowledgeBase.AddConnectionType("Mother", null);
            Father = knowledgeBase.AddConnectionType("Father", null);
            Brother = knowledgeBase.AddConnectionType("Is Brother", HumanVanGogh.BrotherRule);

            Human = Builder.AddGraph("Human");
            Dog = Builder.AddGraph("Dog");
            Ora = Person("Ora");
            Wenna = Person("Wenna");
            Bram = Person("Bram");
            Pim = Person("Pim");
            Lux = Person("Lux");
            Kai = Person("Kai");
            Nix = Person("Nix");
            Rufus = Builder.AddGraph("Rufus");
            Builder.AddInheritance(Rufus, Dog);

            Parent(Pim, Mother, Ora);
            Parent(Pim, Father, Bram);
            Parent(Lux, Mother, Ora);
            Parent(Lux, Father, Bram);
            Parent(Kai, Mother, Wenna);
            Parent(Kai, Father, Bram);
            Parent(Nix, Mother, Ora);
            Parent(Rufus, Mother, Ora);
            Parent(Rufus, Father, Bram);
        }

        public KnowledgeBaseBuilder Builder { get; }

        public KnowledgeBase KnowledgeBase
        {
            get { return Builder.KnowledgeBase; }
        }

        public ConnectionType Mother { get; }

        public ConnectionType Father { get; }

        public ConnectionType Brother { get; }

        public Graph Human { get; }

        public Graph Dog { get; }

        public Graph Ora { get; }

        public Graph Wenna { get; }

        public Graph Bram { get; }

        public Graph Pim { get; }

        public Graph Lux { get; }

        public Graph Kai { get; }

        public Graph Nix { get; }

        public Graph Rufus { get; }

        /// <summary>Adds "from Is Brother to" as a stored connection between two entry nodes (a connection with no graph).</summary>
        public Connection AddBrothers(Graph from, Graph to)
        {
            return KnowledgeBase.AddConnection(
                from.EntryNodeId!.Value,
                to.EntryNodeId!.Value,
                KnowledgeBaseBuilder.Forward(Brother),
                Builder.Absent,
                null,
                null);
        }

        private Graph Person(string name)
        {
            Graph graph = Builder.AddGraph(name);
            Builder.AddInheritance(graph, Human);
            return graph;
        }

        private void Parent(Graph child, ConnectionType type, Graph parent)
        {
            KnowledgeBase.AddConnection(
                child.EntryNodeId!.Value,
                parent.EntryNodeId!.Value,
                KnowledgeBaseBuilder.Forward(type),
                Builder.Absent,
                child.Id,
                null);
        }
    }
}
