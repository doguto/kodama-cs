using System;
using System.Linq;

namespace Kodama.Tests
{
    // 実行系とは別に書いた素朴な参照実装. 毎 tick 根から辿る.
    // Action と Parallel は strand ごとに 1 tick に 1 つだけ tick する. 2 つ目は始めずに Running を返し、次の tick に始める.
    // strand はメインに 1 本と、Parallel の子ごとに 1 本
    sealed class ReferenceNode
    {
        readonly FuzzNode node;
        readonly FuzzKind kind;
        readonly int[] values;
        readonly FuzzRecorder recorder;
        readonly ReferenceNode[] children;

        // 入っていて、まだ終わっていない
        bool active;

        // Action・Parallel を始めた
        bool started;

        // Sequence・Fallback は再開する子、IfElse・Switch は選んだ子
        int position;

        // Repeat・Retry・While の回数
        int count;

        // FuzzAction・FuzzSyncAction のパターンの位置
        int step;

        // Parallel の子ごとの結果
        readonly Status[] results;

        // values は Blackboard の代わり
        public ReferenceNode(FuzzNode node, int[] values, FuzzRecorder recorder, bool optimized)
        {
            this.node = node;
            kind = node.Kind;

            // 最適化すると、子が 1 つの Parallel はその子に置き換わる. 子が 1 つの Sequence と同じ動作になる
            if (optimized && node.Children.Count == 1 && (kind == FuzzKind.Parallel || kind == FuzzKind.ParallelAll)) kind = FuzzKind.Sequence;

            this.values = values;
            this.recorder = recorder;
            children = node.Children.Select(child => new ReferenceNode(child, values, recorder, optimized)).ToArray();
            results = new Status[children.Length];
        }

        public void Halt()
        {
            if (!active) return;

            foreach (var child in children)
            {
                child.Halt();
            }
            if (kind == FuzzKind.FuzzAction && started)
            {
                recorder.Log.Append($"h{node.Id} ");
                step = 0;
            }
            started = false;
            position = 0;
            Array.Fill(results, Status.Idle);
            active = false;
        }

        public Status Tick(ref bool actionUsed)
        {
            var entering = !active;
            active = true;

            Status result;
            if (kind == FuzzKind.FuzzAction || kind == FuzzKind.FuzzWriter || kind == FuzzKind.Parallel || kind == FuzzKind.ParallelAll)
            {
                if (actionUsed && !started) return Status.Running;
                if (!started && kind == FuzzKind.FuzzAction) recorder.Log.Append($"s{node.Id} ");
                started = true;
                actionUsed = true;
                result = TickActionOrParallel();
                if (result != Status.Running) started = false;
            }
            else
            {
                result = TickOther(entering, ref actionUsed);
            }

            if (result != Status.Running) active = false;
            return result;
        }

        Status TickActionOrParallel()
        {
            if (kind == FuzzKind.FuzzAction) return recorder.Tick(node.Id, node.Pattern, ref step);
            if (kind == FuzzKind.FuzzWriter)
            {
                values[node.Key] = recorder.GetNextValue();
                return Status.Success;
            }

            var isAll = kind == FuzzKind.ParallelAll;
            var successThreshold = isAll ? children.Length : GetThreshold(node.Parameter, children.Length);
            var failureThreshold = GetThreshold(isAll ? node.Parameter : node.SecondParameter, 1);

            // 成功に届かなくなったら Failure
            if (!isAll) failureThreshold = Math.Min(failureThreshold, children.Length - successThreshold + 1);

            var successes = 0;
            var failures = 0;
            for (var i = 0; i < children.Length; i++)
            {
                if (results[i] == Status.Idle || results[i] == Status.Running)
                {
                    var childActionUsed = false;
                    results[i] = children[i].Tick(ref childActionUsed);
                }
                if (results[i] == Status.Success) successes++;
                if (results[i] == Status.Failure) failures++;

                // 決まったら残りの子は tick しない
                if (!isAll && (successes >= successThreshold || failures >= failureThreshold)) break;
            }

            if (isAll && successes + failures < children.Length) return Status.Running;
            if (successes < successThreshold && failures < failureThreshold && !isAll) return Status.Running;

            foreach (var child in children)
            {
                child.Halt();
            }
            Array.Fill(results, Status.Idle);
            if (isAll) return failures >= failureThreshold ? Status.Failure : Status.Success;
            return successes >= successThreshold ? Status.Success : Status.Failure;
        }

        // 負なら子の数から数える. 0 は既定値
        int GetThreshold(int value, int defaultValue) => value > 0 ? value : value < 0 ? children.Length + value + 1 : defaultValue;

        Status TickOther(bool entering, ref bool actionUsed)
        {
            var otherwise = node.SecondParameter == 1 ? Status.Success : Status.Failure;
            Status status;
            switch (kind)
            {
                case FuzzKind.FuzzSyncAction:
                    return recorder.Tick(node.Id, node.Pattern, ref step);

                case FuzzKind.Script:
                    values[node.Key] = node.SourceKey < 0 ? node.Parameter : -values[node.SourceKey];
                    return Status.Success;

                case FuzzKind.AlwaysSuccess:
                    return Status.Success;

                case FuzzKind.AlwaysFailure:
                    return Status.Failure;

                case FuzzKind.Sequence:
                case FuzzKind.SequenceWithMemory:
                case FuzzKind.Fallback:
                {
                    var next = kind == FuzzKind.Fallback ? Status.Failure : Status.Success;
                    while (true)
                    {
                        status = children[position].Tick(ref actionUsed);
                        if (status == Status.Running) return status;
                        if (status != next)
                        {
                            if (kind != FuzzKind.SequenceWithMemory) position = 0;
                            return status;
                        }

                        position++;
                        if (position < children.Length) continue;
                        position = 0;
                        return next;
                    }
                }

                case FuzzKind.IfElse:
                    if (entering) position = node.Condition.Evaluate(values, recorder) ? 0 : 1;
                    return children[position].Tick(ref actionUsed);

                case FuzzKind.Switch2:
                    if (entering)
                    {
                        if (node.SecondParameter == 0) position = values[node.Key] == -1 ? 0 : values[node.Key] == 1 ? 1 : 2;
                        else position = node.Parameter == values[node.Key] ? 0 : node.Parameter == 1 ? 1 : 2;
                    }
                    return children[position].Tick(ref actionUsed);

                case FuzzKind.Inverter:
                    status = children[0].Tick(ref actionUsed);
                    if (status == Status.Running) return status;
                    return status == Status.Success ? Status.Failure : Status.Success;

                case FuzzKind.ForceSuccess:
                    status = children[0].Tick(ref actionUsed);
                    return status == Status.Running ? status : Status.Success;

                case FuzzKind.ForceFailure:
                    status = children[0].Tick(ref actionUsed);
                    return status == Status.Running ? status : Status.Failure;

                case FuzzKind.KeepRunningUntilFailure:
                    status = children[0].Tick(ref actionUsed);
                    return status == Status.Success ? Status.Running : status;

                case FuzzKind.Repeat:
                case FuzzKind.Retry:
                {
                    var again = kind == FuzzKind.Repeat ? Status.Success : Status.Failure;
                    if (entering) count = 0;
                    while (true)
                    {
                        status = children[0].Tick(ref actionUsed);
                        if (status != again) return status;
                        count++;
                        if (count >= node.Parameter) return again;
                    }
                }

                case FuzzKind.Timeout:
                    return node.Parameter == 0 ? Status.Failure : children[0].Tick(ref actionUsed);

                case FuzzKind.Delay:
                    return node.Parameter == 0 ? children[0].Tick(ref actionUsed) : Status.Running;

                // 子に入るときだけ評価する
                case FuzzKind.If:
                    if (entering && !node.Condition.Evaluate(values, recorder)) return otherwise;
                    return children[0].Tick(ref actionUsed);

                // 子の実行中も、子より先に毎 tick 評価する
                case FuzzKind.While:
                    if (entering) count = 0;
                    if (!node.Condition.Evaluate(values, recorder))
                    {
                        children[0].Halt();
                        return otherwise;
                    }
                    while (true)
                    {
                        status = children[0].Tick(ref actionUsed);
                        if (status != Status.Success) return status;
                        count++;
                        if (count >= node.Parameter) return Status.Success;
                        if (!node.Condition.Evaluate(values, recorder)) return otherwise;
                    }
            }
            throw new InvalidOperationException($"unexpected kind {kind}");
        }
    }
}
