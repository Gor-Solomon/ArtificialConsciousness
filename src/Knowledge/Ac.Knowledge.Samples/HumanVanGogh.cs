using Ac.Knowledge.Aggregates;
using Ac.Knowledge.Constants;
using Ac.Knowledge.Entities;
using Ac.Knowledge.ValueObjects;

namespace Ac.Knowledge.Samples
{
    /// <summary>
    /// The worked example from thesis ch. 5 (defence slide 7): Van Gogh IS A Human, overriding ears
    /// and profession. Connection ids come out as in the thesis, with its id errors corrected:
    /// Ears is C2 and Profession is C4 (the thesis pointed the overrides at C3 and C5), and the
    /// IS A connection is C6 (the thesis used 6 twice). "Head" from the thesis summary is not a node.
    /// </summary>
    public sealed class HumanVanGogh
    {
        public const string BrotherRule = "a:Human & b:Human & a.Mother = b.Mother & a.Father = b.Father";

        private HumanVanGogh(
            KnowledgeBase knowledgeBase,
            Graph human,
            Graph vanGogh,
            Connection humanEars,
            Connection humanLegs,
            Connection humanProfession,
            Connection vanGoghIsAHuman,
            Connection vanGoghEars,
            Connection vanGoghProfession)
        {
            KnowledgeBase = knowledgeBase;
            Human = human;
            VanGogh = vanGogh;
            HumanEars = humanEars;
            HumanLegs = humanLegs;
            HumanProfession = humanProfession;
            VanGoghIsAHuman = vanGoghIsAHuman;
            VanGoghEars = vanGoghEars;
            VanGoghProfession = vanGoghProfession;
        }

        public KnowledgeBase KnowledgeBase { get; }

        public Graph Human { get; }

        public Graph VanGogh { get; }

        public Connection HumanEars { get; }

        public Connection HumanLegs { get; }

        public Connection HumanProfession { get; }

        public Connection VanGoghIsAHuman { get; }

        public Connection VanGoghEars { get; }

        public Connection VanGoghProfession { get; }

        public static HumanVanGogh Build()
        {
            KnowledgeBase kb = KnowledgeBase.CreateWithBuiltInAttributes();

            ConnectionType isA = kb.AddConnectionType(ConnectionType.IsAName, null, BuiltInAttributes.Transitive);
            ConnectionType haveA = kb.AddConnectionType("Have A", null);
            ConnectionType can = kb.AddConnectionType("Can", null);
            kb.AddConnectionType("Is Brother", BrotherRule, BuiltInAttributes.Symmetric, BuiltInAttributes.Transitive);
            ConnectionType none = kb.AddConnectionType(ConnectionType.NoneName, null);

            Direction absent = new Direction(none.Id, Weight.Zero);

            // Human: an abstract concept.
            Graph human = kb.AddGraph("Human", "A person in general", isAbstract: true);
            Node humanNode = kb.AddNode(human.Id, "Human", null, BuiltInAttributes.EntryNode, BuiltInAttributes.Abstract);
            human = kb.SetEntryNode(human.Id, humanNode.Id);
            Node body = kb.AddNode(human.Id, "Body", null);
            Node ears = kb.AddNode(human.Id, "Ears", "2");
            Node legs = kb.AddNode(human.Id, "Legs", "2");
            Node profession = kb.AddNode(human.Id, "Profession", null);
            Node speak = kb.AddNode(human.Id, "Speak", null);

            kb.AddConnection(humanNode.Id, body.Id, Full(haveA), absent, human.Id, null);                                    // C1
            Connection humanEars = kb.AddConnection(humanNode.Id, ears.Id, Full(haveA), absent, human.Id, null);             // C2
            Connection humanLegs = kb.AddConnection(humanNode.Id, legs.Id, Full(haveA), absent, human.Id, null);             // C3
            Connection humanProfession = kb.AddConnection(humanNode.Id, profession.Id, Full(haveA), absent, human.Id, null); // C4
            kb.AddConnection(humanNode.Id, speak.Id, Full(can), absent, human.Id, null);                                     // C5

            // Van Gogh: an instance that inherits from Human and overrides two properties.
            Graph vanGogh = kb.AddGraph("Van Gogh", "Vincent van Gogh, painter", isAbstract: false);
            Node vanGoghNode = kb.AddNode(vanGogh.Id, "Van Gogh", null, BuiltInAttributes.EntryNode, BuiltInAttributes.Instance);
            vanGogh = kb.SetEntryNode(vanGogh.Id, vanGoghNode.Id);
            Node vanGoghEarsNode = kb.AddNode(vanGogh.Id, "Ears", "1");
            Node vanGoghProfessionNode = kb.AddNode(vanGogh.Id, "Profession", "painter");

            Connection vanGoghIsAHuman = kb.AddConnection(vanGoghNode.Id, humanNode.Id, Full(isA), absent, vanGogh.Id, null);                                   // C6
            Connection vanGoghEars = kb.AddConnection(vanGoghNode.Id, vanGoghEarsNode.Id, Full(haveA), absent, vanGogh.Id, humanEars.Id);                       // C7
            Connection vanGoghProfession = kb.AddConnection(vanGoghNode.Id, vanGoghProfessionNode.Id, Full(haveA), absent, vanGogh.Id, humanProfession.Id);     // C8

            return new HumanVanGogh(kb, human, vanGogh, humanEars, humanLegs, humanProfession, vanGoghIsAHuman, vanGoghEars, vanGoghProfession);
        }

        private static Direction Full(ConnectionType type)
        {
            return new Direction(type.Id, Weight.Full);
        }
    }
}
