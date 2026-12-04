using System.Collections.Generic;
using Ac.Reasoning.Closure;
using Ac.Reasoning.Derivations;

namespace Ac.Reasoning.Answers
{
    /// <summary>The answer to "does X stand in relation R to Y", with the stored connections it rests on.</summary>
    public sealed class RelationAnswer
    {
        public RelationAnswer(string from, string type, string to, Relation? relation, IReadOnlyList<DerivationStep> derivation)
        {
            From = from;
            Type = type;
            To = to;
            Relation = relation;
            Derivation = derivation;
        }

        public string From { get; }

        public string Type { get; }

        public string To { get; }

        /// <summary>The stored or derived relation, or null when none follows from what is stored.</summary>
        public Relation? Relation { get; }

        /// <summary>False means "not derivable", never "known to be false".</summary>
        public bool Holds
        {
            get { return Relation != null; }
        }

        public IReadOnlyList<DerivationStep> Derivation { get; }
    }
}
