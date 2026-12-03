using System.Threading;
using System.Threading.Tasks;
using Ac.Knowledge.Aggregates;
using Ac.Knowledge.Persistence.Repositories;

namespace Ac.Desktop.ViewModels.Tests.Support
{
    /// <summary>A repository that keeps the "database" in memory, as a copy, and can be told to fail.</summary>
    public sealed class InMemoryRepository : IKnowledgeBaseRepository
    {
        public InMemoryRepository(KnowledgeBase stored)
        {
            Stored = stored.Copy();
        }

        /// <summary>What a reload would return: the last saved state.</summary>
        public KnowledgeBase Stored { get; private set; }

        public int SaveCount { get; private set; }

        public bool FailSaves { get; set; }

        public bool FailLoads { get; set; }

        public Task<KnowledgeBase> LoadAsync(CancellationToken cancellationToken)
        {
            if (FailLoads)
            {
                throw new FakeDatabaseException("Server not found.");
            }

            return Task.FromResult(Stored.Copy());
        }

        public Task SaveAsync(KnowledgeBase knowledgeBase, CancellationToken cancellationToken)
        {
            if (FailSaves)
            {
                throw new FakeDatabaseException("Connection lost.");
            }

            Stored = knowledgeBase.Copy();
            SaveCount++;
            return Task.CompletedTask;
        }
    }
}
