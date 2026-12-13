"""Package a FellowshipBuild.Build export for a static host with no server configuration."""
from pathlib import Path
import argparse, shutil, zipfile
root=Path(__file__).resolve().parents[1]
src=root/'Builds/Review'
dst=root/'Builds/Fellowship'
parser=argparse.ArgumentParser()
parser.add_argument('--zip', type=Path)
opts=parser.parse_args()
files=[src/'Build'/('Review.'+k) for k in ['loader.js','data.unityweb','framework.js.unityweb','wasm.unityweb']]
files.extend(f for f in (src/'StreamingAssets/aa').rglob('*') if f.is_file() and f.suffix in {'.hash','.json','.bin','.bundle'})
for f in files:
    assert f.is_file(), f
    target=dst/f.relative_to(src)
    target.parent.mkdir(exist_ok=True, parents=True)
    shutil.copyfile(f,target)
index=dst/'index.html'
shutil.copyfile(Path(__file__).with_name('Fellowship.html'),index)
if opts.zip:
    with zipfile.ZipFile(opts.zip, 'w', zipfile.ZIP_DEFLATED, compresslevel=3) as z:
        z.write(index,'index.html')
        for f in files: z.write(f,f.relative_to(src).as_posix())
    with zipfile.ZipFile(opts.zip) as z: assert z.testzip() is None
    print(opts.zip,opts.zip.stat().st_size)
