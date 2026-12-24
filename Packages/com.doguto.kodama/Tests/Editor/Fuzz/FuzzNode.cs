using System.Collections.Generic;
using System.Linq;

namespace Kodama.Tests
{
    // 生成したツリーのノード. XML にも参照実装にもなる
    sealed class FuzzNode
    {
        public FuzzKind Kind;

        // 属性に書く数. 意味は種別ごと
        public int Parameter;
        public int SecondParameter;

        // FuzzAction・FuzzSyncAction
        public int Id;
        public string Pattern;

        // FuzzWriter・Script の書き先、Switch2 の変数
        public int Key;

        // Script が読むキー. -1 なら Parameter を代入する
        public int SourceKey;

        public FuzzCondition Condition;
        public readonly List<FuzzNode> Children = new List<FuzzNode>();

        public string ToXml()
        {
            var otherwise = SecondParameter == 1 ? "Success" : "Failure";
            var attributes = Kind switch
            {
                FuzzKind.FuzzAction => $" id='{Id}' pattern='{Pattern}'",
                FuzzKind.FuzzSyncAction => $" id='{Id}' pattern='{Pattern}'",
                FuzzKind.FuzzWriter => $" out='{{k{Key}}}'",
                FuzzKind.Script => SourceKey < 0 ? $" code='k{Key} := {Parameter}'" : $" code='k{Key} := -k{SourceKey}'",
                FuzzKind.Parallel => $" success_count='{Parameter}' failure_count='{SecondParameter}'",
                FuzzKind.ParallelAll => $" max_failures='{Parameter}'",
                FuzzKind.IfElse => $" if='{Condition.ToXml()}'",
                FuzzKind.Switch2 when SecondParameter == 0 => $" variable='{{k{Key}}}' case_1='-1' case_2='1'",
                FuzzKind.Switch2 => $" variable='{Parameter}' case_1='{{k{Key}}}' case_2='1'",
                FuzzKind.Repeat => $" cycles='{Parameter}'",
                FuzzKind.Retry => $" attempts='{Parameter}'",
                FuzzKind.Timeout => $" milliseconds='{Parameter}'",
                FuzzKind.Delay => $" milliseconds='{Parameter}'",
                FuzzKind.If => $" if='{Condition.ToXml()}' else='{otherwise}'",
                FuzzKind.While => $" if='{Condition.ToXml()}' else='{otherwise}' loop_count='{Parameter}'",
                _ => "",
            };
            return $"<{Kind}{attributes}>{string.Concat(Children.Select(child => child.ToXml()))}</{Kind}>";
        }
    }
}
