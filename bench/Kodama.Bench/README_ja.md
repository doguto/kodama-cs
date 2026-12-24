# .NET でのベンチマーク

C++ 版 kodama の [`bench/`](https://github.com/doguto/kodama/tree/main/bench) と同じ動きのツリーを、同じ方法で測る. Unity なしで動き、C++ 版との差・tick 中のメモリ確保・変更による速さの変化を手早く見るためのもの.

```bash
dotnet run -c Release --project bench/Kodama.Bench
```

グループ名を渡すと、そのグループだけを測る（例: `-- wide shooter`）.

## 結果の読み方

- CSV を標準出力に書く. `ns` は時間、`allocated_bytes` は 1 tick に確保したバイト数. `leaf`〜`subtree` は 1 tick の時間の中央値、ほかは 20 万 tick の分布
- 標準エラーに出る配達数・得点は、C++ 版の `bench_compare` と一致すること. 違えば、ツリーか模擬ロボットの動きが変わっている
- **Unity での速さではない.** Unity の Mono・IL2CPP とは生成されるコードが違うので、Unity での数値は Player ビルドで測る
- `taskset` で 1 コアに固定しない. JIT が同じコアを取り合い、値が安定しない

## C++ 版との違い

- `leaf`〜`subtree` のツリーは、同じ形のものを [`OperationTrees.cs`](OperationTrees.cs) で組み立てる
- シナリオのツリーは C++ 版の XML の写し（[`trees/`](../trees/)）. 配達ロボットの `Grasp`・`Charge` は、模擬ロボットのノードと名前が重なるので `GraspItem`・`ChargeBattery` にした
- センサの値は `Tree::post` ではなく、tick の前に Blackboard へ直接書く（C# 版はメインスレッドだけで動く）
