using System;
using System.IO;
using Ac.Cli.Output;
using Ac.Cli.Parsing;
using Ac.Knowledge.Aggregates;
using Ac.Knowledge.Entities;
using Ac.Knowledge.Exceptions;
using Ac.Reasoning.Answers;
using Ac.Reasoning.Closure;
using Ac.Reasoning.Services;

namespace Ac.Cli.Commands
{
    /// <summary>"ac ask": answers a question and prints the derivation behind the answer.</summary>
    public sealed class AskCommand : ICommand
    {
        private readonly KnowledgeBase _knowledgeBase;
        private readonly IReasoner _reasoner;
        private readonly TextWriter _output;
        private readonly bool _json;

        public AskCommand(KnowledgeBase knowledgeBase, IReasoner reasoner, TextWriter output, bool json)
        {
            _knowledgeBase = knowledgeBase;
            _reasoner = reasoner;
            _output = output;
            _json = json;
        }

        public int Execute(string argument)
        {
            Question? question = QuestionParser.Parse(argument);
            if (question == null)
            {
                Console.Error.WriteLine("ac: cannot parse \"" + argument + "\". Try \"ears of Van Gogh\" or \"is Van Gogh a Human\".");
                return ExitCodes.UsageError;
            }

            switch (question.Kind)
            {
                case QuestionKind.IsA:
                    AnswerIsA(question);
                    break;
                case QuestionKind.Relation:
                    AnswerRelation(question);
                    break;
                default:
                    AnswerProperty(question);
                    break;
            }

            return ExitCodes.Success;
        }

        private void AnswerIsA(Question question)
        {
            Graph subject = GraphLookup.FindOrThrow(_knowledgeBase, question.Subject);
            Graph target = GraphLookup.FindOrThrow(_knowledgeBase, question.Term);
            IsAAnswer answer = _reasoner.IsA(subject.Id, target.Id);

            if (_json)
            {
                JsonOutput.Write(_output, new
                {
                    query = "is_a",
                    subject = answer.Subject,
                    target = answer.Target,
                    holds = answer.Holds,
                    derivation = DerivationWriter.ToJson(answer.Derivation),
                });
                return;
            }

            _output.WriteLine(answer.Subject + " IS A " + answer.Target + ": " + (answer.Holds ? "yes" : "not derivable"));
            DerivationWriter.Write(_output, answer.Derivation);
        }

        private void AnswerRelation(Question question)
        {
            Graph subject = GraphLookup.FindOrThrow(_knowledgeBase, question.Subject);
            Graph other = GraphLookup.FindOrThrow(_knowledgeBase, question.Other!);
            ConnectionType type = _knowledgeBase.FindConnectionType(question.Term)
                ?? throw new DomainException(DomainError.UnknownConnectionType, "There is no connection type named '" + question.Term + "'.");
            if (!subject.EntryNodeId.HasValue || !other.EntryNodeId.HasValue)
            {
                throw new DomainException(DomainError.UnknownNode, "Both graphs need an entry node to be related.");
            }

            RelationAnswer answer = _reasoner.Relates(subject.EntryNodeId.Value, type.Id, other.EntryNodeId.Value);
            if (_json)
            {
                JsonOutput.Write(_output, new
                {
                    query = "related",
                    from = answer.From,
                    type = answer.Type,
                    to = answer.To,
                    holds = answer.Holds,
                    origin = answer.Relation == null ? null : answer.Relation.Origin.ToString().ToUpperInvariant(),
                    weight = answer.Relation == null ? (decimal?)null : answer.Relation.Weight.Value,
                    derivation = DerivationWriter.ToJson(answer.Derivation),
                });
                return;
            }

            string verdict = "not derivable";
            if (answer.Relation != null)
            {
                string origin = answer.Relation.Origin == RelationOrigin.Stored ? "stored" : "derived, " + answer.Relation.Origin.ToString().ToLowerInvariant();
                verdict = "yes (" + origin + ", weight " + answer.Relation.Weight + ")";
            }

            _output.WriteLine(answer.From + " " + answer.Type + " " + answer.To + ": " + verdict);
            DerivationWriter.Write(_output, answer.Derivation);
        }

        private void AnswerProperty(Question question)
        {
            Graph subject = GraphLookup.FindOrThrow(_knowledgeBase, question.Subject);
            PropertyAnswer answer = _reasoner.GetProperty(subject.Id, question.Term);

            if (_json)
            {
                JsonOutput.Write(_output, new
                {
                    query = "property",
                    subject = answer.Subject,
                    property = answer.Property,
                    status = answer.Status.ToString().ToUpperInvariant(),
                    value = answer.Value,
                    node = answer.ValueNode == null ? (int?)null : answer.ValueNode.Id.Value,
                    definedIn = answer.DefinedIn == null ? null : answer.DefinedIn.Name,
                    derivation = DerivationWriter.ToJson(answer.Derivation),
                });
                return;
            }

            string inherited = string.Empty;
            if (answer.DefinedIn != null && answer.DefinedIn.Name != answer.Subject)
            {
                inherited = "   [inherited from " + answer.DefinedIn.Name + "]";
            }

            _output.WriteLine(answer.Property + " of " + answer.Subject + ": " + DescribeValue(answer) + inherited);
            DerivationWriter.Write(_output, answer.Derivation);
        }

        private static string DescribeValue(PropertyAnswer answer)
        {
            switch (answer.Status)
            {
                case AnswerStatus.Determined:
                    return answer.Value ?? "(has " + answer.ValueNode!.Name + ", no value stored)";
                case AnswerStatus.Ambiguous:
                    return "ambiguous";
                default:
                    return "undetermined";
            }
        }
    }
}
