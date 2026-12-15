using System;
using NUnit.Framework;

namespace Kodama.Tests
{
    // asmdef の構成どおりにアセンブリができていること
    public sealed class AssemblyTests
    {
        static bool Loaded(string name)
        {
            foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (assembly.GetName().Name == name) return true;
            }
            return false;
        }

        [Test]
        public void KodamaAndEditorAreCompiled()
        {
            Assert.That(Loaded("Kodama"), Is.True);
            Assert.That(Loaded("Kodama.Editor"), Is.True);
        }

        // Sandbox には UniTask を入れていないので、Kodama.UniTask はコンパイルされない
        [Test]
        public void UniTaskAdapterIsSkippedWithoutUniTask()
        {
            Assert.That(Loaded("Kodama.UniTask"), Is.False);
        }
    }
}
