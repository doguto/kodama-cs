# インストール

Unity 6000.0 以降が必要.

1. `Window > Package Manager` を開く
2. `+` から `Install package from git URL...` を選ぶ
3. 次の URL を入れて `Install`

```
https://github.com/doguto/kodama-cs.git?path=/Packages/com.doguto.kodama#v0.3.0
```

`#` の後ろはバージョンのタグ. 省略すると最新の `main` が入る.

asmdef を使っているアセンブリでは、参照に `Kodama` を足す.
