namespace Ac.Desktop.ViewModels.Editors
{
    /// <summary>A read-only line describing one direction of a connection as seen from a node.</summary>
    public sealed class EdgeSummary
    {
        public EdgeSummary(int connectionId, string otherNode, string type, decimal weight)
        {
            ConnectionId = connectionId;
            OtherNode = otherNode;
            Type = type;
            Weight = weight;
        }

        public int ConnectionId { get; }

        public string OtherNode { get; }

        public string Type { get; }

        public decimal Weight { get; }

        public override string ToString()
        {
            return "#" + ConnectionId + " " + Type + " " + OtherNode + " " + Weight;
        }
    }
}
