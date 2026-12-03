namespace Ac.Knowledge.Constants
{
    /// <summary>
    /// Text lengths of the 2019 schema (NVARCHAR sizes). The schema is preserved, so the domain refuses longer
    /// text up front instead of letting the database reject it on save.
    /// </summary>
    public static class SchemaLimits
    {
        public const int NameLength = 50;
        public const int DescriptionLength = 150;
        public const int RuleLength = 2000;
    }
}
