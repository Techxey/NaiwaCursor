"""Build a local Universal 2 test bundle on Windows using Zig, LIEF, and rcodesign.
Native releases should use build.sh with the Apple SDK. No SDK binaries are bundled.
"""
from pathlib import Path
import shutil, subprocess as sp, os, sys, struct, zipfile, io, plistlib
import lief
from PIL import Image
from hashlib import sha256

here=Path(__file__).resolve().parent
os.chdir(here)
work=Path(sys.argv[1]).resolve()
work.mkdir(parents=True,exist_ok=True)
zig,rc=sys.argv[2:4]
target=work/"NaiwaCursor.app"
os.environ.update(TEMP=str(work),TMP=str(work),ZIG_GLOBAL_CACHE_DIR=str(work/"cache"),ZIG_LOCAL_CACHE_DIR=str(work/"local"))
archs=['x86_64','aarch64']
frameworks={'Foundation':'C','AppKit':'C','Carbon':'A','CoreFoundation':'A'}
paths={k:f'/System/Library/Frameworks/{k}.framework/Versions/{v}/{k}' for k,v in frameworks.items()}
paths['objc']='/usr/lib/libobjc.A.dylib'
symbols={k:set() for k in paths}
foundation='NSArray NSBundle NSCache NSData NSUserDefaults NSProcessInfo NSRunLoop NSString NSTimer NSAffineTransform'.split()
appkit='NSAlert NSApplication NSBezierPath NSColor NSCursor NSEvent NSGradient NSGraphicsContext NSImage NSScreen NSStatusBar NSView NSWindow NSWorkspace'.split()
def classify(s):
    if s.startswith(('_objc_','__objc_')):return 'objc'
    if s.startswith(('_OBJC_CLASS_$_','_OBJC_METACLASS_$_')):
        cls=s.split('$')[-1][1:]
        if cls=='NSObject':return 'objc'
        if cls in appkit:return 'AppKit'
        if cls in foundation:return 'Foundation'
        raise ValueError(cls)
    if s in ['_NSRunLoopCommonModes','_NSHomeDirectory']:return 'Foundation'
    if s=='___CFConstantStringClassReference':return 'CoreFoundation'
    if s in ['_RegisterEventHotKey','_UnregisterEventHotKey','_RemoveEventHandler','_InstallEventHandler','_GetApplicationEventTarget']:return 'Carbon'
    return None # Zig provides the libSystem .tbd
def run(*cmd):sp.run(list(map(str,cmd)),check=True)
for a in archs:
    obj=work/(a+'.o')
    run(zig,'cc','-target',a+'-macos.12.0','-x','objective-c++','-std=c++17','-DNAIWA_CROSS','-O2','-fobjc-arc','-fblocks','-fno-exceptions','-fno-rtti','-fno-objc-exceptions','-Wall','-Wextra','-c','main.mm','-o',obj)
    f=lief.parse(str(obj))
    for s in f.symbols:
        if s.raw_type==1:
            k=classify(s.name)
            if k:symbols[k].add(s.name)
for k,v in symbols.items():
    (work/('lib'+k+'.tbd')).write_text(f"""--- !tapi-tbd
tbd-version: 4
targets: [ x86_64-macos, arm64-macos ]
install-name: '{paths[k]}'
current-version: 1.0
compatibility-version: 1.0
exports:
  - targets: [ x86_64-macos, arm64-macos ]
    symbols: [ {', '.join(repr(s) for s in sorted(v))} ]
...
""", encoding="ascii")
fat=bytearray(struct.pack('>II',0xcafebabe,2)+bytes(40))
for idx,a in enumerate(archs):
    out=work/(a+'.mac')
    run(zig,'cc','-target',a+'-macos.12.0',work/(a+'.o'),'-L'+str(work),*['-l'+k for k in paths],'-Wl,-headerpad_max_install_names','-s','-o',out)
    body=out.read_bytes()
    magic,cpu,sub,kind=struct.unpack_from('<IIII',body)
    assert magic==0xfeedfacf and kind==2
    fat.extend(bytes(-len(fat)%16384))
    struct.pack_into('>IIIII',fat,8+idx*20,cpu,sub,len(fat),len(body),14)
    fat+=body
    f=lief.parse(str(out))
    print(a,len(body),[l.name for l in f.libraries],flush=True)
mac=target/'Contents/MacOS'
res=target/'Contents/Resources'
mac.mkdir(exist_ok=True,parents=True)
(res/'UI').mkdir(exist_ok=True,parents=True)
(mac/'NaiwaCursor').write_bytes(fat)
shutil.copy('Info.plist',mac.parent)
shutil.copy('../art/poses.pak',res)
with Image.open('../art/frog.ico') as ico:
    ico.ico.getimage((48,48)).save('UI/status.png')
    chunks=b''
    for kind,size in [(b'icp4',16),(b'icp5',32),(b'icp6',64),(b'ic07',128),(b'ic11',32),(b'ic12',64)]:
        buf=io.BytesIO();ico.ico.getimage((size,size)).save(buf,'PNG')
        chunks+=kind+struct.pack('>I',8+buf.tell())+buf.getvalue()
    Path('Frog.icns').write_bytes(b'icns'+struct.pack('>I',8+len(chunks))+chunks)
shutil.copy('Frog.icns',res)
for file in Path('UI').glob('*.png'):shutil.copy(file,res/'UI')
run(rc,'sign',target)
def pack(z, file, name, executable=False):
    info=zipfile.ZipInfo.from_file(file,name)
    info.create_system=3
    info.external_attr=(0o100755 if executable else 0o100644)<<16
    z.writestr(info,file.read_bytes(),compress_type=zipfile.ZIP_DEFLATED,compresslevel=5)
dest=here.parents[1]/'奶小蛙光标-macOS-v1.2.0.zip'
with zipfile.ZipFile(dest,'w') as z:
    for f in sorted(target.rglob('*')):
        if f.is_file():pack(z,f,f.relative_to(work).as_posix(),f.parent==mac)
print(dest.name,dest.stat().st_size,sha256(dest.read_bytes()).hexdigest())
