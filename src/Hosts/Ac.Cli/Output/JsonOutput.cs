using System;
using System.IO;
using System.Text.Encodings.Web;
using System.Text.Json;

namespace Ac.Cli.Output
{
    /// <summary>Writes indented JSON without escaping characters such as &gt; and '.</summary>
    public static class JsonOutput
    {
        private static readonly JsonSerializerOptions Options = new JsonSerializerOptions
        {
            WriteIndented = true,
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        };

        public static void Write(TextWriter writer, object value)
        {
            ArgumentNullException.ThrowIfNull(writer);
            writer.WriteLine(JsonSerializer.Serialize(value, Options));
        }
    }
}
