#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Verify SHA256 integrity of a local V6.2 release directory against installer/v62_manifest.json.
"""
import argparse
import hashlib
import json
import os
import sys


def sha256_file(path: str) -> str:
    h = hashlib.sha256()
    with open(path, "rb") as f:
        for chunk in iter(lambda: f.read(1048576), b""):
            h.update(chunk)
    return h.hexdigest()


def main() -> int:
    ap = argparse.ArgumentParser(description="Verify Suzerain-Hajimi-ZH V6.2 release integrity")
    ap.add_argument("--release-dir", required=True, help="Path to extracted V6.2 release folder")
    ap.add_argument("--manifest", default="", help="Optional path to v62_manifest.json (defaults to release-dir manifest)")
    args = ap.parse_args()

    rel = args.release_dir
    man_path = args.manifest or os.path.join(rel, "安装器核心组件_请勿手动复制", "v62_manifest.json")
    manifest = json.load(open(man_path, "r", encoding="utf-8"))

    checks = []
    # Core bundle
    core_rel = os.path.join(
        "手动安装补丁文件", "Suzerain", "Suzerain_Data", "StreamingAssets",
        "aa", "StandaloneWindows64", manifest["core"]["bundle"],
    )
    checks.append(("core:" + manifest["core"]["bundle"], os.path.join(rel, core_rel), manifest["core"]["v62_sha256"]))

    # 33 map bundles
    maps_dir = os.path.join(rel, "可选组件_请由一键安装调用", "汉化地图包")
    for m in manifest["maps"]:
        checks.append(("map:" + m["name"], os.path.join(maps_dir, m["bundle"]), m["v6_sha256"]))

    # ChoiceEffects components
    ce_dir = os.path.join(rel, "可选组件_请由一键安装调用", "天眼通Mod_原生BepInEx6优化版", "BepInEx", "plugins", "ChoiceEffects")
    ce = manifest["choice_effects"]
    checks.append(("ce:ChoiceEffects.BepInEx.dll", os.path.join(ce_dir, "ChoiceEffects.BepInEx.dll"), ce["dll_sha256"]))
    checks.append(("ce:Newtonsoft.Json.dll", os.path.join(ce_dir, "Newtonsoft.Json.dll"), ce["newtonsoft_sha256"]))
    checks.append(("ce:choice_effects.json", os.path.join(ce_dir, "choice_effects.json"), ce["json_sha256"]))

    failed = 0
    for label, fpath, expected in checks:
        if not os.path.isfile(fpath):
            print(f"[MISSING] {label}: {fpath}")
            failed += 1
            continue
        actual = sha256_file(fpath)
        if actual != expected:
            print(f"[MISMATCH] {label}: expected={expected} actual={actual}")
            failed += 1

    if failed:
        print(f"\nVerification FAILED: {failed}/{len(checks)} items failed.")
        return 1
    print(f"[OK] All {len(checks)}/{len(checks)} V6.2 managed assets passed SHA256 verification!")
    return 0


if __name__ == "__main__":
    sys.exit(main())
