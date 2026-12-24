"""Rebuild mating_connectors for the MIL-DTL-38999 series I/II and MIL-DTL-26482 MS sheets from each sheet's own
'Mating connectors' / 'Connector mating' list (current revisions downloaded from ASSIST, Dec 2026).
A mate is listed only when the matching part number exists in the database: same class, shell, finish/position and
arrangement, with the contact style swapped (P <-> S). Sheets named on an MS sheet but not in the database (e.g. MS27653,
MS27661, MS3449, MS3477) and cross-series 26482 mates (MS3111 with MS3475/MS3476, different classes) are not listed.
python fix_ms_mates.py [--apply]"""
import sqlite3, os, sys, re
here = os.path.dirname(os.path.abspath(__file__)); APPLY = "--apply" in sys.argv
db = sqlite3.connect(os.path.join(here, "..", "Data", "connectors.db"))
s2r = ["MS27472", "MS27474", "MS27497", "MS27499", "MS27508", "MS27513"]
s2p = ["MS27473", "MS27480", "MS27484", "MS27500"]
MATES = {
 # 38999 series I
 "MS27466": ["MS27467"], "MS27468": ["MS27467"], "MS27496": ["MS27467"], "MS27505": ["MS27467"], "MS27515": ["MS27467"], "MS27656": ["MS27467"],
 "MS27467": ["MS27466", "MS27468", "MS27496", "MS27505", "MS27515", "MS27656"],
 # 38999 series II
 **{p: s2p for p in s2r}, **{p: s2r for p in s2p},
 # 26482 series 1 (MS3111 and MS3121 are cable-connecting 'plugs' with keyways that mate with plugs)
 "MS3110": ["MS3111", "MS3116", "MS3121", "MS3126"], "MS3112": ["MS3111", "MS3116", "MS3121", "MS3126"],
 "MS3122": ["MS3111", "MS3116", "MS3121", "MS3126"], "MS3111": ["MS3116", "MS3126"], "MS3113": ["MS3111", "MS3116"],
 "MS3114": ["MS3116"], "MS3116": ["MS3110", "MS3111", "MS3112", "MS3113", "MS3114"],
 "MS3120": ["MS3121", "MS3126"], "MS3121": ["MS3126"], "MS3124": ["MS3121", "MS3126"], "MS3127": ["MS3121", "MS3126"], "MS3128": ["MS3126"],
 "MS3126": ["MS3120", "MS3121", "MS3122", "MS3124", "MS3127", "MS3128"],
 # 26482 series 2
 "MS3470": ["MS3475", "MS3476"], "MS3471": ["MS3475", "MS3476"], "MS3472": ["MS3475", "MS3476"], "MS3474": ["MS3475", "MS3476"],
 "MS3475": ["MS3470", "MS3471", "MS3472", "MS3474"], "MS3476": ["MS3470", "MS3471", "MS3472", "MS3474"],
}
SRC = "mates per the MS sheet's mating connector list"
allpn = set(r[0] for r in db.execute("SELECT part_number FROM connectors WHERE prefix IN (%s)" % ",".join("?" * len(MATES)), list(MATES)))
upd = []; changed = 0; stats = {}
for prefix, mates in MATES.items():
    for pn, old in db.execute("SELECT part_number, mating_connectors FROM connectors WHERE prefix=?", (prefix,)).fetchall():
        rest = pn[len(prefix):]
        m = re.match(r'^(.*\d)([PS])([A-Z]?)$', rest)
        if not m: continue
        swap = m.group(1) + ("S" if m.group(2) == "P" else "P") + m.group(3)
        found = []
        for mp in mates:
            if mp + swap in allpn: found.append(mp + swap); continue
            if prefix.startswith("MS27") and swap[0] in "ETP":  # 38999 box mount / class E-only sheets: mate across classes E, T, P
                for c in "ETP":
                    if mp + c + swap[1:] in allpn: found.append(mp + c + swap[1:]); break
        new = "; ".join(found) or None
        h = re.match(r'^H(\d{1,2})[ABCY](\d{1,3})([PS])([A-Z]?)$', rest)
        if new is None and h:  # hermetic (class H) receptacles mate with the class E plugs of the same arrangement
            alt = "E" + h.group(1) + "-" + h.group(2) + ("S" if h.group(3) == "P" else "P") + h.group(4)
            new = "; ".join(mp + alt for mp in mates if mp + alt in allpn) or None
        if new != old: changed += 1; upd.append((new, pn))
        stats.setdefault(prefix, [0, 0]); stats[prefix][0] += 1; stats[prefix][1] += bool(new)
for k, v in stats.items(): print(k, "rows", v[0], "with mates", v[1])
print("changed", changed)
if APPLY:
    db.executemany("UPDATE connectors SET mating_connectors=? WHERE part_number=?", upd); db.commit(); print("COMMITTED")
