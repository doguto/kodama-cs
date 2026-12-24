using System.Collections.Generic;
using NUnit.Framework;

namespace Kodama.Tests
{
    // パッケージに入れた DLL が Unity で Source Generator として動くこと. 生成するコードの中身は test/ で確かめる
    public class SourceGeneratorTests
    {
        [Test]
        public void GeneratesAndRegistersNodes()
        {
            var source = new KodamaSource("t.xml", "<Kodama><Tree id='A'><GeneratedAction text='hello' result='{x}'/></Tree></Kodama>");
            var blackboard = new Blackboard();
            var log = new List<string>();

            var tree = KodamaBuilder.Build(new[] { source }, "A").Instantiate(blackboard, new InjectTable().Add(log));

            Assert.That(tree.Tick(), Is.EqualTo(Status.Success));
            Assert.That(log, Is.EqualTo(new[] { "hello" }));
            Assert.That(blackboard.Get<int>("x"), Is.EqualTo(3));
        }
    }
}
