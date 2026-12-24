"""Rebuild mating_connectors for the MIL-DTL-5015 MS sheets (series I solder, series II front release, series III rear release).
MIL-DTL-5015H w/Amd 1 3.5.1: "Connectors shall be intermateable", across front/rear release and crimp/solder; the MS3400-3409 and
MS3450-3459 sheets repeat it in their notes ("crimp contact, front and rear release connectors and solder contact connectors are
intermateable"). So every receptacle sheet lists every plug sheet (6.1 a-g) that has the same shell size, insert arrangement and
insert position with the opposite contact. One representative per mate sheet: same class, then same shell material (stainless 'S'
classes), then class order below. Class DJ shell codes are converted back per 5015H 6.6.3 (10->10S, 11->10SL, 13->12S, 15->14S, 17->16S).
Also: normalizes insert_arrangement rows stored as '<shell>-<arr>' to the bare arrangement, and DJ shell code 10 to 10S.
python fix_5015_mates.py [--apply]"""
import sqlite3, os, sys, re
from collections import defaultdict, Counter
here = os.path.dirname(os.path.abspath(__file__)); APPLY = "--apply" in sys.argv
db = sqlite3.connect(os.path.join(here, "..", "Data", "connectors.db"))
REC = ["MS3100", "MS3101", "MS3102", "MS3400", "MS3401", "MS3402", "MS3404", "MS3450", "MS3451", "MS3452", "MS3454"]
PLG = ["MS3106", "MS3107", "MS3108", "MS3406", "MS3408", "MS3409", "MS3456", "MS3459"]
DJ = {"10": "10S", "11": "10SL", "13": "12S", "15": "14S", "17": "16S"}
CLP = ["W", "D", "L", "U", "K", "KT", "KS", "WS", "DS", "LS", "US", "DJ", "DJS", "E", "F", "R", "A", "B", "C"]
rdj = re.compile(r'^(DJS?)(\d{1,2})([A-Z])(\d{1,3})([PS])([WXYZ]?)$')
rstd = re.compile(r'^([A-Z]+)(\d{1,2}(?:SL|S)?)-(\d{1,3})([PS])([WXYZ]?)$')
info = {}; idx = defaultdict(list); bad = Counter()
rows = db.execute("SELECT part_number, prefix, mating_connectors, insert_arrangement, shell_size_numeric, class FROM connectors WHERE prefix IN (%s)" % ",".join("?" * len(REC + PLG)), REC + PLG).fetchall()
fix_arr = []; fix_sh = []
for pn, pre, old, arr0, sh0, cl0 in rows:
    rest = pn[len(pre):]
    m = rdj.match(rest)
    if m: cl, code, _, arr, g, pos = m.groups(); sh = DJ.get(code, code)
    else:
        m = rstd.match(rest)
        if not m: bad[pre] += 1; continue
        cl, sh, arr, g, pos = m.groups()
    info[pn] = dict(pre=pre, cl=cl, sh=sh, arr=arr, g=g, pos=pos, old=old)
    idx[(pre, sh, arr, g, pos)].append(pn)
    if arr0 and "-" in arr0 and arr0.split("-")[-1] == arr: fix_arr.append((arr, pn))
    if m.re is rdj and sh0 != sh: fix_sh.append((sh, pn))
print("unparsed", dict(bad), "| arrangement fixes", len(fix_arr), "| DJ shell fixes", len(fix_sh), Counter(s for s, _ in fix_sh))
def pick(c, d):
    st = d["cl"].endswith("S")
    return sorted(c, key=lambda x: (info[x]["cl"] != d["cl"], info[x]["cl"].endswith("S") != st,
                                    CLP.index(info[x]["cl"]) if info[x]["cl"] in CLP else 99, x))[0]
upd = []; stats = defaultdict(lambda: [0, 0, 0]); none = Counter()
for pn, d in info.items():
    mates = PLG if d["pre"] in REC else REC
    want = "S" if d["g"] == "P" else "P"
    found = [pick(c, d) for mp in mates if (c := idx.get((mp, d["sh"], d["arr"], want, d["pos"])))]
    new = "; ".join(found) or None
    s = stats[d["pre"]]; s[0] += 1; s[1] += bool(new); s[2] += len(found)
    if not new: none[(d["pre"], d["sh"], d["arr"])] += 1
    if new != d["old"]: upd.append((new, pn))
for k in REC + PLG: v = stats[k]; print(f"{k} rows {v[0]} with mates {v[1]} avg mate sheets {v[2] / max(v[0], 1):.1f}")
print("changed", len(upd)); print("no mate (prefix, shell, arr) sample:", list(none.items())[:15], "total", sum(none.values()))
for t in ["MS3100A18-1P", "MS3102E14S-2SW", "MS3107A22-17SX", "MS3400DJ13A4P", "MS3459K22-4SZ", "MS3456W22-2SW", "MS3409DJ32D10SY", "MS3106A16-10S"]:
    if t in info: print(t, "->", next((n for n, p in upd if p == t), info[t]["old"]))
if APPLY:
    db.executemany("UPDATE connectors SET mating_connectors=? WHERE part_number=?", upd)
    db.executemany("UPDATE connectors SET insert_arrangement=? WHERE part_number=?", fix_arr)
    db.executemany("UPDATE connectors SET shell_size_numeric=? WHERE part_number=?", fix_sh)
    db.commit(); print("COMMITTED")
