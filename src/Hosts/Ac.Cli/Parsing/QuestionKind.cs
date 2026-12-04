namespace Ac.Cli.Parsing
{
    public enum QuestionKind
    {
        /// <summary>"is X a Y"</summary>
        IsA,

        /// <summary>"P of X"</summary>
        Property,
        /// <summary>"are X and Y related by R"</summary>
        Relation,
    }
}
