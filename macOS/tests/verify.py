"""Verify the archive on the build host. This cannot replace codesign/Gatekeeper on a Mac."""
import hashlib,io,zipfile,struct,sys,plistlib
from pathlib import Path
from PIL import Image

def check(exe, info, resources):
    fat,count=struct.unpack_from('>II',exe)
    assert fat==0xcafebabe and count==2
    for i,kind in enumerate([0x01000007,0x0100000c]):
        cpu,sub,start,size,shift=struct.unpack_from('>IIIII',exe,8+i*20)
        assert start%(1<<shift)==0 and cpu==kind and shift>=14
        d=exe[start:start+size]
        magic,c,s,typ,n,cmdsize,flags,_=struct.unpack_from('<8I',d)
        assert (magic,c,s,typ)==(0xfeedfacf,cpu,sub,2) and flags&0x200000
        pos=32;libs=set();segments={};sig=None;entry=None
        for j in range(n):
            cmd,width=struct.unpack_from('<II',d,pos)
            assert width>=8 and width%8==0
            if cmd==0x1d:
                sig,l=struct.unpack_from('<2I',d,pos+8)
                assert sig+l==len(d)
            if cmd==0x19:
                name,va,vs,fo,fs=struct.unpack_from('<16s4Q',d,pos+8)
                assert fs<=vs and fo+fs<=len(d)
                segments[name.strip(b'\0')]=(va,fo,fs)
            if cmd==0xc:
                f=pos+struct.unpack_from('<I',d,pos+8)[0]
                dep=d[f:pos+width].split(b'\0')[0].decode()
                assert dep.startswith(('/System/Library/Frameworks/','/usr/lib/'))
                libs.add(dep.split('/')[-1])
            if cmd==0x80000028:entry=struct.unpack_from('<Q',d,pos+8)[0]
            if cmd==0x32:assert struct.unpack_from('<II',d,pos+8)==(1,0xc0000)
            pos+=width
        assert pos==cmdsize+32 and entry<segments[b'__TEXT'][2] and sig
        assert libs=={'Foundation','AppKit','CoreFoundation','Carbon','libSystem.B.dylib','libobjc.A.dylib'}
        magic,ln,n=struct.unpack_from('>III',d,sig)
        assert magic==0xfade0cc0 and sig+ln<=len(d)
        slots={}
        for j in range(n):
            slot,at=struct.unpack_from('>II',d,sig+12+j*8)
            l=struct.unpack_from('>I',d,sig+at+4)[0]
            slots[slot]=d[sig+at:sig+at+l]
        cd=slots[0]
        magic,ln,ver,flags,h,ident,extra,pages,limit,hs,algo,platform,page=struct.unpack_from('>9I4B',cd)
        assert magic==0xfade0c02 and flags&2 and algo==2 and hs==32 and limit==sig
        assert cd[ident:].split(b'\0')[0].decode()==plistlib.loads(info)['CFBundleIdentifier']
        page=1<<page
        assert pages==(limit+page-1)//page and extra>=3
        for j in range(pages):
            assert hashlib.sha256(d[j*page:min(limit,j*page+page)]).digest()==cd[h+j*hs:h+(j+1)*hs]
        for idx,buf in [(1,info),(2,slots[2]),(3,resources)]:
            assert hashlib.sha256(buf).digest()==cd[h-idx*hs:h-(idx-1)*hs]
        print(['Intel','Apple Silicon'][i],pages,'signed code pages verified, including Info, requirements, resources')
def run(archive):
    with zipfile.ZipFile(archive) as z:
        assert z.testzip() is None
        root='NaiwaCursor.app/Contents/'
        assert all(name.startswith(root) and '..' not in name and '\\' not in name for name in z.namelist())
        file=lambda name:z.read(root+name)
        assert (z.getinfo(root+'MacOS/NaiwaCursor').external_attr>>16)==0o100755
        info=file('Info.plist')
        manifest=file('_CodeSignature/CodeResources')
        check(file('MacOS/NaiwaCursor'),info,manifest)
        entries=plistlib.loads(manifest)['files2']
        assert set(entries)=={name[len(root):] for name in z.namelist() if name.startswith(root+'Resources/')}
        for path,rec in entries.items():
            data=file(path);assert hashlib.sha256(data).digest()==rec['hash2']
            if path.endswith('.png'):Image.open(io.BytesIO(data)).load()
        assert Image.open(io.BytesIO(file('Resources/UI/base.png'))).size==(1864,1192)
        for i in range(1,27):
            for k in ['title','hot','grid','index']:assert f'Resources/UI/{k}{i}.png' in entries
        for i in range(40,181,5):assert f'Resources/UI/delay{i}.png' in entries
        data=file('Resources/poses.pak')
        assert data==Path(__file__).resolve().parents[2].joinpath('art/poses.pak').read_bytes()
        f=io.BytesIO(data)
        n=lambda:struct.unpack('<i',f.read(4))[0]
        assert f.read(4)==b'NAI2' and n()==31
        tracks={}
        for i in range(31):
            key=f.read(n()).decode();count=n();tracks[key]=count
            for j in range(count):
                x,y,u,size=n(),n(),n(),n()
                assert 0<u<=2048
                im=Image.open(io.BytesIO(f.read(size)));im.load()
                assert im.mode=='RGBA'
        assert f.tell()==len(data) and len(tracks)==31 and tracks['feast']==126 and sum(tracks.values())==1134
        print(len(entries),'resource seals, 31 tracks, 1134 original frames, executable permissions, ZIP CRC OK')
if __name__=='__main__':run(sys.argv[1])
