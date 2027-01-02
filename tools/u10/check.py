"""Safe negative test with a missing build. No device interactions."""
import json,subprocess,sys,tempfile,zipfile
from pathlib import Path
with tempfile.TemporaryDirectory() as d:
    root=Path(d)
    r=subprocess.run([sys.executable,Path(__file__).resolve().with_name('accept.py'),'--run','--root',root/'missing'],cwd=root)
    assert r.returncode==1
    with zipfile.ZipFile(next(root.glob('U10-*.zip'))) as z:
        assert z.namelist()==['diagnostics.json']
        data=json.loads(z.read('diagnostics.json'))
        assert data['result']=='INCOMPLETE' and data['samples']==[]
        assert data['error'] in ('WINDOWS_11_REQUIRED','WINDOWS_CLIENT_REQUIRED','USE_STANDARD_DESKTOP','MISSING_HOST'),data
        assert str(root) not in str(data)
        print('PASS negative acceptance and archive redaction',data['error'])
