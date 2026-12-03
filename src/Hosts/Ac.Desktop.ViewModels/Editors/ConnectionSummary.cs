namespace Ac.Desktop.ViewModels.Editors
{
    /// <summary>A read-only line describing a connection: both nodes and both directions.</summary>
    public sealed class ConnectionSummary
    {
        public ConnectionSummary(int id, string nodeA, string aToB, string bToA, string nodeB)
        {
            Id = id;
            NodeA = nodeA;
            AToB = aToB;
            BToA = bToA;
            NodeB = nodeB;
        }

        public int Id { get; }

        public string NodeA { get; }

        /// <summary>Type and weight of the A to B direction, for example "IS A 100".</summary>
        public string AToB { get; }

        public string BToA { get; }

        public string NodeB { get; }

        public override string ToString()
        {
            return "#" + Id + " " + NodeA + " " + AToB + " / " + BToA + " " + NodeB;
        }
    }
}
