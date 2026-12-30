# SPDX-License-Identifier: GPL-3.0-only
from pathlib import Path
import hashlib, json, subprocess, shutil, zipfile, tempfile, tomllib, struct
root=Path(__file__).resolve().parent
def run(*args):
    subprocess.run(args,cwd=root,check=True)
cfg=tomllib.loads((root/'thunderstore.toml').read_text('utf-8-sig'))
meta=json.loads((root/'thunderstore/manifest.json').read_text('utf-8-sig'))
project={'AdvancedSpectator':'Code','LethalChinese':'src/LethalChinese','ShowLootOnPlanetFix':'.'}[meta['name']]
run('dotnet','build',project,'-c','Release','-p:NuGetAudit=false')
textures=json.loads((root/'texture-hashes.json').read_text('utf-8-sig'))
assert len(textures)==86
texture_stage=root/'artifacts/textures'
if texture_stage.exists():
    if texture_stage.is_symlink() or texture_stage.resolve()!=texture_stage: raise ValueError('Unsafe texture stage')
    shutil.rmtree(texture_stage)
for file,expected in textures.items():
    path=Path(file)
    if path.is_absolute() or '..' in path.parts or path.suffix.lower() not in ('.png', '.jpg'):
        raise ValueError(file)
    rel='assets/textures/'+file
    original=root/rel
    if not original.is_file():
        original=root.parent/('BepInEx/plugins/LethalChinese/'+rel)
    if hashlib.sha256(original.read_bytes()).hexdigest()!=expected:
        raise ValueError('Unexpected texture hash: '+file)
    target=texture_stage/file
    target.parent.mkdir(parents=True,exist_ok=True)
    shutil.copyfile(original,target)
font_name='WenKaiV81-Regular.ttf'
font_path='assets/fonts/'+font_name
runtime_font='BepInEx/plugins/LethalChinese/'+font_path
expected_font='db34aa1743c7c1ca8817308a84ea35490bad6a503da6187dfcd0471b94fd8815'
font=root/font_path
if not font.is_file():
    font=root.parent/runtime_font
if not font.is_file() or hashlib.sha256(font.read_bytes()).hexdigest()!=expected_font:
    raise ValueError('Missing or modified WenKaiV81-Regular.ttf CJK subset font')
ofl=root/'licenses/LXGW-WenKai-v1.530-OFL.txt'
if not ofl.is_file() or hashlib.sha256(ofl.read_bytes()).hexdigest()!='1a25e35da1031c6c3436fde545bb9cb5aca954e9873afe510c834b8b79bd21a0':
    raise ValueError('Missing or modified LXGW WenKai v1.530 upstream OFL notice')
font_stage=root/'artifacts/font'
if font_stage.exists():
    shutil.rmtree(font_stage)
font_stage.mkdir(exist_ok=True,parents=True)
shutil.copyfile(font,font_stage/font_name)
run('tcli','build')
z=root/'dist'/f"ALAN_TEAM-{meta['name']}-{meta['version_number']}.zip"
z_opt=z.with_suffix('.opt.zip')
# Keep the gallery on GitHub. Thunderstore cannot resolve repository-relative images.
gallery_url = meta['website_url'].replace('https://github.com/', 'https://raw.githubusercontent.com/') + '/main/docs/showcase/'
store_readme = (root/'README.md').read_bytes().replace(b'](docs/showcase/', b'](' + gallery_url.encode())
with zipfile.ZipFile(z,'r') as src_z, zipfile.ZipFile(z_opt,'w',compression=zipfile.ZIP_DEFLATED,compresslevel=9) as dst_z:
    for info in src_z.infolist():
        data = store_readme if info.filename == 'README.md' else src_z.read(info.filename)
        dst_z.writestr(info, data, compress_type=zipfile.ZIP_DEFLATED, compresslevel=9)
shutil.move(str(z_opt), str(z))
with zipfile.ZipFile(z) as f:
    assert f.testzip() is None
    assert f.read('README.md') == store_readme
    m=json.loads(f.read('manifest.json').decode('utf-8-sig'))
    assert all(m[k]==v for k,v in meta.items()),m
    assert len(m['description'])<=250
    desc_cf = m['description'].casefold()
    for bad in ('单主源', '模块引擎', 'modular engine', '热重载', '体积骤降', '正则路由', '双代缓存', '纯反射'):
        if bad in desc_cf:
            raise ValueError(f'Technical jargon forbidden in player-facing manifest description: {bad!r}')
    assert struct.unpack('>II',f.read('icon.png')[16:24])==(256,256)
    names=f.namelist()
    assert len(names)==len(set(names))
    for n in ['README.md','CHANGELOG.md','LICENSE','NOTICE.md']: assert f.read(n)
    dll=next(c for c in cfg['build']['copy'] if c['target'].endswith('.dll'))
    assert [p for p in names if p.lower().endswith('.dll')]==[dll['target']]
    assert f.read(dll['target'])==(root/dll['source']).read_bytes()
    assert [p for p in names if p.lower().endswith(('.ttf','.ttc','.otf'))]==[runtime_font]
    assert hashlib.sha256(f.read(runtime_font)).hexdigest()==expected_font
    assert not any(p.lower().endswith(('.pdb','.log','chn-core.json','chn-regex.cfg')) for p in names)
    assert len(textures)==86
    assert not any(p.startswith('Source/assets/textures/') for p in names)
    assert {p.removeprefix('BepInEx/plugins/LethalChinese/assets/textures/') for p in names
            if p.startswith('BepInEx/plugins/LethalChinese/assets/textures/') and p.lower().endswith(('.png', '.jpg'))}==set(textures)
    for file,expected in textures.items():
        assert hashlib.sha256(f.read("BepInEx/plugins/LethalChinese/assets/textures/"+file)).hexdigest()==expected
    for n in ["licenses/LC-Chinese-MIT.txt","licenses/THIRD_PARTY_LICENSES.md","licenses/OFL-1.1.txt","licenses/LXGW-WenKai-v1.530-OFL.txt"]:
        assert f.read(n)==(root/n).read_bytes()
    expected={'manifest.json','README.md','CHANGELOG.md','icon.png','LICENSE','NOTICE.md',dll['target']}
    expected.update({'PROVENANCE.md','AI_LOCALIZATION_GUIDE.md','BepInEx/plugins/LethalChinese/AI_LOCALIZATION_GUIDE.md',runtime_font,'licenses/LC-Chinese-MIT.txt','licenses/THIRD_PARTY_LICENSES.md','licenses/OFL-1.1.txt','licenses/LXGW-WenKai-v1.530-OFL.txt'})
    expected.update('BepInEx/plugins/LethalChinese/assets/textures/'+name for name in textures)
    locale_files = [
        *(f'assets/locales/zh-CN/{n}' for n in ('base-ui.json','control-actions.json','core.json','field-messages.cfg','field-ui.json','lore-terminal.json','mod-compat.cfg','terminal.json','ui-extra.json')),
        *(f'assets/locales/zh-CN/mods/{n}' for n in ('assignments.json','bcm.json','emergency-dice.json','football.json','huntdown.json','lethal-config-common.json','lethal-config-extended.json','lgu.json','locker.json','modpack-common.json','modpack-rules.cfg','toomanyemotes.cfg','toomanyemotes.json','wesley.cfg','wesley.json')),
        *(f'assets/locales/zh-TW/{n}' for n in ('control-actions.json','overrides.json','regex-overrides.cfg')),
    ]
    guide_bytes = (root/'AI_LOCALIZATION_GUIDE.md').read_bytes()
    assert f.read('AI_LOCALIZATION_GUIDE.md') == guide_bytes
    assert f.read('BepInEx/plugins/LethalChinese/AI_LOCALIZATION_GUIDE.md') == guide_bytes
    # Automated doc-code contract checks (prevent stale config sections/paths/private pack names)
    guide_text = guide_bytes.decode('utf-8-sig')
    readme_text = (root/'README.md').read_text('utf-8-sig')
    for bad_doc in ('→ `[Diagnostics]`', '→ [Diagnostics]', 'ALAN_TEAM-LethalChinese/assets/', '@scope:pure-config', 'LITE_V81', '终极纯净版'):
        if bad_doc in guide_text or bad_doc in readme_text:
            raise ValueError(f'Stale or forbidden doc contract reference: {bad_doc!r}')
    # Automated locale data invariant gates (0 cross-file conflicts, 0 double-escaped \\n keys, 0 zh-TW regressions)
    zh_cn_seen = {}
    def _flatten_json(obj, out):
        for kk, vv in obj.items():
            if kk in ('_meta', '_comment', '_note', 'actions', 'moons'):
                continue
            if isinstance(vv, dict):
                _flatten_json(vv, out)
            elif isinstance(vv, str):
                if '\\n' in kk and '\n' in vv and '\n' not in kk and not kk.startswith('HIGH FEVER DETECTED!!!\\n'):
                    raise ValueError(f'Double-escaped \\\\n in JSON key: {kk!r}')
                out[kk] = vv
    for rel in locale_files:
        raw_bytes = (root/rel).read_bytes()
        if raw_bytes.startswith(b'\xef\xbb\xbf'):
            raise ValueError(f'UTF-8 BOM forbidden in locale file: {rel}')
        if rel.startswith('assets/locales/zh-CN/') and not rel.endswith('control-actions.json'):
            if rel.endswith('.json'):
                entries = {}
                _flatten_json(json.loads(raw_bytes.decode('utf-8')), entries)
            else:
                entries = {}
                for ln in raw_bytes.decode('utf-8').splitlines():
                    s = ln.strip()
                    if not s or s.startswith('#') or s.startswith('//'):
                        continue
                    eq = next((idx for idx, ch in enumerate(s) if ch == '=' and (idx == 0 or s[idx-1] != '\\')), -1)
                    if eq > 0 and eq < len(s) - 1:
                        kk = s[:eq].replace('\\=', '=').replace('\\n', '\n').replace('\\r', '\r')
                        vv = s[eq+1:].replace('\\=', '=').replace('\\n', '\n').replace('\\r', '\r')
                        if not kk.startswith(('r:', 'sr:')):
                            entries[kk] = vv
            for kk, vv in entries.items():
                if kk in zh_cn_seen and zh_cn_seen[kk][1] != vv:
                    raise ValueError(f'zh-CN cross-file conflict on {kk!r}: {zh_cn_seen[kk]} vs ({rel}, {vv!r})')
                zh_cn_seen[kk] = (rel, vv)
        elif rel == 'assets/locales/zh-TW/overrides.json':
            tw_map = json.loads(raw_bytes.decode('utf-8'))
            forbidden_tw = ('鲼', '瘆', '墻', '鉆', '凈', '這里', '那里', '哪里', '復雜', '重復', '繁復', '雜志', '沖刺', '沖突', '沖擊', '沖動', '脈沖', '緩沖', '戰斗', '好斗', '特征', '關系', '聯系', '骯臟', '恐懼癥', '重癥', '假人', '重新整理一名', '毛發', '頭發', '干凈', '采礦', '折疊', '每周', '鑒於', '鮮艷', '家夥', '惡心', '不舍', '泄漏', '泄露', '粘合劑', '喂給', '喂進', '擠占', '幹旱')
            for kk, vv in tw_map.items():
                if kk not in zh_cn_seen:
                    raise ValueError(f'Orphan key in zh-TW/overrides.json: {kk!r}')
                for bad_tw in forbidden_tw:
                    if bad_tw in vv:
                        raise ValueError(f'zh-TW orthography/term regression {bad_tw!r} in key {kk!r}')
    for rel in locale_files:
        target='BepInEx/plugins/LethalChinese/'+rel
        expected.add(target)
        assert f.read(target)==(root/rel).read_bytes()
    if set(names)!=expected: raise ValueError(set(names)^expected)
    print('PASS',z,len(names))
