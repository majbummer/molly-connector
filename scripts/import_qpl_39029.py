"""Load QPL-39029-41 (SAE AS39029 contacts, 15 May 2024) into qpl_39029_pns (one row per manufacturer part number)
and qpl_39029_noqs (slash sheets the QPL lists with NO QUALIFIED SOURCE). Parsed by parse_qpl_39029.py.
Two QPL lines put a Glenair number under the wrong dash; both the Glenair part number suffix and Glenair's catalog
give the other dash, so they are filed there with a note."""
import sqlite3, os, json, re
here = os.path.dirname(os.path.abspath(__file__))
d = json.load(open(os.path.join(here, "qpl_39029_41.json"), encoding="utf-8"))
FIX = {("M39029/56-327", "850-001-10-527"): ("M39029/56-527", "QPL-39029-41 prints this Glenair number under -327; its suffix and Glenair's catalog give M39029/56-527."),
       ("M39029/77-427", "852-009-16-431"): ("M39029/77-431", "QPL-39029-41 prints this Glenair number under -427; its suffix and Glenair's catalog give M39029/77-431.")}
db = sqlite3.connect(os.path.join(here, "..", "Data", "connectors.db"))
db.execute("drop table if exists qpl_39029_pns"); db.execute("drop table if exists qpl_39029_noqs")
db.execute("create table qpl_39029_pns (id integer primary key, mil_pn text, supplier text, maker_pn text, maker_key text, test_ref text, note text, page integer)")
db.execute("create table qpl_39029_noqs (sheet integer primary key)")
n = 0
for r in d["rows"]:
    for p in r["mfr_pns"]:
        mil, note = FIX.get((r["mil"], p), (r["mil"], None))
        if " " in p and not note: note = "Printed with a space on the QPL."
        db.execute("insert into qpl_39029_pns (mil_pn, supplier, maker_pn, maker_key, test_ref, note, page) values (?,?,?,?,?,?,?)",
                   (mil, r["supplier"], p, re.sub(r"[^A-Z0-9]", "", p.upper()), r["test_ref"], note, r["page"])); n += 1
for s in d["no_qualified_source"]: db.execute("insert into qpl_39029_noqs values (?)", (s,))
db.execute("create index ix_q39029_mil on qpl_39029_pns(mil_pn)"); db.execute("create index ix_q39029_key on qpl_39029_pns(maker_key)")
db.commit(); print("qpl_39029_pns:", n, "no-QS sheets:", len(d["no_qualified_source"]))
