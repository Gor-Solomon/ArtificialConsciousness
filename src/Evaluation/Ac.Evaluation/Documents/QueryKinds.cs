namespace Ac.Evaluation.Documents
{
    /// <summary>The query kinds a question may use.</summary>
    public static class QueryKinds
    {
        /// <summary>The value of property Name of Subject.</summary>
        public const string Property = "property";

        /// <summary>The graph Subject is connected to by type Name (for example Pim's Mother).</summary>
        public const string Related = "related";

        /// <summary>Does Subject IS A Target hold?</summary>
        public const string IsA = "isA";

        /// <summary>Does Subject stand in relation Name to Target, stored or derived?</summary>
        public const string Relation = "relation";

        /// <summary>Would the rule of type Name allow a connection from Subject to Target?</summary>
        public const string Rule = "rule";
    }
}
