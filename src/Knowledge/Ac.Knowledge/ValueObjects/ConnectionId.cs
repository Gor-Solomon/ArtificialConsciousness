namespace Ac.Knowledge.ValueObjects
{
    /// <summary>
    /// Typed identifier backed by the integer identity column of <c>[connection.Connection]</c>.
    /// A typed id stops one kind of id from being passed where another is expected.
    /// </summary>
    public readonly record struct ConnectionId
    {
        public ConnectionId(int value)
        {
            Value = value;
        }

        public int Value { get; }

        public override string ToString()
        {
            return "C" + Value;
        }
    }
}
