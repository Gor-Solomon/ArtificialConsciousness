namespace Ac.Reasoning.Rules
{
    public enum RuleOutcome
    {
        /// <summary>Every clause holds.</summary>
        Holds,
        /// <summary>A clause was evaluated and is false.</summary>
        Fails,
        /// <summary>A clause could not be evaluated, for example because a.Mother is not stored. The connection is still refused.</summary>
        Undetermined,
    }
}
