using System;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;
using Ac.Knowledge.Aggregates;
using Ac.Knowledge.Persistence.Repositories;
using Ac.Knowledge.Services;
using Microsoft.EntityFrameworkCore;

namespace Ac.Desktop.ViewModels.Workspace
{
    /// <summary>
    /// The knowledge base the desktop app shows, and the only way the screens change it.
    /// Every change is applied to a copy and saved; only when the save succeeds does the copy become
    /// <see cref="Current"/>. So what the screens show is always what is in the database, and a change the
    /// domain refuses, or the database rejects, leaves both untouched.
    /// </summary>
    public sealed class KnowledgeWorkspace
    {
        private readonly IKnowledgeBaseRepository _repository;
        private readonly IConnectionRuleChecker _ruleChecker;
        private KnowledgeBase? _current;

        /// <param name="repository">Where the knowledge base is loaded from and saved to.</param>
        /// <param name="ruleChecker">Installed into every loaded knowledge base, so connection rules are enforced (ADR 0004).</param>
        public KnowledgeWorkspace(IKnowledgeBaseRepository repository, IConnectionRuleChecker ruleChecker)
        {
            ArgumentNullException.ThrowIfNull(repository);
            ArgumentNullException.ThrowIfNull(ruleChecker);
            _ruleChecker = ruleChecker;

            _repository = repository;
        }

        /// <summary>Raised after a load or a saved change.</summary>
        public event EventHandler? Changed;

        public bool IsLoaded
        {
            get { return _current != null; }
        }

        /// <summary>The saved knowledge base. Read it freely; change it only through <see cref="ChangeAsync{T}"/>.</summary>
        public KnowledgeBase Current
        {
            get
            {
                if (_current == null)
                {
                    throw new InvalidOperationException("The knowledge base has not been loaded yet.");
                }

                return _current;
            }
        }

        /// <summary>Loads the whole knowledge base. A row that breaks a domain rule surfaces as a DomainException naming the rule.</summary>
        /// <exception cref="PersistenceFailedException">The database cannot be reached or read.</exception>
        public async Task LoadAsync(CancellationToken cancellationToken)
        {
            try
            {
                KnowledgeBase loaded = await _repository.LoadAsync(cancellationToken);
                loaded.UseRuleChecker(_ruleChecker);
                _current = loaded;
            }
            catch (Exception exception) when (IsDatabaseFailure(exception))
            {
                throw new PersistenceFailedException("Cannot read the database: " + exception.Message, exception);
            }

            Changed?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// Applies <paramref name="change"/> to a copy of <see cref="Current"/>, saves the copy, and keeps it.
        /// A DomainException thrown by the change propagates and nothing is saved.
        /// </summary>
        /// <exception cref="PersistenceFailedException">The save failed; <see cref="Current"/> is unchanged.</exception>
        public async Task<T> ChangeAsync<T>(Func<KnowledgeBase, T> change, CancellationToken cancellationToken)
        {
            ArgumentNullException.ThrowIfNull(change);

            KnowledgeBase candidate = Current.Copy();
            T result = change(candidate);

            try
            {
                await _repository.SaveAsync(candidate, cancellationToken);
            }
            catch (Exception exception) when (IsDatabaseFailure(exception))
            {
                throw new PersistenceFailedException("Cannot save to the database; nothing was changed. " + exception.Message, exception);
            }

            _current = candidate;
            Changed?.Invoke(this, EventArgs.Empty);
            return result;
        }

        private static bool IsDatabaseFailure(Exception exception)
        {
            return exception is DbException || exception is DbUpdateException || exception is TimeoutException;
        }
    }
}
