using System;
using System.IO;

namespace Ac.Cli
{
    /// <summary>Writes the help text.</summary>
    public static class Usage
    {
        private const string Text = @"usage:
  ac ask ""<question>"" [--json]   e.g. ""ears of Van Gogh"", ""is Van Gogh a Human""
  ac show ""<graph>""              list a graph's nodes and connections
  ac ask ""are <X> and <Y> related by <type>""   stored, or derived when the type is Symmetric, Transitive or Reflexive
  ac graphs                      list graphs
  ac bench [folder]              score the reference reasoner on evals/benchmark/v0 (run from the repository root)
  ac check                       report connections in ACDatabase that break their type's rule (read-only)
  ac seed                        add the thesis example to ACDatabase, keeping existing data
                                 (connection: AC_CONNECTION_STRING, default Server=.;Database=ACDatabase)";

        public static void Write(TextWriter writer)
        {
            ArgumentNullException.ThrowIfNull(writer);
            writer.WriteLine(Text);
        }
    }
}
