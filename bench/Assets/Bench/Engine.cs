using System.Collections.Generic;

namespace Bench
{
    // C++ 版の bench/ と同じケース
    public enum Case
    {
        // 葉1個. すぐ終わる
        Leaf,
        // Sequence の下にすぐ終わる葉を size 個並べる
        Wide,
        // Sequence を size 段重ね、先端の葉が Running を返し続ける
        Depth,
        // 条件を毎 tick 確かめるノードを size 段重ね、先端の葉が Running を返し続ける
        Check,
        // Sequence の下に x += 1 をする葉を size 個並べる
        Script,
        // SubTree を size 段重ね、先端の葉が引数で渡された x を読みながら Running を返し続ける
        SubTree,
    }

    // 比べるライブラリ1つ
    public abstract class Engine
    {
        public static readonly List<Engine> All = new List<Engine>();

        public abstract string Name { get; }

        // 書けないケースは null
        public abstract BenchTree Create(Case benchCase, int size);

        public abstract DeliveryTree CreateDelivery();

        public abstract ScenarioTree CreateScenario(Rule rule, RobotSimulator robot);

        public virtual Crowd CreateCrowd() => new Crowd(this);
    }

    public abstract class BenchTree
    {
        // ゲームの1フレーム分進める. 根が終わったら、次の Tick で最初からやり直す
        public abstract void Tick();

        // 計測が終わったら呼ぶ. GC で消えない Unity のオブジェクトを消す
        public virtual void Destroy()
        {
        }
    }

    // 配達ロボット. 動きは Kodama/Resources/Delivery.kodama.xml を参照
    public abstract class DeliveryTree : BenchTree
    {
        public abstract int Holding { get; }
        public abstract int Charging { get; }
        public abstract int Delivered { get; }

        public abstract void SetSensors(int battery, int itemVisible);
    }

    // ロボコンのシナリオ. 動きは Kodama/Resources/ の同じ名前の XML を参照
    public abstract class ScenarioTree : BenchTree, ISensorReceiver
    {
        public abstract void Set(string key, bool value);
        public abstract void Set(string key, int value);
        public abstract void Set(string key, string value);
    }

    // センサの値を RobotWorld に置くもの
    public abstract class RobotWorldTree : ScenarioTree
    {
        protected readonly RobotWorld world;

        protected RobotWorldTree(RobotWorld world) => this.world = world;

        public override void Set(string key, bool value) => world.Set(key, value);
        public override void Set(string key, int value) => world.Set(key, value);
        public override void Set(string key, string value) => world.Set(key, value);
    }

    // 同じツリーを持つ多数の個体. 個体どうしで共有するものがあるライブラリは override する
    public class Crowd
    {
        readonly Engine engine;

        public readonly List<DeliveryTree> Trees = new List<DeliveryTree>();

        public Crowd(Engine engine) => this.engine = engine;

        public virtual void Add() => Trees.Add(engine.CreateDelivery());

        public virtual void Tick()
        {
            foreach (var tree in Trees)
            {
                tree.Tick();
            }
        }
    }
}
