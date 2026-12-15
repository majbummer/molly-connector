"""Parse MIL-DTL-24308 slash-sheet Table I into dash-number records (JSON)."""
import re, glob, json, sys
SRC = sys.argv[1]; OUT = sys.argv[2]
sheets = {}
for f in glob.glob(SRC + "/*.txt"):
    t = open(f).read()
    m = re.search(r"MIL-DTL-24308/(\d+)([A-Z])\b", t)
    if m: sheets[int(m.group(1))] = (m.group(2), t)

PN = r"M24308/\d+-\d+"
rec = []; probs = []
for sh, (rev, t) in sorted(sheets.items()):
    inT = False; last_kind = None
    for ln in t.splitlines():
        if "TABLE I." in ln: inT = True
        if re.search(r"TABLE II\.|^\s*PIN: Consists|^\s*\d/ These connectors", ln): inT = False
        if not inT: continue
        s = ln.strip()
        if not s.startswith(f"M24308/{sh}-"): 
            if re.search(r"Contacts not", s): last_kind = "nc"
            continue
        toks = re.split(r"\s{2,}|\s(?=M24308/)", s)
        toks = [x.strip() for x in toks if x.strip()]
        if sh == 23:
            m = re.match(rf"({PN})\s+({PN})\s+({PN})\s+({PN})\s+(\d)\s+(1 and \d)\s+(A-\d-\d)\s+Size (\d+)\s+(Straight|Rt Angle)", s)
            if not m: probs.append((sh, s)); continue
            rec.append(dict(sheet=sh, rev=rev, pins={"G": m[1], "M": m[2], "N": m[3], "D": m[4]}, shell=int(m[5]),
                            config=m[6], arr=m[7], csize=m[8], tail=m[9], kind="pcb")); continue
        s = re.sub(r"(M24308/\d+-\d+)\s+\d/", r"\1", s)          # drop footnote markers after a PIN
        m = re.match(rf"({PN})\s+({PN})\s*(.*)$", s)
        if not m: probs.append((sh, s)); continue
        a, b, rest = m[1], m[2], m[3]
        marked = re.findall(PN, rest)
        if re.match(r"Connector\s+kit:", rest) or (rest and not re.match(r"\d\s", rest) and len(marked) >= 2 and rest.startswith("M24308")):
            # base connector = the "PIN marked on connector" column (authoritative; the kit text has a typo on /8-10)
            rec.append(dict(sheet=sh, rev=rev, a=a, b=b, kind="kit", base=marked[-2], kit_text_base=(marked[0] if len(marked) > 2 else None))); continue
        mm = re.match(r"(\d)\s+([A-D])\s+(A-?\d-\d)\s*(.*)$", rest)
        if not mm: probs.append((sh, s)); continue
        arr = mm[3] if mm[3].startswith("A-") else "A-" + mm[3][1:]
        tail = mm[4].split()
        contact = tail[0] if tail else ""
        if contact in ("included", '"', "“", "”") or (contact == "" and last_kind == "nc"):
            kind, contact = "nc", None
        else:
            kind = "std"
        rec.append(dict(sheet=sh, rev=rev, a=a, b=b, shell=int(mm[1]), detail=mm[2], arr=arr, contact=contact, kind=kind))
json.dump(rec, open(OUT, "w"), indent=0)
from collections import Counter
print(Counter((r["sheet"], r["kind"]) for r in rec))
print("problems:", len(probs)); [print("  ", p) for p in probs[:30]]
