"""Manual balanced build. Run with Python 3 + fonttools. No Unity writes."""
from pathlib import Path
import hashlib, re, unicodedata, tempfile, os
from fontTools import subset
from fontTools.ttLib import TTFont

HERE = Path(__file__).resolve().parent
SRC = HERE / 'Original.otf'
ROOT = HERE.parents[1]
OUT = HERE / 'Balanced.otf'
SHA = '2c76254f6fc379fddfce0a7e84fb5385bb135d3e399294f6eeb6680d0365b74b'
if hashlib.sha256(SRC.read_bytes()).hexdigest() != SHA:
    raise ValueError('Unexpected original font. Check backup before rebuilding.')
font = TTFont(SRC, recalcTimestamp=False)
cmap = set(font.getBestCmap())
base = set(''.join(bytes([row,col]).decode('gb2312','ignore')
                   for row in range(176,216) for col in range(161,255)))
assert len(base) == 3755
basic = set(map(chr,range(32,127))) | set(map(chr,range(0xff01,0xff5f)))
basic.update('，。！？：；、“”‘’（）《》【】……—·…「」『』〔〕〈〉～　×÷≤≥≠±∞↑↓←→★☆●○▲▼◆■％℃￥−✓')
project = set()
count = 0
for path in (ROOT/'Assets'/'_Project').rglob('*'):
    if path.suffix.lower() not in {'.cs','.asset','.unity','.prefab','.json','.txt','.csv','.xml','.uxml','.bytes','.tsv','.yaml','.anim'} or 'Editor' in path.parts:
        continue
    if not path.is_file() or path.name in {'COPYRIGHT.txt','OFL.txt'}:
        continue
    data = path.read_bytes()
    if b'\0' in data:
        continue
    text = data.decode('utf-8-sig')
    # Unity YAML, C# and JSON can encode Chinese via Unicode escapes.
    text = re.sub(r'\\(?:u([0-9a-fA-F]{4})|U([0-9a-fA-F]{8}))',
                  lambda m: chr(int(m[1] or m[2],16)), text)
    project.update(text)
    count += 1
extra = HERE/'extra.txt'
if extra.exists():
    project.update(extra.read_text(encoding='utf-8-sig'))
project = {ord(c) for c in project if c.isprintable() or c=='　'}
wanted = project | set(map(ord,base | basic))
keep = wanted & cmap
if not set(map(ord,base)) <= keep or len(project) < 100:
    raise ValueError('Missing common characters or project scan failed')
opts = subset.Options()
opts.layout_features = ['*']
opts.name_IDs = ['*']
opts.name_languages = ['*']
opts.notdef_outline = True
opts.recalc_timestamp = False
job = subset.Subsetter(options=opts)
job.populate(unicodes=keep)
job.subset(font)
for rec in font['name'].names:
    if rec.nameID in (3,5):
        rec.string = (rec.toUnicode()+'; RewriteRules Balanced subset').encode(rec.getEncoding())
fd,tmp = tempfile.mkstemp(dir=HERE,suffix='.tmp')
os.close(fd)
try:
    font.save(tmp)
    with TTFont(tmp) as result:
        actual = result.getBestCmap()
        missing = keep - set(actual)
        if missing or any(actual[u]=='.notdef' for u in keep):
            raise ValueError('Missing original glyphs: '+str(missing))
    os.replace(tmp,OUT)
finally:
    Path(tmp).unlink(missing_ok=True)
print('Files',count,'project',len(project),'common',len(base),'kept',len(keep),
      'bytes',OUT.stat().st_size,'lost',len(missing))
print('Unsupported in source:',ascii(''.join(map(chr,sorted(project-cmap)))))
print('Optional unavailable:',ascii(''.join(map(chr,sorted(set(map(ord,basic))-cmap)))))
print('SHA256',hashlib.sha256(OUT.read_bytes()).hexdigest())
