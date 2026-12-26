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
    expected.update({'PROVENANCE.md',runtime_font,'licenses/LC-Chinese-MIT.txt','licenses/THIRD_PARTY_LICENSES.md','licenses/OFL-1.1.txt','licenses/LXGW-WenKai-v1.530-OFL.txt'})
    expected.update('BepInEx/plugins/LethalChinese/assets/textures/'+name for name in textures)
    locale_files = [
        *(f'assets/locales/zh-CN/{n}' for n in ('control-actions.json','core.json','field-messages.cfg','field-ui.json','lore-terminal.json','mod-compat.cfg','mod-ui.json','terminal.json','ui-extra.json')),
        *(f'assets/locales/zh-CN/mods/{n}' for n in ('bcm.json','emergency-dice.json','lethal-config.json','lgu.json')),
        *(f'assets/locales/zh-TW/{n}' for n in ('control-actions.json','overrides.json','regex-overrides.cfg')),
    ]
    for rel in locale_files:
        target='BepInEx/plugins/LethalChinese/'+rel
        expected.add(target)
        assert f.read(target)==(root/rel).read_bytes()
    if set(names)!=expected: raise ValueError(set(names)^expected)
    print('PASS',z,len(names))
