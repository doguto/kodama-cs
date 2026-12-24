#!/usr/bin/env python3
"""Source Generator をビルドし、DLL をパッケージに入れる.

git URL で入れたパッケージは利用者の手元でビルドされないので、DLL をリポジトリに含める.
DLL はコンパイラのバージョンでも変わり、そのままでは比べられない. ソースのハッシュを DLL の
InformationalVersion に入れておき、--check ではそれを今のソースと比べる.

  python3 tools/generator.py          # ビルドして DLL を置き換える
  python3 tools/generator.py --check  # DLL が今のソースから作ったものでなければ失敗（CI 用）
"""
import hashlib
import pathlib
import shutil
import subprocess
import sys

ROOT = pathlib.Path(__file__).resolve().parent.parent
SOURCE = ROOT / "src" / "Kodama.SourceGenerator"
DLL = ROOT / "Packages" / "com.doguto.kodama" / "Runtime" / "Kodama.SourceGenerator.dll"


def main() -> int:
    digest = hashlib.sha256()
    for path in sorted([*SOURCE.glob("*.cs"), *SOURCE.glob("*.csproj")]):
        # 改行は OS の設定で変わるので揃える
        digest.update(path.name.encode() + b"\0" + path.read_bytes().replace(b"\r\n", b"\n") + b"\0")
    version = "source-" + digest.hexdigest()

    if "--check" in sys.argv[1:]:
        if DLL.exists() and version.encode() in DLL.read_bytes():
            return 0
        print("Kodama.SourceGenerator.dll is out of date. Run: python3 tools/generator.py")
        return 1

    # pdb は配らない. 作ると、その絶対パスが DLL に入る
    subprocess.run(
        ["dotnet", "build", str(SOURCE), "-c", "Release", "--no-incremental", "-p:DebugType=none",
         "-p:InformationalVersion=" + version, "-p:IncludeSourceRevisionInInformationalVersion=false"],
        check=True)
    shutil.copyfile(SOURCE / "bin" / "Release" / "netstandard2.0" / DLL.name, DLL)
    print("updated", DLL.relative_to(ROOT))
    return 0


if __name__ == "__main__":
    sys.exit(main())
