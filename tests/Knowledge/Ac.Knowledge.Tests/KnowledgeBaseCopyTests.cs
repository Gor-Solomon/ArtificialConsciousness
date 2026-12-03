using Ac.Knowledge.Aggregates;
using Ac.Knowledge.Entities;
using Ac.Knowledge.Samples;
using Xunit;

namespace Ac.Knowledge.Tests
{
    /// <summary>The desktop app applies every change to a copy first, so a copy must be equal and independent.</summary>
    public class KnowledgeBaseCopyTests
    {
        [Fact]
        public void Copy_has_the_same_contents_and_ids()
        {
            KnowledgeBase original = HumanVanGogh.Build().KnowledgeBase;

            KnowledgeBase copy = original.Copy();

            Assert.Equal(KnowledgeBaseSnapshot.Describe(original), KnowledgeBaseSnapshot.Describe(copy));
        }

        [Fact]
        public void Changing_the_copy_leaves_the_original_unchanged()
        {
            HumanVanGogh example = HumanVanGogh.Build();
            KnowledgeBase original = example.KnowledgeBase;
            int graphsBefore = original.Graphs.Count;

            KnowledgeBase copy = original.Copy();
            copy.AddGraph("Painter", null, isAbstract: false);
            copy.UpdateGraph(example.Human.Id, "Person", null, isAbstract: true);

            Assert.Equal(graphsBefore, original.Graphs.Count);
            Graph human = original.GetGraph(example.Human.Id);
            Assert.Equal("Human", human.Name);
            Assert.Null(original.FindGraph("Painter"));
        }
    }
}
