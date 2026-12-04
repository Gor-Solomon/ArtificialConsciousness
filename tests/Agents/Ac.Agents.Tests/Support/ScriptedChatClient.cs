using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.AI;

namespace Ac.Agents.Tests.Support
{
    /// <summary>
    /// A fake model that replies from a script, one reply per call, and records what it was sent. A reply may also be
    /// an exception to throw. Running past the end of the script fails the test.
    /// </summary>
    public sealed class ScriptedChatClient : IChatClient
    {
        private readonly Queue<Func<ChatResponse>> _script = new Queue<Func<ChatResponse>>();
        private readonly List<IReadOnlyList<ChatMessage>> _requests = new List<IReadOnlyList<ChatMessage>>();
        private readonly List<ChatOptions?> _options = new List<ChatOptions?>();

        /// <summary>What the loop sent on each call: a snapshot of the conversation at that moment.</summary>
        public IReadOnlyList<IReadOnlyList<ChatMessage>> Requests
        {
            get { return _requests; }
        }

        /// <summary>The options the loop sent on each call.</summary>
        public IReadOnlyList<ChatOptions?> Options
        {
            get { return _options; }
        }

        public ScriptedChatClient Then(ChatResponse reply)
        {
            _script.Enqueue(() => reply);
            return this;
        }

        public ScriptedChatClient ThenThrow(Exception exception)
        {
            _script.Enqueue(() => throw exception);
            return this;
        }

        /// <summary>Queues the same reply <paramref name="count"/> times; each call gets a fresh copy.</summary>
        public ScriptedChatClient ThenRepeat(int count, Func<int, ChatResponse> reply)
        {
            for (int index = 0; index < count; index++)
            {
                int call = index;
                _script.Enqueue(() => reply(call));
            }

            return this;
        }

        public Task<ChatResponse> GetResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            _requests.Add(messages.ToList());
            _options.Add(options);

            if (_script.Count == 0)
            {
                throw new InvalidOperationException("The script has no reply left for call " + _requests.Count + ".");
            }

            return Task.FromResult(_script.Dequeue()());
        }

        public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(
            IEnumerable<ChatMessage> messages,
            ChatOptions? options = null,
            CancellationToken cancellationToken = default)
        {
            throw new NotSupportedException("The agent loop does not stream.");
        }

        public object? GetService(Type serviceType, object? serviceKey = null)
        {
            return null;
        }

        public void Dispose()
        {
        }
    }
}
