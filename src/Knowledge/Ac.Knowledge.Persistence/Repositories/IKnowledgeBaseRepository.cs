using System.Threading;
using System.Threading.Tasks;
using Ac.Knowledge.Aggregates;

namespace Ac.Knowledge.Persistence.Repositories
{
    /// <summary>Loads and saves the whole knowledge base. The aggregate is small enough to hold in memory.</summary>
    public interface IKnowledgeBaseRepository
    {
        /// <summary>Loads every row and rebuilds the knowledge base, adding any missing built-in attributes.</summary>
        Task<KnowledgeBase> LoadAsync(CancellationToken cancellationToken);

        /// <summary>Makes the database equal to the knowledge base, in one transaction.</summary>
        Task SaveAsync(KnowledgeBase knowledgeBase, CancellationToken cancellationToken);
    }
}
