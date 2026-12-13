#!/usr/bin/env python3
"""兼容别名：统一转发至全渠道唯一共享 CDN 上传脚本 scripts/upload-unity-cdn.mjs。"""
import shutil
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
UNIFIED = ROOT / "scripts" / "upload-unity-cdn.mjs"


def find_node():
    for cand in (
        shutil.which("node"),
        "/opt/homebrew/bin/node",
        "/usr/local/bin/node",
        str(Path.home() / ".nvm/versions/node/v24.14.1/bin/node"),
    ):
        if cand and Path(cand).is_file():
            return cand
    return None


def main():
    node = find_node()
    if not node:
        print("找不到 node，无法执行统一 CDN 上传脚本", file=sys.stderr)
        return 1
    cmd = [node, str(UNIFIED), "--pin-wx", "--wx-only", *sys.argv[1:]]
    return subprocess.run(cmd, cwd=str(ROOT)).returncode


if __name__ == "__main__":
    sys.exit(main())
