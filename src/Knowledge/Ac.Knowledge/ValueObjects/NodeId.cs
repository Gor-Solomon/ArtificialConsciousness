namespace Ac.Knowledge.ValueObjects
{
    /// <summary>
    /// Typed identifier backed by the integer identity column of <c>[node.Node]</c>.
    /// A typed id stops one kind of id from being passed where another is expected.
    /// </summary>
    public readonly record struct NodeId
    {
        public NodeId(int value)
        {
            Value = value;
        }

        public int Value { get; }

        public override string ToString()
        {
            return "N" + Value;
        }
    }
}
