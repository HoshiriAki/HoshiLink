# SPDX-License-Identifier: Apache-2.0
"""Drive the shipped broker. Never open the user's real frame directory."""
from pathlib import Path
import os, subprocess, tempfile, time
exe=Path('dist/Broker.exe').resolve()
with tempfile.TemporaryDirectory() as tmp:
    file=Path(tmp)/'ScrcpyMF52-Frames'/'live35.nv12'
    file.parent.mkdir()
    file.write_bytes(b'other session')
    env=dict(os.environ)
    env.update(PROGRAMDATA=tmp,HOSHI_CAPACITY='3110400',HOSHI_MAP='')
    assert b'HLACCESS frame 00000000' in subprocess.check_output([exe,'--access'],env=env)
    assert list(file.parent.iterdir())==[file]
    print("PASS A043 frame access probe leaves no file")
    for mode,stage in [('invalid','configuration'),('1920x1080@30/0','frame_file')]:
        env['HOSHI_MODES']=mode
        start=time.monotonic()
        p=subprocess.run([exe],env=env,capture_output=True,input=b'quit\n',timeout=12)
        assert p.returncode==1 and ('HLMF '+stage+' ').encode() in p.stdout,(p.returncode,p.stdout)
        if stage=='frame_file':assert time.monotonic()-start>1.3
        assert file.read_bytes()==b'other session'
        print('PASS A042 real broker',p.stdout.strip())
