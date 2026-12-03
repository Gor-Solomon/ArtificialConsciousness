namespace Ac.Knowledge.ValueObjects
{
    /// <summary>
    /// Typed identifier backed by the integer identity column of <c>[connection.ConnectionType]</c>.
    /// A typed id stops one kind of id from being passed where another is expected.
    /// </summary>
    public readonly record struct ConnectionTypeId
    {
        public ConnectionTypeId(int value)
        {
            Value = value;
        }

        public int Value { get; }

        public override string ToString()
        {
            return "T" + Value;
        }
    }
}
