using System;
using Ac.Knowledge.Aggregates;
using Ac.Knowledge.Entities;
using Ac.Knowledge.Exceptions;

namespace Ac.Cli.Commands
{
    /// <summary>Resolves a graph name typed by the user.</summary>
    public static class GraphLookup
    {
        public static Graph FindOrThrow(KnowledgeBase knowledgeBase, string name)
        {
            ArgumentNullException.ThrowIfNull(knowledgeBase);
            ArgumentNullException.ThrowIfNull(name);

            Graph? graph = knowledgeBase.FindGraph(name.Trim());
            if (graph == null)
            {
                throw new DomainException(DomainError.UnknownGraph, "no graph named '" + name.Trim() + "'. Try: ac graphs");
            }

            return graph;
        }
    }
}
