"""Serve only the local review export, or package those same files for itch.io."""
from pathlib import Path
import http.server, os, re, sys, threading, urllib.request, webbrowser, zipfile
from functools import partial

root = Path(__file__).resolve().parent
site = root / 'Game'
address = ('127.0.0.1', 8733)
url = 'http://%s:%s/' % address
lists = ['English', 'Chinese', 'CommunityEnglish', 'CommunityChinese']

def check_lists():
    for name in lists:
        title = False
        count = 0
        for line_no, text in enumerate((site/'Lists'/(name+'.txt')).read_text(encoding='utf-8-sig').splitlines(), 1):
            text = text.strip()
            if not text or text.startswith('#'): continue
            if not title:
                title = True
                continue
            if name.endswith('Chinese'):
                word, *sounds = text.split()
                valid = (re.fullmatch(r'[\u3400-\u9fff]+',word) and len(sounds)==len(word)
                         and all(re.fullmatch('[A-Za-z]+',s) for s in sounds))
            else:
                valid = re.fullmatch('[A-Za-z]+',text)
            if not valid:
                raise ValueError(f'Check {name}.txt, line {line_no}.')
            count += 1
        if not count: raise ValueError(f'Add a title and words to {name}.txt.')

def package():
    check_lists()
    output = root.parent / 'Sticky Words Fellowship Web.zip'
    files = [site/'index.html'] + [site/'Lists'/(name+'.txt') for name in lists]
    files.extend(site/'Build'/('Review.'+suffix) for suffix in ['loader.js','data.unityweb','framework.js.unityweb','wasm.unityweb'])
    files.extend(p for p in (site/'StreamingAssets'/'aa').rglob('*')
                 if p.is_file() and p.suffix in {'.hash','.json','.bin','.bundle'})
    tmp = output.with_suffix('.zip.part')
    try:
        with zipfile.ZipFile(tmp,'w',zipfile.ZIP_DEFLATED,compresslevel=3) as z:
            for f in files: z.write(f,f.relative_to(site).as_posix())
        with zipfile.ZipFile(tmp) as z:
            if z.testzip() is not None: raise IOError('ZIP verification failed')
        os.replace(tmp,output)
    finally:
        tmp.unlink(missing_ok=True)
    print('Ready to upload:',output)

class Handler(http.server.SimpleHTTPRequestHandler):
    def end_headers(self):
        self.send_header('Cache-Control','no-cache')
        super().end_headers()
    def list_directory(self,path):
        self.send_error(404)
    def log_message(self,*args):
        pass

def launch():
    if not (site/'index.html').is_file(): raise FileNotFoundError('Missing Game/index.html')
    show = '--no-browser' not in sys.argv
    class PreviewServer(http.server.ThreadingHTTPServer):
        allow_reuse_address = False
    try:
        server = PreviewServer(address,partial(Handler,directory=str(site)))
    except OSError:
        with urllib.request.urlopen(url,timeout=2) as r:
            if b'<title>Sticky Words</title>' not in r.read(2000): raise
        if show: webbrowser.open(url)
        return
    print('Sticky Words is running at',url,flush=True)
    print('Close this window to stop the preview.',flush=True)
    if show: threading.Timer(.3,webbrowser.open,args=(url,)).start()
    with server: server.serve_forever()

if __name__=='__main__':
    try:
        if '--zip' in sys.argv: package()
        else: launch()
    except KeyboardInterrupt: pass
    except Exception as error:
        print('Could not complete the request.',error)
        sys.exit(1)
