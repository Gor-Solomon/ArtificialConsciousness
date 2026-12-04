using Ac.Evaluation.Documents;

namespace Ac.Evaluation.Answering
{
    /// <summary>Something that answers benchmark questions: the reasoner today, agents in later experiments.</summary>
    public interface IAnswerer
    {
        /// <summary>A value, a graph name, or one of <see cref="AnswerWords"/>.</summary>
        string Answer(QuestionEntry question);
    }
}
