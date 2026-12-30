"""Offline source-key audit. Never imports reference translations or runs package code."""
import argparse
import json
import re
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
LOCALES = ROOT / "assets" / "locales"
LOCAL_CHN = ROOT.parent / "LC-Chinese-Project"


def extract_dotnet_us_strings(dll_path: Path) -> set[str]:
    """Read UTF-16LE user strings from a .NET assembly #US heap."""
    data = dll_path.read_bytes()
    # Find #US stream header in CLI metadata
    results = set()
    # Heuristic scan for printable UTF-16LE strings with English words
    # (fast and resilient across PE/CLI layouts)
    pattern = re.compile(rb"(?:[\x20-\x7e]\x00){4,220}")
    for m in pattern.finditer(data):
        try:
            s = m.group(0).decode("utf-16le").strip()
        except Exception:
            continue
        if not s or len(s) < 3 or len(s) > 180:
            continue
        # Filter out obvious code identifiers / paths / shader props
        if any(bad in s for bad in ("UnityEngine", "System.", "Assembly-", "Assets/", ".prefab", ".mat", "m_", "__", "0x", "http://", "https://")):
            continue
        if re.search(r"[A-Za-z]{2,}", s) and (" " in s or s.endswith(("!", "?", ".", ":", "]")) or s.isupper()):
            results.add(s)
    return results


def unique_pairs(pairs):
    data = {}
    for key, value in pairs:
        if key in data:
            raise ValueError(f"Duplicate key: {key!r}")
        data[key] = value
    return data


def flatten_locale_json(obj):
    flat = {}
    def walk(node, prefix=""):
        for key, value in node.items():
            if key in ("_meta", "_comment", "_note"):
                continue
            if isinstance(value, dict):
                walk(value, f"{prefix}{key}.")
            elif isinstance(value, str):
                if key in flat:
                    raise ValueError(f"Duplicate key across blocks: {prefix}{key!r}")
                flat[key] = value
            else:
                raise ValueError(f"Expected string or object for {prefix}{key!r}")
    walk(obj)
    return flat


def normalize(text):
    return text.replace("\r\n", "\n").replace("\r", "\n").strip().lower()


def cfg_keys(text):
    for line in text.splitlines():
        line = line.strip()
        if not line or line.startswith(("#", "//")):
            continue
        pair = re.split(r"(?<!\\)=", line, maxsplit=1)
        if len(pair) == 2 and all(pair):
            yield pair[0].replace(r"\=", "=").replace(r"\n", "\n").replace(r"\r", "\r")


def inventory(folder, include_mods=False):
    files = {}
    exact = set()
    actions = set()
    cfg_patterns = set()
    paths = sorted(folder.iterdir())
    if include_mods and (folder / "mods").is_dir():
        paths.extend(sorted((folder / "mods").iterdir()))
    for path in paths:
        if not path.is_file() or path.suffix not in (".json", ".cfg"):
            continue
        rel_name = str(path.relative_to(folder)).replace("\\", "/")
        text = path.read_text(encoding="utf-8-sig")
        if path.suffix == ".json":
            raw_obj = json.loads(text, object_pairs_hook=unique_pairs)
            action_block = raw_obj.get("actions") if isinstance(raw_obj.get("actions"), dict) else None
            if action_block is not None and path.name != "control-actions.json":
                rest_obj = {k: v for k, v in raw_obj.items() if k != "actions"}
                keys = flatten_locale_json(rest_obj)
                act_keys = flatten_locale_json(action_block)
                files[rel_name] = set(keys) | set(act_keys)
                exact.update(keys)
                actions.update(act_keys)
            else:
                keys = flatten_locale_json(raw_obj)
                files[rel_name] = set(keys)
                if path.name == "control-actions.json":
                    actions.update(keys)
                else:
                    exact.update(keys)
        else:
            keys = list(cfg_keys(text))
            files[rel_name] = keys
            for k in keys:
                if k.startswith(("r:", "sr:")):
                    cfg_patterns.add(k)
                else:
                    exact.add(k)
    if not exact and not actions and not cfg_patterns:
        raise ValueError(f"No entries in {folder}")
    return files, {normalize(k) for k in exact}, {normalize(k) for k in actions}, cfg_patterns


def reference(path, quiet=False):
    if path.is_dir():
        manifest = json.loads((path / "manifest.json").read_bytes())
        index = (path / "translations-clean" / "zh-CN.runtime.json").read_bytes()
    else:
        with zipfile.ZipFile(path) as package:
            manifest = json.loads(package.read("manifest.json"))
            names = [n for n in package.namelist() if n.endswith("translations-clean/zh-CN.runtime.json")]
            if len(names) != 1:
                raise ValueError("Expected one zh-CN runtime index")
            index = package.read(names[0])
    if manifest["name"] != "LC_Chinese_Project":
        raise ValueError("Expected LC_Chinese_Project")
    entries = json.loads(index)["entries"]
    # The packaged index includes cfg-exact rows. Skip patterns and non-translation rows.
    sources = set()
    regex_count = 0
    for entry in entries:
        if entry["mode"] != "translate":
            continue
        kind = entry.get("cfg_kind")
        if kind in ("cfg-regex", "cfg-regex-quoted"):
            regex_count += 1
            continue
        if kind not in (None, "cfg-exact"):
            raise ValueError(f"Unexpected source type: {kind}")
        source = entry["source"].replace(r"\r", "\r").replace(r"\n", "\n")
        sources.add(source.replace("\r\n", "\n").replace("\r", "\n").strip())
    if not sources:
        raise ValueError("No translatable sources")
    if not quiet:
        print(f"CHN {manifest['version_number']}: {len(sources)} literal samples, "
          f"{regex_count} pattern rows excluded")
    return sources


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--reference", type=Path, help="CHN source directory or ZIP (default: sibling LC-Chinese-Project)")
    parser.add_argument("--game-dll", type=Path, help="Optional Assembly-CSharp.dll prompt scan")
    parser.add_argument("--samples", action="store_true", help="Emit JSON source strings for LocaleSmoke on stdout")
    args = parser.parse_args()
    if args.reference is None and LOCAL_CHN.is_dir():
        args.reference = LOCAL_CHN
    if args.reference is not None and not args.reference.exists():
        parser.error(f"Reference not found: {args.reference}")
    if args.samples:
        if not args.reference:
            parser.error("Local CHN not found. Specify --reference DIR_OR_ZIP")
        print(json.dumps(sorted(reference(args.reference, quiet=True)), ensure_ascii=True))
        return
    cn, keys, cn_actions, cn_patterns = inventory(LOCALES / "zh-CN", include_mods=True)
    tw, tw_keys, tw_actions, tw_patterns = inventory(LOCALES / "zh-TW", include_mods=False)
    # 0.2.0 single-master + zh-TW delta overlay model: every zh-TW override key must exist in zh-CN master/mods.
    orphan_exact = tw_keys - keys
    orphan_actions = tw_actions - cn_actions
    orphan_patterns = tw_patterns - cn_patterns
    if orphan_exact or orphan_actions or orphan_patterns:
        raise SystemExit(
            f"Orphan zh-TW delta keys not present in zh-CN: "
            f"exact={len(orphan_exact)}, actions={len(orphan_actions)}, patterns={len(orphan_patterns)}")
    print(f"Master zh-CN files: {len(cn)}, normalized exact keys: {len(keys)}, actions: {len(cn_actions)}, regex: {len(cn_patterns)} | "
          f"zh-TW delta files: {len(tw)} (exact={len(tw_keys)}, actions={len(tw_actions)}, regex={len(tw_patterns)}, orphans=0)")
    if args.reference:
        print(f"Reference: {args.reference}")
        sources = reference(args.reference)
        absent = {normalize(k) for k in sources} - keys
        print(f"Outside exact map: {len(absent)} / {len({normalize(k) for k in sources})} "
              "(dynamic translations and intentional exclusions require separate review)")
        for key in sorted(absent):
            print(repr(key[:120]))
    else:
        print("Local CHN not found. Checked locale structure only.")
    if args.game_dll:
        prompts = extract_dotnet_us_strings(args.game_dll)
        for text in sorted(prompts):
            if len(text) <= 70 and normalize(text) not in keys and re.search(r"[:\[]|!$|\.\.\.$", text):
                print(repr(text))


if __name__ == "__main__":
    main()
