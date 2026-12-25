#!/usr/bin/env python3
"""Sandbox/ を IL2CPP・ストリッピング High の Player にビルドして動かし、動作を確かめる（Windows 用）.

  python tools/player.py <Unity.exe のパス>
"""
import pathlib
import subprocess
import sys

SANDBOX = pathlib.Path(__file__).resolve().parent.parent / "Sandbox"
OUTPUT = SANDBOX / "Build" / "PlayerVerification"


def main() -> int:
    if len(sys.argv) != 2:
        raise SystemExit(__doc__)

    OUTPUT.mkdir(parents=True, exist_ok=True)
    build_log = OUTPUT / "build.log"
    build = subprocess.run(
        [sys.argv[1], "-batchmode", "-quit", "-projectPath", str(SANDBOX),
         "-executeMethod", "PlayerVerification.Editor.PlayerVerificationBuild.Build", "-logFile", str(build_log)])
    if build.returncode != 0:
        print("build failed:", build_log)
        return 1

    player_log = OUTPUT / "player.log"
    player = subprocess.run(
        [str(OUTPUT / "PlayerVerification.exe"), "-batchmode", "-nographics", "-logFile", str(player_log)], timeout=120)
    print(player_log.read_text(encoding="utf-8", errors="replace"))
    return player.returncode


if __name__ == "__main__":
    sys.exit(main())
