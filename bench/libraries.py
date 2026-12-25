#!/usr/bin/env python3
"""比べるライブラリのソースを、版を固定して bench/Assets/Libraries/ に取得する. リポジトリには含めない.

  python bench/libraries.py
"""
import pathlib
import shutil
import stat
import subprocess
import tempfile

DESTINATION = pathlib.Path(__file__).resolve().parent / "Assets" / "Libraries"

# 名前: (リポジトリ, コミット, 使うパス). Editor 用のコードやテストは入れない
LIBRARIES = {
    "NPBehave": ("meniku/NPBehave", "a1bc9673823610ea19198fc3e7268f8da8910cd4", ["Scripts", "LICENSE.txt"]),
    "FluidBehaviorTree": (
        "ashblue/fluid-behavior-tree", "278131723445425fec62e4fb5b0462e2f4a1f754",
        ["Assets/com.fluid.behavior-tree/Runtime", "Assets/com.fluid.behavior-tree/LICENSE.md"]),
    "Bonsai": (
        "luis-l/BonsaiBehaviourTree", "6aa41f3006e94ddb1d8e77811e1d74970572f088",
        ["Core", "Standard", "Utility", "BonsaiAssembly.asmdef", "BonsaiAssembly.asmdef.meta", "LICENSE"]),
    # AGPL-3.0. 取得したソースもビルドした Player も配らないこと
    "ActiveLogic": ("active-logic/activelogic-cs", "6adccbceeff6aa890520b44d4d76410e8362186b", ["Src", "LICENSE"]),
}


def remove_read_only(function, path, _):
    pathlib.Path(path).chmod(stat.S_IWRITE)
    function(path)


def fetch(name: str, repository: str, commit: str, paths: list[str]) -> None:
    destination = DESTINATION / name
    if destination.exists():
        shutil.rmtree(destination)
    with tempfile.TemporaryDirectory(ignore_cleanup_errors=True) as directory:
        source = pathlib.Path(directory) / name
        for command in (
            ["init", "-q", str(source)],
            ["-C", str(source), "fetch", "-q", "--depth", "1", f"https://github.com/{repository}.git", commit],
            ["-C", str(source), "-c", "advice.detachedHead=false", "checkout", "-q", commit],
        ):
            subprocess.run(["git", *command], check=True)
        for path in paths:
            target = destination / pathlib.PurePosixPath(path).name
            target.parent.mkdir(parents=True, exist_ok=True)
            if (source / path).is_dir():
                shutil.copytree(source / path, target)
            else:
                shutil.copyfile(source / path, target)
        shutil.rmtree(source, onerror=remove_read_only)
    print(f"{name}: {commit[:12]}")


def main() -> None:
    for name, (repository, commit, paths) in LIBRARIES.items():
        fetch(name, repository, commit, paths)
    # NPBehave には asmdef がない
    (DESTINATION / "NPBehave" / "NPBehave.asmdef").write_text('{ "name": "NPBehave", "autoReferenced": false }\n', encoding="utf-8")


if __name__ == "__main__":
    main()
