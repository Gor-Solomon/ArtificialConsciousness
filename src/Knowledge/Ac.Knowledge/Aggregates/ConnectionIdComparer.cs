using System.Collections.Generic;
using Ac.Knowledge.ValueObjects;

namespace Ac.Knowledge.Aggregates
{
    /// <summary>Orders connections by their numeric id, so iteration is deterministic.</summary>
    internal sealed class ConnectionIdComparer : IComparer<ConnectionId>
    {
        public int Compare(ConnectionId x, ConnectionId y)
        {
            return x.Value.CompareTo(y.Value);
        }
    }
}
