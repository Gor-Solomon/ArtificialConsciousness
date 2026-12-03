using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Ac.Knowledge.Aggregates;
using Ac.Knowledge.Constants;
using Ac.Knowledge.Entities;
using Ac.Knowledge.Persistence.Repositories;
using Ac.Knowledge.Persistence.Tests.Support;
using Ac.Knowledge.Samples;
using Xunit;

namespace Ac.Knowledge.Persistence.Tests
{
    /// <summary>Saving and loading the knowledge base against a real SQL Server database.</summary>
    public class KnowledgeBaseRepositoryTests
    {
        [SqlServerFact]
        public async Task An_empty_database_loads_with_the_built_in_attributes()
        {
            using TestDatabase database = new TestDatabase();
            KnowledgeBaseRepository repository = new KnowledgeBaseRepository(database.Factory);

            KnowledgeBase loaded = await repository.LoadAsync(CancellationToken.None);

            Assert.Equal(BuiltInAttributes.All.Select(a => a.Id), loaded.Attributes.Select(a => a.Id).OrderBy(id => id.Value));
            Assert.Empty(loaded.Graphs);
        }

        [SqlServerFact]
        public async Task The_thesis_example_round_trips_with_its_ids()
        {
            using TestDatabase database = new TestDatabase();
            KnowledgeBaseRepository repository = new KnowledgeBaseRepository(database.Factory);
            KnowledgeBase original = HumanVanGogh.Build().KnowledgeBase;

            await repository.SaveAsync(original, CancellationToken.None);
            KnowledgeBase loaded = await repository.LoadAsync(CancellationToken.None);

            Assert.Equal(KnowledgeBaseSnapshot.Describe(original), KnowledgeBaseSnapshot.Describe(loaded));
        }

        [SqlServerFact]
        public async Task Saving_the_same_state_twice_changes_nothing()
        {
            using TestDatabase database = new TestDatabase();
            KnowledgeBaseRepository repository = new KnowledgeBaseRepository(database.Factory);
            KnowledgeBase original = HumanVanGogh.Build().KnowledgeBase;

            await repository.SaveAsync(original, CancellationToken.None);
            await repository.SaveAsync(original, CancellationToken.None);
            KnowledgeBase loaded = await repository.LoadAsync(CancellationToken.None);

            Assert.Equal(KnowledgeBaseSnapshot.Describe(original), KnowledgeBaseSnapshot.Describe(loaded));
        }

        [SqlServerFact]
        public async Task Edits_additions_and_removals_are_saved()
        {
            using TestDatabase database = new TestDatabase();
            KnowledgeBaseRepository repository = new KnowledgeBaseRepository(database.Factory);
            HumanVanGogh sample = HumanVanGogh.Build();
            await repository.SaveAsync(sample.KnowledgeBase, CancellationToken.None);

            KnowledgeBase kb = await repository.LoadAsync(CancellationToken.None);
            Node legs = kb.GetNode(sample.HumanLegs.NodeBId);
            kb.UpdateNode(legs.Id, "Legs", "two", legs.AttributeIds);
            AttributeDescription friend = kb.AddAttribute("Friend", "On our side");
            kb.UpdateGraph(sample.Human.Id, "Human", "A person", isAbstract: true);

            // Unwind Van Gogh: overrides first, then the IS A link, then its nodes and the graph itself.
            kb.RemoveConnection(sample.VanGoghEars.Id);
            kb.RemoveConnection(sample.VanGoghProfession.Id);
            kb.RemoveConnection(sample.VanGoghIsAHuman.Id);
            foreach (Node node in kb.GetNodesOfGraph(sample.VanGogh.Id))
            {
                kb.RemoveNode(node.Id);
            }

            kb.RemoveGraph(sample.VanGogh.Id);

            await repository.SaveAsync(kb, CancellationToken.None);
            KnowledgeBase loaded = await repository.LoadAsync(CancellationToken.None);

            Assert.Equal(KnowledgeBaseSnapshot.Describe(kb), KnowledgeBaseSnapshot.Describe(loaded));
            Assert.Equal("two", loaded.GetNode(legs.Id).Data);
            Assert.Equal("Friend", loaded.GetAttribute(friend.Id).Name);
            Assert.Null(loaded.FindGraph("Van Gogh"));
        }

        [SqlServerFact]
        public async Task Node_data_keeps_non_latin_text()
        {
            using TestDatabase database = new TestDatabase();
            KnowledgeBaseRepository repository = new KnowledgeBaseRepository(database.Factory);
            KnowledgeBaseBuilder builder = new KnowledgeBaseBuilder();
            Graph graph = builder.AddGraph("Painter");
            const string Armenian = "Նկարիչ";
            Connection profession = builder.AddProperty(graph, "Profession", Armenian);

            await repository.SaveAsync(builder.KnowledgeBase, CancellationToken.None);
            KnowledgeBase loaded = await repository.LoadAsync(CancellationToken.None);

            Assert.Equal(Armenian, loaded.GetNode(profession.NodeBId).Data);
        }

        [SqlServerFact]
        public async Task The_example_can_be_added_next_to_existing_data()
        {
            using TestDatabase database = new TestDatabase();
            KnowledgeBaseRepository repository = new KnowledgeBaseRepository(database.Factory);
            KnowledgeBaseBuilder builder = new KnowledgeBaseBuilder();
            Graph mine = builder.AddGraph("Bereshit");
            Connection myLink = builder.AddProperty(mine, "Barashat", null);
            await repository.SaveAsync(builder.KnowledgeBase, CancellationToken.None);

            KnowledgeBase kb = await repository.LoadAsync(CancellationToken.None);
            HumanVanGogh added = HumanVanGogh.AddTo(kb);
            await repository.SaveAsync(kb, CancellationToken.None);
            KnowledgeBase loaded = await repository.LoadAsync(CancellationToken.None);

            Assert.Equal(KnowledgeBaseSnapshot.Describe(kb), KnowledgeBaseSnapshot.Describe(loaded));
            Assert.NotNull(loaded.FindGraph("Bereshit"));
            Assert.Equal(myLink.NodeBId, loaded.GetConnection(myLink.Id).NodeBId);
            Assert.Equal(added.VanGoghEars.OverridesId, loaded.GetConnection(added.VanGoghEars.Id).OverridesId);
            Assert.Equal(builder.IsA.Id, loaded.FindConnectionType(ConnectionType.IsAName)!.Id);
        }

        [SqlServerFact]
        public async Task New_connections_can_override_other_new_connections_in_one_save()
        {
            using TestDatabase database = new TestDatabase();
            KnowledgeBaseRepository repository = new KnowledgeBaseRepository(database.Factory);
            KnowledgeBaseBuilder builder = new KnowledgeBaseBuilder();
            Graph a = builder.AddGraph("A");
            Graph b = builder.AddGraph("B");
            Graph c = builder.AddGraph("C");
            builder.AddInheritance(b, a);
            builder.AddInheritance(c, b);
            Connection sizeOfA = builder.AddProperty(a, "Size", "large");
            Connection sizeOfB = builder.AddProperty(b, "Size", "medium", sizeOfA.Id);
            builder.AddProperty(c, "Size", "small", sizeOfB.Id);

            await repository.SaveAsync(builder.KnowledgeBase, CancellationToken.None);
            KnowledgeBase loaded = await repository.LoadAsync(CancellationToken.None);

            Assert.Equal(KnowledgeBaseSnapshot.Describe(builder.KnowledgeBase), KnowledgeBaseSnapshot.Describe(loaded));
        }
    }
}
