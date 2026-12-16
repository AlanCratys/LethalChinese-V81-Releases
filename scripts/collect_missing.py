"""Audit untranslated config descriptions and LethalChinese missing-report.json files against both zh-CN and zh-TW locales."""
import argparse
from collections import defaultdict
import json
import os
from pathlib import Path
import re
import subprocess

ROOT = Path(__file__).resolve().parents[1]
DEFAULT = Path(os.getenv('APPDATA', '.')) / 'com.kesomannen.gale/lethal-company/profiles/PURE/BepInEx/config'


def load_report_file(report_path, sources, areas, user_translations):
    data = json.loads(report_path.read_text('utf-8-sig', errors='replace'))
    for entry in data.get('entries', []):
        text = entry.get('text', '')
        if not text:
            continue
        source = entry.get('source') or ('mod:' + entry['modId'] if entry.get('modId') else 'vanilla')
        area = entry.get('area') or 'UI'
        sources[text].add(source)
        areas[text].add(area)

    for text, val in (data.get('vanilla') or {}).items():
        sources[text].add('vanilla')
        if isinstance(val, str) and val.strip():
            user_translations[text] = val.strip()

    for mod_id, mapping in (data.get('mods') or {}).items():
        if not isinstance(mapping, dict):
            continue
        for text, val in mapping.items():
            sources[text].add(f'mod:{mod_id}')
            if isinstance(val, str) and val.strip():
                user_translations[text] = val.strip()


def collect_from_config(folder, sources, areas, user_translations):
    for path in sorted(folder.glob('*.cfg')):
        for line in path.read_text('utf-8-sig', errors='replace').splitlines():
            # BepInEx uses ## for descriptions. Never read settings, defaults or acceptable values into reports.
            if not line.startswith('## '):
                continue
            text = line[3:].strip()
            if text.startswith(('Settings file was created by plugin ', 'Plugin GUID:', '"', '---')):
                continue
            if not 3 <= len(text) <= 360 or not re.search('[a-zA-Z]{3}', text):
                continue
            if re.search(r'[^ -~]|@|://|\\|\d{6}|password|token|secret|api key', text, re.I):
                continue
            sources[text].add(f'cfg:{path.name}')
            areas[text].add('Config')

    report_file = folder / 'LethalChinese.missing-report.json'
    if report_file.exists():
        load_report_file(report_file, sources, areas, user_translations)

    # Backward compatibility for legacy TSV samples
    samples = folder / 'LethalChinese.missing.tsv'
    if samples.exists():
        for line in samples.read_text('utf-8-sig', errors='replace').splitlines():
            if not line or line.startswith('#'):
                continue
            parts = line.split('\t')
            if len(parts) == 4:
                _, source, area, text = parts
                text = text.replace('\\n', '\n')
                sources[text].add(source)
                areas[text].add(area)
            elif len(parts) == 3 and parts[1] in ('Settings', 'Controls', 'LethalConfig'):
                _, area, text = parts
                sources[text].add('mod:LethalConfig' if area == 'LethalConfig' else 'unknown')
                areas[text].add(area)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--config', type=Path, default=None, help='BepInEx/config directory to scan')
    parser.add_argument('--report', type=Path, action='append', default=[], help='One or more player-submitted LethalChinese.missing-report.json files')
    parser.add_argument('--output', type=Path, default=ROOT / 'artifacts/missing.json')
    args = parser.parse_args()

    sources = defaultdict(set)
    areas = defaultdict(set)
    user_translations = {}

    if args.report:
        for rp in args.report:
            if not rp.is_file():
                parser.error(f'Report file not found: {rp}')
            load_report_file(rp, sources, areas, user_translations)

    config_dir = args.config if args.config is not None else (None if args.report else DEFAULT)
    if config_dir is not None:
        if not config_dir.is_dir():
            parser.error('Specify a valid BepInEx config directory with --config or a report file with --report')
        collect_from_config(config_dir, sources, areas, user_translations)

    result = subprocess.run(
        ['dotnet', 'run', '--project', 'tests/LocaleSmoke', '-c', 'Release', '--', '.', '--audit'],
        cwd=ROOT, input=json.dumps(sorted(sources)), capture_output=True, encoding='utf-8', errors='replace')
    if result.returncode:
        raise SystemExit(result.stdout + result.stderr)

    report = {}
    for line in result.stdout.splitlines():
        locale, _, data = line.partition('\t')
        if locale in ('zh-CN', 'zh-TW'):
            missing_list = json.loads(data)
            vanilla_template = {}
            mod_templates = defaultdict(dict)
            entries = []
            for text in missing_list:
                srcs = sorted(sources[text])
                ar = sorted(areas[text])
                suggested = user_translations.get(text, '')
                entry = {'text': text, 'sources': srcs, 'areas': ar}
                if suggested:
                    entry['suggested'] = suggested
                entries.append(entry)
                if any(s == 'vanilla' for s in srcs):
                    vanilla_template[text] = suggested
                for s in srcs:
                    if s.startswith('mod:'):
                        mod_templates[s[4:]][text] = suggested
            report[locale] = {
                'count': len(entries),
                'vanilla': vanilla_template,
                'mods': dict(sorted(mod_templates.items())),
                'entries': entries,
            }

    if len(report) != 2:
        raise SystemExit('Incomplete locale audit')

    args.output.parent.mkdir(parents=True, exist_ok=True)
    args.output.write_text(json.dumps(report, ensure_ascii=False, indent=2), 'utf-8')
    print(args.output, len(sources), 'candidates', {k: v['count'] for k, v in report.items()})


if __name__ == '__main__':
    main()
