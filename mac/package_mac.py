"""Package verified Electron and portable CPython archives without losing Unix modes."""
from pathlib import Path
import zipfile,tarfile,hashlib,plistlib,sys,stat,posixpath,struct
base=Path(sys.argv[1])
osarch={'arm64':'Apple-Silicon','x86_64':'Intel'}
prefix='轻读.app/Contents/'
res=prefix+'Resources/'
def add(name,b,mode=0o100644):
    info=zipfile.ZipInfo(name,(2026,12,20,0,0,0))
    info.create_system=3
    info.external_attr=mode<<16
    out.writestr(info,b,compress_type=zipfile.ZIP_DEFLATED,compresslevel=2)
def verify(path,sha):
    assert hashlib.sha256(path.read_bytes()).hexdigest()==sha
for arch,name in osarch.items():
    target=Path('QingDu-1.3.0-macOS-'+name+'.zip')
    f=base/('electron-v45.8.2-darwin-'+('x64' if arch=='x86_64' else arch)+'.zip')
    verify(f,{'arm64':'4b70082b29acbb746d1a0d4f20290ca7f988f2c07a29a2082b2b3b88bac79b1e','x86_64':'5f24b6b10fdc4c40ca1ff4927cc4f7f29a3743f63230a4970d10c282f5b8ab2f'}[arch])
    py=base/(arch+'.tar.gz')
    verify(py,{'arm64':'608715a9847420a9928bdf8d2fb8138b85fdd688880a5f957c25513160597255','x86_64':'c6383b7e07bfda82bde259e716b1a66b57e794601bc883c4a60a14d5685fa995'}[arch])
    with zipfile.ZipFile(target,'w') as out,zipfile.ZipFile(f) as z:
        for item in z.infolist():
            n=item.filename
            if item.is_dir() or n.endswith('default_app.asar'):continue
            data=z.read(item)
            if not n.startswith('Electron.app/'):
                add(res+'electron-licenses/'+n,data);continue
            n=n.replace('Electron.app/','轻读.app/',1)
            if n==prefix+'Info.plist':
                p=plistlib.loads(data);p.pop('ElectronAsarIntegrity',None)
                p.update(CFBundleName='轻读',CFBundleDisplayName='轻读',CFBundleIdentifier='io.github.krisztiantsui.qingdu',CFBundleVersion='1.3.0',CFBundleShortVersionString='1.3.0',NSAppleEventsUsageDescription='通过系统事件复制选中的文字用于朗读。',NSScreenCaptureUsageDescription='框选屏幕区域并在本机识别文字。')
                data=plistlib.dumps(p)
            if n==res+'electron.icns':data=Path('qingdu.icns').read_bytes()
            add(n,data,item.external_attr>>16)
        with tarfile.open(py) as archive:
            for item in archive:
                if item.issym():add(res+item.name,item.linkname.encode(),0o120777)
                elif item.isfile() or item.islnk():add(res+item.name,archive.extractfile(item).read(),stat.S_IFREG|item.mode)
        deps=base/('deps-'+arch)
        for file in deps.rglob('*'):
            if not file.is_file() or file.relative_to(deps).parts[0]=='bin':continue
            add(res+'python/lib/python3.12/site-packages/'+file.relative_to(deps).as_posix(),file.read_bytes(),0o100755 if file.suffix=='.so' else 0o100644)
        for file in Path('app').iterdir():
            if file.is_file():add(res+'app/'+file.name,file.read_bytes())
        add('使用说明.txt',Path('使用说明.txt').read_bytes())
    with zipfile.ZipFile(target) as check:
        assert check.testzip() is None
        names=set(check.namelist());assert len(names)==len(check.infolist())
        for n in [prefix+'MacOS/Electron',res+'python/bin/python3.12']:
            assert check.getinfo(n).external_attr>>16 & 0o111
            assert struct.unpack_from('<I',check.read(n),4)[0]==(0x100000c if arch=='arm64' else 0x1000007)
        links={item.filename:check.read(item).decode() for item in check.infolist() if stat.S_ISLNK(item.external_attr>>16)}
        for item in check.infolist():
            if stat.S_ISLNK(item.external_attr>>16):
                link=posixpath.normpath(posixpath.join(posixpath.dirname(item.filename),check.read(item).decode()))
                for _ in range(12):
                    ancestor=next((k for k in links if k==link or link.startswith(k+'/')),None)
                    if not ancestor:break
                    link=posixpath.normpath(posixpath.join(posixpath.dirname(ancestor),links[ancestor])+link[len(ancestor):])
                assert link.startswith(prefix) and (link in names or any(k.startswith(link+'/') for k in names)),link
        print(target,target.stat().st_size,flush=True)
