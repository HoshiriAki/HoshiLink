"""Reproduce the exact upstream notices for both packages from hash-locked files."""
from pathlib import Path
import hashlib,json,re

def voice_notices(model,folder):
    lock=json.loads((Path(__file__).resolve().parents[1]/"contracts/rnnoise.json").read_text())
    sections=["Xiph RNNoise 0.1", "https://github.com/xiph/rnnoise/tree/"+lock["commit"],
              "Source and embedded model inputs. Original notices follow by file."]
    headers={}
    for name,digest in lock["files"].items():
        raw=(model/name).read_bytes()
        if hashlib.sha256(raw).hexdigest()!=digest:
            raise ValueError("Unverified RNNoise input: "+name)
        text=raw.decode("utf-8")
        sections.append(digest+"  "+name)
        if name=="COPYING":
            (folder/"RNNoise.txt").write_bytes(raw)
            continue
        start=re.match(r"(?:\s*/\*.*?\*/)+",text,re.S)
        header=start.group().strip() if start else ""
        if "copyright" in text.lower():
            if "Redistribution" not in header or "DAMAGE" not in header:
                raise ValueError("Review changed license header: "+name)
            headers.setdefault(header,[]).append(name)
    for header,names in headers.items():
        sections.extend(["",", ".join(names),header])
    data="\n".join(sections)+"\n"
    for credit in ("Octasic","CSIRO","Borgerding","Jean-Marc Valin","Mozilla","Xiph.Org"):
        if credit not in data:raise ValueError(credit)
    (folder/"RNNoise-Files.txt").write_bytes(data.encode())
    print("PASS RNNoise verified inputs",len(lock["files"]),"file notices",sum(map(len,headers.values())))
