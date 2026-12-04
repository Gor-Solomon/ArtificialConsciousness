using System;
using System.IO;
using Ac.Evaluation.Documents;
using Ac.Knowledge.Aggregates;
using Ac.Knowledge.Entities;
using Ac.Reasoning.Answers;
using Ac.Reasoning.Rules;
using Ac.Reasoning.Services;

namespace Ac.Evaluation.Answering
{
    /// <summary>
    /// Answers from the structured query with the deterministic reasoner. It defines the answer key: every later
    /// condition (a model alone, a model with graph tools, several agents) is scored against what this one says.
    /// </summary>
    public sealed class ReferenceAnswerer : IAnswerer
    {
        private readonly KnowledgeBase _knowledgeBase;
        private readonly Reasoner _reasoner;

        public ReferenceAnswerer(KnowledgeBase knowledgeBase)
        {
            ArgumentNullException.ThrowIfNull(knowledgeBase);
            _knowledgeBase = knowledgeBase;
            _reasoner = new Reasoner(knowledgeBase);
        }

        public string Answer(QuestionEntry question)
        {
            ArgumentNullException.ThrowIfNull(question);
            QueryEntry query = question.Query;
            Graph subject = RequireGraph(query.Subject);

            switch (query.Kind)
            {
                case QueryKinds.Property:
                    return Describe(_reasoner.GetProperty(subject.Id, RequireName(question)), byNodeName: false);
                case QueryKinds.Related:
                    return Describe(_reasoner.GetRelated(subject.Id, RequireName(question)), byNodeName: true);
                case QueryKinds.IsA:
                    return _reasoner.IsA(subject.Id, RequireTarget(question).Id).Holds ? AnswerWords.Yes : AnswerWords.Undetermined;
                case QueryKinds.Relation:
                    return _reasoner.Relates(subject.EntryNodeId!.Value, RequireType(question).Id, RequireTarget(question).EntryNodeId!.Value).Holds
                        ? AnswerWords.Yes
                        : AnswerWords.Undetermined;
                case QueryKinds.Rule:
                    return CheckRule(question, subject);
                default:
                    throw new InvalidDataException(question.Id + ": unknown query kind '" + query.Kind + "'.");
            }
        }

        private string CheckRule(QuestionEntry question, Graph subject)
        {
            ConnectionType type = RequireType(question);
            if (string.IsNullOrWhiteSpace(type.Rule))
            {
                throw new InvalidDataException(question.Id + ": type '" + type.Name + "' has no rule.");
            }

            RuleVerdict verdict = new RuleEvaluator(_knowledgeBase, _reasoner)
                .Evaluate(RuleParser.Parse(type.Rule), subject.EntryNodeId!.Value, RequireTarget(question).EntryNodeId!.Value);
            return verdict.Holds ? AnswerWords.Allowed : AnswerWords.Refused;
        }

        private static string Describe(PropertyAnswer answer, bool byNodeName)
        {
            if (answer.Status != AnswerStatus.Determined)
            {
                return AnswerWords.Undetermined;
            }

            return byNodeName ? answer.ValueNode!.Name : answer.Value ?? answer.ValueNode!.Name;
        }

        private Graph RequireGraph(string name)
        {
            return _knowledgeBase.FindGraph(name) ?? throw new InvalidDataException("No graph named '" + name + "'.");
        }

        private Graph RequireTarget(QuestionEntry question)
        {
            return RequireGraph(question.Query.Target ?? throw new InvalidDataException(question.Id + " needs a target."));
        }

        private static string RequireName(QuestionEntry question)
        {
            return question.Query.Name ?? throw new InvalidDataException(question.Id + " needs a name.");
        }

        private ConnectionType RequireType(QuestionEntry question)
        {
            string name = RequireName(question);
            return _knowledgeBase.FindConnectionType(name) ?? throw new InvalidDataException(question.Id + ": no connection type named '" + name + "'.");
        }
    }
}
