namespace Ac.Knowledge.ValueObjects
{
    /// <summary>
    /// Typed identifier backed by the integer identity column of <c>[graph.Graph]</c>.
    /// A typed id stops one kind of id from being passed where another is expected.
    /// </summary>
    public readonly record struct GraphId
    {
        public GraphId(int value)
        {
            Value = value;
        }

        public int Value { get; }

        public override string ToString()
        {
            return "G" + Value;
        }
    }
}
