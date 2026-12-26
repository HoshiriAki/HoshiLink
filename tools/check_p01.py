"""Offline P01 evidence check. Reads source archives extracted into separate directories."""
import hashlib
import json
import sys
from pathlib import Path

root = Path(sys.argv[1])
lock = json.loads((Path(__file__).resolve().parents[1]/'docs/p01.lock.json').read_text('utf8'))
bad = []
for item in lock['inputs']:
    files = item['files']
    for path, expected in files.items():
        src = root/item['directory']/path
        if not src.is_file() or hashlib.sha256(src.read_bytes()).hexdigest() != expected:
            bad.append(str(src))
    print(item['directory'], len(files), 'pinned files checked')
if bad:
    raise SystemExit('Missing or changed files\n'+'\n'.join(bad))
print('P01 file hashes match. No driver, runtime or licensing approval implied.')
