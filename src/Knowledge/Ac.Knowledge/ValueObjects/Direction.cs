namespace Ac.Knowledge.ValueObjects
{
    /// <summary>One direction of a full-duplex connection: its type and its weight (ADR 0002).</summary>
    public sealed class Direction
    {
        public Direction(ConnectionTypeId typeId, Weight weight)
        {
            TypeId = typeId;
            Weight = weight;
        }

        public ConnectionTypeId TypeId { get; }

        public Weight Weight { get; }
    }
}
