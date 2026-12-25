#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""
Suzerain 4.00 3-Way Localization Database Merger & UnityFS v8 Packer.

Performs a safe 3-way merge onto a fresh official Suzerain core bundle:
  - Preserves 100% of official system/logic/compass/variable/condition/instruction/pin tables
  - Inherits existing Chinese translations for unchanged & punctuation-only entries
  - Overlays newly translated added/modified delta JSON batches with strict placeholder/tag/glossary checks
  - Re-applies the SaltanaToPlayer dual-value old-save compatibility patch
  - Verifies 0 Codex cross-title keyword collisions across all entries
  - Repacks natively into UnityFS v8 (flags=579, bflags=3) with round-trip verification

Dependencies:
  pip install UnityPy

Example:
  python scripts/merge_and_pack_db.py \
    --stock-bundle path/to/stock/6a3ab0140c3b400647df52886c717f4a.bundle \
    --prev-en-dir  path/to/prev_orig_json \
    --prev-zh-dir  path/to/prev_zh_json \
    --new-en-dir   path/to/new_orig_json \
    --delta-glob   "path/to/batches/out_batch*.json" \
    --out-json-dir path/to/out_zh_json \
    --out-bundle   path/to/out/6a3ab0140c3b400647df52886c717f4a.bundle
"""
import argparse
import glob
import hashlib
import json
import os
import re
import shutil
from collections import defaultdict

import UnityPy

SYSTEM_EXACT_ASSETS = {
    "database_version", "_Enums.json", "_Variables.json", "_Barks.json",
    "_GameFlow.json", "_StoryPacks.json", "CompassConfigurationData.json",
    "FlowInstructionData.json", "ConditionalInstructionData.json",
    "FlowConnectorData.json", "FlowFragmentData.json",
    "FlowHubData.json", "FlowJumpData.json", "FlowCommentData.json",
    "ConditionalTokenStatusEffectGroupData.json",
}

SKIP_MERGE_KEYS = {
    "Id", "id", "NameInDatabase", "TechnicalName", "ArticyId", "Expression", "Script",
    "Color", "Icon", "Image", "ImagePath", "Audio", "Sprite", "Portrait", "Variable",
    "Condition", "Instruction", "Target", "Source", "Parent", "Speaker", "VoiceOver",
    "ExternalId", "PreviewImage", "InputPins", "OutputPins", "NextNodeIds",
    "ConditionalStatusEffectGroups", "TokenStatusEffects", "StatusEffects",
    "SignVariables", "OnDecreeEnact", "IsEnabledVariable", "OnAddStatusEffectInstruction",
    "Topic", "Category", "StoryPacks", "Path", "IsWIP", "Position", "Size",
    "XVariable", "YVariable", "MinX", "MaxX", "MinY", "MaxY",
    "StoryFragmentCondition", "SituationSeverityString", "OverviewCategoryString",
    "enumName", "type", "values", "defaultValue",
}

CANONICAL_TERM_FIXES = [
    ("敦促敦促", "敦促"),
    ("支持支持", "支持"),
    ("布隆总督", "布隆州长"),
    ("克鲁尔州长", "克鲁尔总督"),
    ("莱斯电力", "莱能集团"),
    ("阿尔戈诺", "阿尔格诺"),
    ("帕莱斯", "帕雷"),
    ("中立之镜", "中立视角"),
    ("贝尼埃翁", "贝尼翁"),
    ("贝尼埃冯", "贝尼翁"),
    ("别尼埃冯", "贝尼翁"),
    ("贝尼埃文", "贝尼翁"),
    ("图奥马斯", "托马斯"),
    ("伊尔娃", "伊尔瓦"),
    ("《地缘政治报》|报道室", "《地缘政治报》|采编室"),
    ("莱斯水果联合公司", "莱斯果联合"),
    ("莱斯水果联合", "莱斯果联合"),
    ("帕拉斯·雷兹纳", "雷兹纳宫"),
    ("求道者", "寻求者"),
    ("国家新闻社", "国家出版社"),
]

PH_RE = re.compile(r"\{[^{}]+\}")
TAG_RE = re.compile(r"<[^<>]+>")


def sha256_file(path: str) -> str:
    h = hashlib.sha256()
    with open(path, "rb") as f:
        for chunk in iter(lambda: f.read(1048576), b""):
            h.update(chunk)
    return h.hexdigest()


def normalize_terms(text: str) -> str:
    if not isinstance(text, str) or not text:
        return text
    for old, new in CANONICAL_TERM_FIXES:
        text = text.replace(old, new)
    return re.sub(r"帕斯卡尔·贝尼沃(?!尔)", "帕斯卡尔·贝尼沃尔", text)


def get_path_value(obj, dotted_path: str):
    cur = obj
    for part in dotted_path.split("."):
        if "[" in part:
            k, idx = part.split("[")
            cur = cur[k][int(idx.rstrip("]"))]
        else:
            cur = cur[part]
    return cur


def apply_path_value(obj, dotted_path: str, new_val) -> None:
    parts = dotted_path.split(".")
    cur = obj
    for part in parts[:-1]:
        if "[" in part:
            k, idx = part.split("[")
            cur = cur[k][int(idx.rstrip("]"))]
        else:
            cur = cur[part]
    last = parts[-1]
    if "[" in last:
        k, idx = last.split("[")
        cur[k][int(idx.rstrip("]"))] = new_val
    else:
        cur[last] = new_val


def merge_translated_fields(o_new, o_old, o_zh):
    if isinstance(o_new, dict) and isinstance(o_old, dict) and isinstance(o_zh, dict):
        res = {}
        for k, v_new in o_new.items():
            if k in SKIP_MERGE_KEYS:
                res[k] = v_new
            elif k in o_old and k in o_zh:
                res[k] = merge_translated_fields(v_new, o_old[k], o_zh[k])
            else:
                res[k] = v_new
        return res
    if isinstance(o_new, list) and isinstance(o_old, list) and isinstance(o_zh, list):
        if all(isinstance(x, str) for x in o_new + o_old + o_zh):
            return o_zh if o_zh != o_old else o_new
        if len(o_new) == len(o_old) == len(o_zh):
            return [merge_translated_fields(a, b, c) for a, b, c in zip(o_new, o_old, o_zh)]
        return o_new
    if isinstance(o_new, str) and isinstance(o_old, str) and isinstance(o_zh, str):
        return o_zh if o_zh != o_old else o_new
    return o_new


def main() -> None:
    ap = argparse.ArgumentParser(description="3-way Suzerain database merger & UnityFS v8 packer")
    ap.add_argument("--stock-bundle", required=True, help="Target stock 6a3ab014...bundle")
    ap.add_argument("--prev-en-dir", required=True, help="Previous stock extracted JSON dir")
    ap.add_argument("--prev-zh-dir", required=True, help="Previous Chinese JSON dir")
    ap.add_argument("--new-en-dir", required=True, help="New stock extracted JSON dir")
    ap.add_argument("--delta-glob", default="", help="Optional glob for delta batch JSONs")
    ap.add_argument("--out-json-dir", required=True, help="Output merged Chinese JSON dir")
    ap.add_argument("--out-bundle", required=True, help="Output packed UnityFS v8 bundle path")
    args = ap.parse_args()

    delta_added, delta_modified = {}, {}
    if args.delta_glob:
        for bp in sorted(glob.glob(args.delta_glob)):
            data = json.load(open(bp, "r", encoding="utf-8"))
            delta_added.update(data.get("added", {}))
            delta_modified.update(data.get("modified", {}))
    print(f"[1] Loaded deltas: added={len(delta_added)}, modified={len(delta_modified)}")

    if os.path.exists(args.out_json_dir):
        shutil.rmtree(args.out_json_dir)
    os.makedirs(args.out_json_dir, exist_ok=True)

    new_files = sorted(f for f in os.listdir(args.new_en_dir) if f.endswith(".json") or f == "database_version")
    applied_added = 0
    applied_modified = 0

    for fn in new_files:
        p_new = os.path.join(args.new_en_dir, fn)
        p_old = os.path.join(args.prev_en_dir, fn)
        p_zh = os.path.join(args.prev_zh_dir, fn)
        p_out = os.path.join(args.out_json_dir, fn)

        if fn in SYSTEM_EXACT_ASSETS or not (os.path.exists(p_old) and os.path.exists(p_zh)):
            shutil.copy2(p_new, p_out)
            continue

        j_new = json.load(open(p_new, "r", encoding="utf-8"))
        j_old = json.load(open(p_old, "r", encoding="utf-8"))
        j_zh = json.load(open(p_zh, "r", encoding="utf-8"))

        if fn == "FlowConditionData.json":
            for item in j_new["items"]:
                if item.get("Id") == "0x0100005200072B65":
                    expr = item.get("Expression", "")
                    if 'RiziaDLCText.SaltanaToPlayer == "Your Majesty"' in expr and '"陛下"' not in expr:
                        item["Expression"] = '(RiziaDLCText.SaltanaToPlayer == "陛下" || RiziaDLCText.SaltanaToPlayer == "Your Majesty")'
            json.dump(j_new, open(p_out, "w", encoding="utf-8"), ensure_ascii=False, separators=(",", ":"))
            continue

        if isinstance(j_new, dict) and "items" in j_new and j_new["items"] and "Id" in j_new["items"][0]:
            m_old = {x["Id"]: x for x in j_old["items"]}
            m_zh = {x["Id"]: x for x in j_zh["items"]}
            out_items = []
            for it_new in j_new["items"]:
                iid = it_new["Id"]
                merged = merge_translated_fields(it_new, m_old[iid], m_zh[iid]) if (iid in m_old and iid in m_zh) else json.loads(json.dumps(it_new))
                delta = delta_added.get(iid) or delta_modified.get(iid)
                if delta:
                    for fpath, val in delta.items():
                        if any(sk in fpath for sk in ("OutputPins", "InputPins", "NextNodeIds")):
                            continue
                        if isinstance(val, str):
                            val = normalize_terms(val)
                            en_val = get_path_value(it_new, fpath)
                            if isinstance(en_val, str):
                                assert sorted(PH_RE.findall(en_val)) == sorted(PH_RE.findall(val)), f"Placeholder mismatch: {fn} {iid} {fpath}"
                                assert sorted(TAG_RE.findall(en_val)) == sorted(TAG_RE.findall(val)), f"RichText tag mismatch: {fn} {iid} {fpath}"
                        elif isinstance(val, list):
                            val = [normalize_terms(x) if isinstance(x, str) else x for x in val]
                        apply_path_value(merged, fpath, val)
                    if iid in delta_added:
                        applied_added += 1
                    else:
                        applied_modified += 1
                out_items.append(merged)
            j_out = dict(j_new)
            j_out["items"] = out_items
            json.dump(j_out, open(p_out, "w", encoding="utf-8"), ensure_ascii=False, separators=(",", ":"))
        else:
            same_en = open(p_new, encoding="utf-8").read() == open(p_old, encoding="utf-8").read()
            shutil.copy2(p_zh if same_en else p_new, p_out)

    print(f"[2] 3-way merge complete: applied_added={applied_added}, applied_modified={applied_modified}")

    # Codex keyword collision check
    cx = json.load(open(os.path.join(args.out_json_dir, "CodexEntryData.json"), "r", encoding="utf-8"))
    kw_map = defaultdict(set)
    for item in cx["items"]:
        props = item.get("CodexEntryProperties") or {}
        title = props.get("Title", "")
        for kw in props.get("Keywords") or []:
            if kw.strip():
                kw_map[kw.strip()].add(title)
    collisions = {k: sorted(v) for k, v in kw_map.items() if len(v) > 1}
    assert not collisions, f"Codex cross-title keyword collisions detected: {collisions}"
    print(f"[3] Codex integrity verified: {len(cx['items'])} entries, 0 collisions.")

    # Native UnityFS v8 repack + roundtrip check
    env = UnityPy.load(open(args.stock_bundle, "rb").read())
    replaced = 0
    for obj in env.objects:
        if obj.type.name == "TextAsset":
            d = obj.read()
            name = getattr(d, "m_Name", "")
            cand = os.path.join(args.out_json_dir, name if name == "database_version" else name + ".json")
            if os.path.exists(cand):
                d.m_Script = open(cand, "r", encoding="utf-8").read()
                d.save()
                replaced += 1
    assert replaced == len(new_files), f"Expected {len(new_files)} TextAssets replaced, got {replaced}"
    os.makedirs(os.path.dirname(os.path.abspath(args.out_bundle)), exist_ok=True)
    with open(args.out_bundle, "wb") as f:
        f.write(env.file.save(packer=(579, 3)))

    env2 = UnityPy.load(open(args.out_bundle, "rb").read())
    reloaded = 0
    for obj in env2.objects:
        if obj.type.name == "TextAsset":
            d2 = obj.read()
            raw = d2.m_Script.decode("utf-8") if isinstance(d2.m_Script, bytes) else d2.m_Script
            if d2.m_Name != "database_version":
                json.loads(raw)
            reloaded += 1
    assert reloaded == len(new_files)
    print(f"[4] Packed & roundtrip verified ({reloaded} TextAssets): {args.out_bundle}")
    print(f"    Size={os.path.getsize(args.out_bundle):,} B | SHA256={sha256_file(args.out_bundle)}")


if __name__ == "__main__":
    main()
