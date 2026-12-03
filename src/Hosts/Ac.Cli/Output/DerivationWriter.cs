using System;
using System.Collections.Generic;
using System.IO;
using Ac.Reasoning.Derivations;

namespace Ac.Cli.Output
{
    /// <summary>Formats a derivation as text lines or as JSON-ready objects.</summary>
    public static class DerivationWriter
    {
        public static void Write(TextWriter writer, IReadOnlyList<DerivationStep> steps)
        {
            ArgumentNullException.ThrowIfNull(writer);
            ArgumentNullException.ThrowIfNull(steps);

            foreach (DerivationStep step in steps)
            {
                writer.WriteLine(
                    "  " + step.Kind.ToString().ToUpperInvariant().PadRight(11)
                    + " " + step.ConnectionId.ToString().PadRight(4)
                    + " " + step.Explanation);
            }
        }

        public static IReadOnlyList<object> ToJson(IReadOnlyList<DerivationStep> steps)
        {
            ArgumentNullException.ThrowIfNull(steps);

            List<object> result = new List<object>();
            foreach (DerivationStep step in steps)
            {
                result.Add(new
                {
                    kind = step.Kind.ToString().ToUpperInvariant(),
                    connection = step.ConnectionId.Value,
                    explanation = step.Explanation,
                });
            }

            return result;
        }
    }
}
