"""Check product names, placeholders, local links and offline guide coverage."""
from pathlib import Path
import json,re
root=Path(__file__).resolve().parents[1]
def unique(pairs):
    table=dict(pairs)
    assert len(table)==len(pairs), 'duplicate message'
    return table
catalogs={p.stem:json.loads(p.read_text('utf-8'),object_pairs_hook=unique) for p in (root/'apps/i18n').glob('*.json')}
assert len(catalogs)==16
terms='AAudio AEC3 Android Steam VB-CABLE ADB mDNS WAV OBS Ko-fi Windows USB'.split()
for code,t in catalogs.items():
    assert t.keys()==catalogs['zh-CN'].keys()
    for key,value in t.items():
        assert value.strip() and '\ufffd' not in value
        for name in terms:
            assert name not in key or name in value,(code,key,value)
        assert re.findall(r'{[^}]+}',key)==re.findall(r'{[^}]+}',value),(code,key)
    readme=root/({'zh-CN':'README.md','en':'README.en.md'}.get(code,'docs/i18n/README.'+code+'.md'))
    guide=root/'docs/guides'/(code+'.md')
    for file in (readme,guide):
        body=file.read_text('utf-8')
        for token in ('Wi-Fi','mDNS','MSI','ZIP','AAudio','AEC3','HoshiLink.android.v1','Steam','VB-CABLE','Ko-fi','WinUI','USB','01-Register.cmd'):
            assert token in body,(file,token)
        for url in re.findall(r'\]\(([^)]+)\)',body):
            if '://' not in url:assert (file.parent/url.split('#')[0]).exists(),(file,url)
    assert readme.read_text('utf-8').count('README')>=15
    assert all(n+".png" in readme.read_text("utf-8") for n in ("wechat","alipay","kofi"))
print('PASS',len(catalogs)*len(t),'messages and 16 README/guide pairs')
