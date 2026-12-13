"""Package a FellowshipBuild.Build export for a static host with no server configuration."""
from pathlib import Path
import argparse, shutil, zipfile
root=Path(__file__).resolve().parents[1]
src=root/'Builds/Review'
dst=root/'Builds/Fellowship'
parser=argparse.ArgumentParser()
target=parser.add_mutually_exclusive_group()
target.add_argument('--zip', type=Path)
target.add_argument('--pc', type=Path, help='Package the Win64 review in a new directory.')
opts=parser.parse_args()
if opts.pc:
    player=root/'Builds/FellowshipPC'
    data=player/'Sticky Words_Data'
    if (data/'app.info').read_text(encoding='utf-8-sig').splitlines()[-1] != 'StickyWords Fellowship':
        raise ValueError('Expected the isolated review player.')
    if (player/'steam_appid.txt').exists() or (data/'Managed/SteamAchievementIntegration.dll').exists():
        raise ValueError('Unexpected Steam integration in review build.')
    # Keep editable copies and saves separate from builds. Never merge into a previous package.
    opts.pc.mkdir(parents=True, exist_ok=False)
    for name in ('Sticky Words.exe','UnityPlayer.dll','UnityCrashHandler64.exe'):
        shutil.copy2(player/name,opts.pc/name)
    for name in ('D3D12','MonoBleedingEdge'):
        shutil.copytree(player/name,opts.pc/name)
    def skip(path,names):
        if Path(path)==data/'StreamingAssets':
            return set(names)-{'aa'}
        return {n for n in names if n.lower() in ('steam_api64.dll','steamworks.net.txt')}
    shutil.copytree(data,opts.pc/data.name,ignore=skip)
    (opts.pc/'Lists').mkdir()
    for name in ('English','Chinese','CommunityEnglish','CommunityChinese'):
        shutil.copy2(player/'Lists'/(name+'.txt'),opts.pc/'Lists')
    print(opts.pc)
    raise SystemExit(0)
files=[src/'Build'/('Review.'+k) for k in ['loader.js','data.unityweb','framework.js.unityweb','wasm.unityweb']]
files.extend(f for f in (src/'StreamingAssets/aa').rglob('*') if f.is_file() and f.suffix in {'.hash','.json','.bin','.bundle'})
for f in files:
    assert f.is_file(), f
    target=dst/f.relative_to(src)
    target.parent.mkdir(exist_ok=True, parents=True)
    shutil.copyfile(f,target)
index=dst/'index.html'
shutil.copyfile(Path(__file__).with_name('Fellowship.html'),index)
lists=dst/'Lists'
lists.mkdir(exist_ok=True)
for f in Path(__file__).with_name('Lists').glob('*.txt'):
    if not (lists/f.name).exists(): shutil.copyfile(f,lists/f.name)
if opts.zip:
    with zipfile.ZipFile(opts.zip, 'w', zipfile.ZIP_DEFLATED, compresslevel=3) as z:
        z.write(index,'index.html')
        for f in Path(__file__).with_name('Lists').glob('*.txt'): z.write(lists/f.name,'Lists/'+f.name)
        for f in files: z.write(f,f.relative_to(src).as_posix())
    with zipfile.ZipFile(opts.zip) as z: assert z.testzip() is None
    print(opts.zip,opts.zip.stat().st_size)
