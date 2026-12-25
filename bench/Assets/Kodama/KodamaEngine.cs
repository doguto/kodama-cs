using System.Collections.Generic;
using System.Text;
using Bench;
using UnityEngine;

namespace Kodama.Bench
{
    sealed class KodamaEngine : Engine
    {
        readonly bool isOptimized;
        readonly Dictionary<Rule, TreeTemplate> scenarios = new Dictionary<Rule, TreeTemplate>();
        TreeTemplate delivery;

        KodamaEngine(bool isOptimized) => this.isOptimized = isOptimized;

        public override string Name => isOptimized ? "kodama" : "kodama_unoptimized";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register()
        {
            All.Add(new KodamaEngine(true));
            All.Add(new KodamaEngine(false));
        }

        public override BenchTree Create(Case benchCase, int size)
            => new KodamaTree(Build(CreateXml(benchCase, size), "Main").Instantiate(new Blackboard(), new InjectTable().Add(new Sink())));

        public override DeliveryTree CreateDelivery()
        {
            delivery ??= Build(Resources.Load<KodamaTreeAsset>("Delivery.kodama").Text, "Delivery");
            var blackboard = new Blackboard();
            return new KodamaDeliveryTree(delivery.Instantiate(blackboard, new InjectTable()), blackboard);
        }

        public override ScenarioTree CreateScenario(Rule rule, RobotSimulator robot)
        {
            var name = rule.ToString();
            if (!scenarios.TryGetValue(rule, out var template))
            {
                template = Build(Resources.Load<KodamaTreeAsset>(name + ".kodama").Text, name);
                scenarios.Add(rule, template);
            }
            var blackboard = new Blackboard();
            return new KodamaScenarioTree(template.Instantiate(blackboard, new InjectTable().Add(robot)), blackboard);
        }

        TreeTemplate Build(string xml, string treeId)
        {
            if (isOptimized) return KodamaBuilder.Build(new[] { new KodamaSource("bench", xml) }, treeId);
            return Generator.Generate(new Analyzer(true).Analyze(new List<XmlElement> { XmlParser.Parse(xml, "bench") }, treeId));
        }

        static string CreateXml(Case benchCase, int size)
        {
            switch (benchCase)
            {
                case Case.Leaf: return Wrap("<Noop/>");
                case Case.Wide: return Wrap($"<Sequence>{Repeat("<Noop/>", size)}</Sequence>");
                case Case.Depth: return Wrap(Repeat("<Sequence>", size) + "<Running/>" + Repeat("</Sequence>", size));
                case Case.Check: return Wrap(Repeat("<While if=\"IsPositive(x: x)\">", size) + "<Running/>" + Repeat("</While>", size));
                case Case.Script: return Wrap($"<Sequence>{Repeat("<Script code=\"x += 1\"/>", size)}</Sequence>");
            }

            var levels = new StringBuilder("<Tree id=\"Level0\"><Observe value=\"{x}\"/></Tree>");
            for (var level = 1; level < size; level++)
            {
                levels.Append($"<Tree id=\"Level{level}\"><SubTree id=\"Level{level - 1}\" x=\"{{x}}\"/></Tree>");
            }
            return Wrap($"<SubTree id=\"Level{size - 1}\" x=\"{{x}}\"/>", levels.ToString());
        }

        static string Wrap(string root, string trees = "")
            => $"<Kodama><Tree id=\"Main\"><Variable name=\"x\" type=\"int\" initial_value=\"1\"/>{root}</Tree>{trees}</Kodama>";

        static string Repeat(string text, int count) => new StringBuilder().Insert(0, text, count).ToString();
    }

    sealed class KodamaTree : BenchTree
    {
        readonly Tree tree;

        public KodamaTree(Tree tree) => this.tree = tree;

        public override void Tick()
        {
            if (tree.Tick() != Status.Running) tree.Reset();
        }
    }

    sealed class KodamaScenarioTree : ScenarioTree
    {
        readonly Tree tree;
        readonly Blackboard blackboard;

        public KodamaScenarioTree(Tree tree, Blackboard blackboard)
        {
            this.tree = tree;
            this.blackboard = blackboard;
        }

        public override void Set(string key, bool value) => blackboard.Set(key, value);
        public override void Set(string key, int value) => blackboard.Set(key, value);
        public override void Set(string key, string value) => blackboard.Set(key, value);

        public override void Tick()
        {
            if (tree.Tick() != Status.Running) tree.Reset();
        }
    }

    sealed class KodamaDeliveryTree : DeliveryTree
    {
        readonly Tree tree;
        readonly Blackboard blackboard;

        public KodamaDeliveryTree(Tree tree, Blackboard blackboard)
        {
            this.tree = tree;
            this.blackboard = blackboard;
        }

        public override int Holding => blackboard.Get<int>("holding");
        public override int Charging => blackboard.Get<int>("charging");
        public override int Delivered => (int)blackboard.Get<long>("delivered");

        public override void SetSensors(int battery, int itemVisible)
        {
            blackboard.Set("battery", battery);
            blackboard.Set("item_visible", itemVisible);
        }

        public override void Tick()
        {
            if (tree.Tick() != Status.Running) tree.Reset();
        }
    }
}
