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
  ac graphs                      list graphs
  ac seed                        save the thesis example into an empty ACDatabase
                                 (connection: AC_CONNECTION_STRING, default Server=.;Database=ACDatabase)";

        public static void Write(TextWriter writer)
        {
            ArgumentNullException.ThrowIfNull(writer);
            writer.WriteLine(Text);
        }
    }
}
