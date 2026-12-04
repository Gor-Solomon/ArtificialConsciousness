namespace Ac.Reasoning.Rules
{
    /// <summary><c>a</c>, <c>b</c>, or <c>x.N</c>: the node that x is connected to by a connection type named N.</summary>
    public sealed class RuleTerm
    {
        public RuleTerm(RuleEndpoint endpoint, string? connectionTypeName)
        {
            Endpoint = endpoint;
            ConnectionTypeName = connectionTypeName;
        }

        public RuleEndpoint Endpoint { get; }

        /// <summary>N in <c>x.N</c>, or null for a bare endpoint.</summary>
        public string? ConnectionTypeName { get; }

        public override string ToString()
        {
            string endpoint = Endpoint == RuleEndpoint.A ? "a" : "b";
            return ConnectionTypeName == null ? endpoint : endpoint + "." + ConnectionTypeName;
        }
    }
}
