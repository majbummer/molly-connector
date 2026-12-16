"""MIL-STD-1651B w/Chg 2 shows insert arrangements "10-2 and 10S-2" on one figure (not applicable to MIL-DTL-22992 or
SAE-AS95234). Our transcription kept 10-2 only, so MIL-DTL-5015 rows with 10S-2 were hidden as "arrangement not in
MIL-STD-1651B". This adds 10S-2 (same contacts as 10-2) and restores those rows if they pass the class / sheet rule."""
import sqlite3, os, json, re
here = os.path.dirname(os.path.abspath(__file__))
p = os.path.join(here, "mil-std-1651b-arrangements.json"); d = json.load(open(p))
if "10S-2" not in d["active"]:
    d["active"]["10S-2"] = d["active"]["10-2"]
    d["details"]["10S-2"] = d["details"]["10-2"]
    json.dump(d, open(p, "w"), indent=1); print("json: 10S-2 added")
db = sqlite3.connect(os.path.join(here, "..", "Data", "connectors.db"))
cols = [r[1] for r in db.execute("pragma table_info(connectors)")]; q = ",".join('"' + c + '"' for c in cols)
rx = re.compile(r"^MS(3[14]\d\d)(DJ|[A-Z])([ST])?10S-2([PSCDEAB])([WXYZ])?$")
rows = db.execute("select part_number from connectors_unverified where spec='MIL-DTL-5015' and hidden_reason like 'arrangement not in MIL-STD-1651B%' and part_number like '%10S-2%'").fetchall()
ok = []
for (pn,) in rows:
    m = rx.match(pn)
    if not m: continue
    solder = m.group(1).startswith("310"); cls = m.group(2)
    if (solder and cls in ("L", "U", "W", "DJ")) or (not solder and cls in "ABCEFP"): continue
    ok.append(pn)
for pn in ok:
    db.execute(f"insert or ignore into connectors ({q}) select {q} from connectors_unverified where part_number = ?", (pn,))
    db.execute("update connectors set verified_source = coalesce(verified_source,'') || '; arrangement 10S-2 confirmed in MIL-STD-1651B w/Chg 2 (figure 10-2 and 10S-2)' where part_number = ?", (pn,))
    db.execute("delete from connectors_unverified where part_number = ?", (pn,))
db.commit(); print("hidden 10S-2 rows:", len(rows), "| restored:", len(ok), ok[:6])
