#!/usr/bin/env python3
"""UPM パッケージ内のファイル・フォルダに Unity の .meta を用意する.

git URL で入れたパッケージは読み取り専用で、.meta の無いファイルは Unity に無視される.
Unity を開かずに追加したファイルのために、無い .meta だけを作る（既存の .meta は変えない）.

  python3 tools/meta.py          # 無い .meta を作る
  python3 tools/meta.py --check  # 無い .meta・対応するファイルの無い .meta があれば失敗（CI 用）
"""
import pathlib
import sys
import uuid

PACKAGE = pathlib.Path(__file__).resolve().parent.parent / "Packages" / "com.doguto.kodama"

COMMON = "  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n"

IMPORTERS = {
    ".cs": "MonoImporter:\n  externalObjects: {}\n  serializedVersion: 2\n  defaultReferences: []\n"
           "  executionOrder: 0\n  icon: {instanceID: 0}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n",
    ".asmdef": "AssemblyDefinitionImporter:\n" + COMMON,
    ".json": "PackageManifestImporter:\n" + COMMON,
    ".md": "TextScriptImporter:\n" + COMMON,
    ".uss": "ScriptedImporter:\n  internalIDToNameTable: []\n  externalObjects: {}\n  serializedVersion: 2\n  userData: \n"
            "  assetBundleName: \n  assetBundleVariant: \n"
            "  script: {fileID: 12385, guid: 0000000000000000e000000000000000, type: 0}\n  disableValidation: 0\n",
}


# Source Generator の DLL. ラベルで Unity に Source Generator と分からせ、普通のプラグインとしてはどこでも読み込まない
IMPORTERS[".dll"] = (
    "labels:\n- RoslynAnalyzer\nPluginImporter:\n  externalObjects: {}\n  serializedVersion: 2\n  iconMap: {}\n"
    "  executionOrder: {}\n  defineConstraints: []\n  isPreloaded: 0\n  isOverridable: 0\n"
    "  isExplicitlyReferenced: 0\n  validateReferences: 1\n  platformData:\n"
    "  - first:\n      Any: \n    second:\n      enabled: 0\n      settings: {}\n"
    "  - first:\n      Editor: Editor\n    second:\n      enabled: 0\n      settings:\n        DefaultValueInitialized: true\n"
    "  userData: \n  assetBundleName: \n  assetBundleVariant: \n")


def meta_text(path: pathlib.Path) -> str:
    head = "fileFormatVersion: 2\nguid: " + uuid.uuid4().hex + "\n"
    if path.is_dir():
        return head + "folderAsset: yes\nDefaultImporter:\n" + COMMON
    importer = IMPORTERS.get(path.suffix)
    if importer is None:
        raise SystemExit("meta.py: unknown file type, add an importer: " + str(path))
    return head + importer


def targets():
    for path in sorted(PACKAGE.rglob("*")):
        if path.name.startswith(".") or path.suffix == ".meta":
            continue
        yield path


def main() -> int:
    check = "--check" in sys.argv[1:]
    problems = []
    for path in targets():
        meta = path.with_name(path.name + ".meta")
        if meta.exists():
            continue
        if check:
            problems.append("missing: " + str(meta.relative_to(PACKAGE)))
        else:
            meta.write_text(meta_text(path), encoding="utf-8", newline="\n")
            print("created", meta.relative_to(PACKAGE))
    for meta in sorted(PACKAGE.rglob("*.meta")):
        if not meta.with_name(meta.name[: -len(".meta")]).exists():
            problems.append("orphan: " + str(meta.relative_to(PACKAGE)))
    for problem in problems:
        print(problem)
    return 1 if problems else 0


if __name__ == "__main__":
    sys.exit(main())
