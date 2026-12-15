using Microsoft.CodeAnalysis;

namespace Kodama.SourceGenerator
{
    // [Port]・[Inject]・[KodamaNode] からポートのスキーマ・Bind・登録コードを生成する（docs/tasks_ja.md の 3 で実装）
    [Generator(LanguageNames.CSharp)]
    public sealed class KodamaGenerator : IIncrementalGenerator
    {
        public void Initialize(IncrementalGeneratorInitializationContext context)
        {
        }
    }
}
