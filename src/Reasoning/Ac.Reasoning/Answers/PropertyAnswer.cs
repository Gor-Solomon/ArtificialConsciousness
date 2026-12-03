using System.Collections.Generic;
using Ac.Knowledge.Entities;
using Ac.Reasoning.Derivations;

namespace Ac.Reasoning.Answers
{
    /// <summary>
    /// The answer to "property P of graph X". It carries the ids it rests on, so a later grounding
    /// check can confirm that a cited derivation is real and sufficient.
    /// </summary>
    public sealed class PropertyAnswer
    {
        public PropertyAnswer(
            string subject,
            string property,
            AnswerStatus status,
            Node? valueNode,
            Graph? definedIn,
            IReadOnlyList<DerivationStep> derivation)
        {
            Subject = subject;
            Property = property;
            Status = status;
            ValueNode = valueNode;
            DefinedIn = definedIn;
            Derivation = derivation;
        }

        public string Subject { get; }

        public string Property { get; }

        public AnswerStatus Status { get; }

        /// <summary>The node that holds the answer, or null when undetermined or ambiguous.</summary>
        public Node? ValueNode { get; }

        /// <summary>The graph in the IS A chain where the answer was found.</summary>
        public Graph? DefinedIn { get; }

        public IReadOnlyList<DerivationStep> Derivation { get; }

        /// <summary>The stored value, or null when the property exists but has no value (for example Human's Profession).</summary>
        public string? Value
        {
            get { return ValueNode == null ? null : ValueNode.Data; }
        }
    }
}
