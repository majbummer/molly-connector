"""Rebuild mating_connectors for the MIL-DTL-38999 series I/II and MIL-DTL-26482 MS sheets from each sheet's own
'Mating connectors' / 'Connector mating' list (current revisions downloaded from ASSIST, Dec 2026).
For each mate sheet the mate is the part in the database with the same shell, insert arrangement and polarizing position
and the opposite contact (pin <-> socket): the identical part number with P/S swapped when it exists, otherwise the
same class, then the same finish, then the first available (hermetic and box mount receptacles mate with any class
of plug). Sheets named on an MS sheet but not in the database are not listed.  python fix_ms_mates.py [--apply]"""
import sqlite3, os, sys, re
from collections import defaultdict
here = os.path.dirname(os.path.abspath(__file__)); APPLY = "--apply" in sys.argv
db = sqlite3.connect(os.path.join(here, "..", "Data", "connectors.db"))
s1r = ["MS27466", "MS27468", "MS27469", "MS27470", "MS27471", "MS27496", "MS27505", "MS27515", "MS27652", "MS27654", "MS27656", "MS27662"]
s1p = ["MS27467", "MS27653", "MS27661"]
s2r = ["MS27472", "MS27474", "MS27475", "MS27476", "MS27477", "MS27478", "MS27479", "MS27497", "MS27499", "MS27508", "MS27513"]
s2p = ["MS27473", "MS27480", "MS27484", "MS27500"]
MATES = {
 # 38999 series I: every receptacle sheet lists MS27467, MS27653, MS27661 (MS27505: MS27467 and MS27653)
 **{p: s1p for p in s1r}, "MS27505": ["MS27467", "MS27653"],
 "MS27467": [p for p in s1r if p not in ("MS27652", "MS27654", "MS27662")] + ["MS27652", "MS27654", "MS27662"],
 "MS27653": s1r, "MS27661": s1r,
 # 38999 series II
 **{p: s2p for p in s2r}, **{p: s2r for p in s2p},
 # 26482 series 1 (MS3111 and MS3121 are cable-connecting 'plugs' with keyways that mate with plugs)
 "MS3110": ["MS3111", "MS3116", "MS3121", "MS3126"], "MS3112": ["MS3111", "MS3116", "MS3121", "MS3126"],
 "MS3122": ["MS3111", "MS3116", "MS3121", "MS3126"], "MS3111": ["MS3116", "MS3126"], "MS3113": ["MS3111", "MS3116"],
 "MS3114": ["MS3116"], "MS3116": ["MS3110", "MS3111", "MS3112", "MS3113", "MS3114"],
 "MS3120": ["MS3121", "MS3126"], "MS3121": ["MS3126"], "MS3124": ["MS3121", "MS3126"], "MS3127": ["MS3121", "MS3126"], "MS3128": ["MS3126"],
 "MS3126": ["MS3120", "MS3121", "MS3122", "MS3124", "MS3127", "MS3128"],
 # 26482 series 2 (MS3440/42/43/49/77/79 each say they mate with MS3475 and MS3476)
 **{p: ["MS3475", "MS3476"] for p in ["MS3470", "MS3471", "MS3472", "MS3474", "MS3440", "MS3442", "MS3443", "MS3449", "MS3477", "MS3479"]},
 "MS3475": ["MS3470", "MS3471", "MS3472", "MS3474", "MS3449", "MS3477", "MS3479", "MS3440", "MS3442", "MS3443"],
 "MS3476": ["MS3470", "MS3471", "MS3472", "MS3474", "MS3477", "MS3479", "MS3440", "MS3442", "MS3443", "MS3449"],
}
r38 = re.compile(r'^(?P<cl>[A-Z])(?P<sh>\d{1,2})(?P<fi>[A-Z])(?P<ar>\d{1,3})(?P<st>[A-Z])(?P<pos>[A-D]?)$')
r26 = re.compile(r'^(?P<cl>[A-Z]{1,2})(?P<sh>\d{1,2})-(?P<ar>\d{1,3})(?P<st>[PS])(?P<pos>[WXYZ]?)(?P<fi>[A-Z]?)$')
r26h = re.compile(r'^(?P<cl>[HN])(?P<sh>\d{1,2})(?P<fi>[ABCDY])(?P<ar>\d{1,3})(?P<st>[PSC])(?P<pos>[WXYZ]?)$')
PIN = set("PXCHGR"); 
def parse(prefix, pn):
    rest = pn[len(prefix):]
    m = r38.match(rest) if prefix.startswith("MS27") else (r26h.match(rest) or r26.match(rest))
    if not m: return None
    d = m.groupdict(); d["g"] = "P" if d["st"] in PIN else "S"; return d
idx = defaultdict(list); info = {}
prefixes = set(MATES) | {x for v in MATES.values() for x in v}
for prefix in prefixes:
    for (pn,) in db.execute("SELECT part_number FROM connectors WHERE prefix=?", (prefix,)):
        d = parse(prefix, pn)
        if not d: continue
        info[pn] = d
        idx[(prefix, d["sh"].lstrip('0'), d["ar"].lstrip('0'), d["g"], d["pos"])].append(pn)
upd = []; stats = {}
for prefix, mates in MATES.items():
    for (pn, old) in db.execute("SELECT part_number, mating_connectors FROM connectors WHERE prefix=?", (prefix,)).fetchall():
        d = info.get(pn)
        if not d: continue
        want = "S" if d["g"] == "P" else "P"
        found = []
        for mp in mates:
            c = idx.get((mp, d["sh"].lstrip('0'), d["ar"].lstrip('0'), want, d["pos"]))
            if not c: continue
            CLP, FIP = ("TYEPGH", "FBCNDEA") if mp.startswith("MS27") else ("LWTKADEFPJHN", "CDAB")
            c = sorted(c, key=lambda x: (info[x]["cl"] != d["cl"], CLP.find(info[x]["cl"]) % 99 if info[x]["cl"] in CLP else 50,
                                         info[x].get("fi") != d.get("fi"), FIP.find(info[x].get("fi") or "") % 99 if (info[x].get("fi") or "") in FIP and info[x].get("fi") else 50,
                                         info[x]["st"] not in "PS", x))
            found.append(c[0])
        new = "; ".join(found) or None
        if new != old: upd.append((new, pn))
        stats.setdefault(prefix, [0, 0]); stats[prefix][0] += 1; stats[prefix][1] += bool(new)
for k, v in sorted(stats.items()): print(k, "rows", v[0], "with mates", v[1])
print("changed", len(upd))
if APPLY:
    db.executemany("UPDATE connectors SET mating_connectors=? WHERE part_number=?", upd); db.commit(); print("COMMITTED")
