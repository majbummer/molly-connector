"""QPL SAE-AS50151 (MIL-DTL-5015) qualified sources, from DLA's Supplemental Information Sheet QPL-50151-29 (6 March 2025).
Each row is one manufacturer matrix: the MS sheets, classes and insert arrangements listed together. Per the QPL, every listed
base part number is qualified for all contact styles and alternate insert positions."""
import sqlite3, os, json
here = os.path.dirname(os.path.abspath(__file__))
rows = json.load(open(os.path.join(here, "qpl_50151_29.json"), encoding="utf-8"))
db = sqlite3.connect(os.path.join(here, "..", "Data", "connectors.db"))
db.execute("drop table if exists qpl_50151")
db.execute("create table qpl_50151 (id integer primary key, supplier text, test_refs text, sheets_json text, classes_json text, inserts_json text, mfr_json text, notes_json text, page integer)")
for r in rows:
    db.execute("insert into qpl_50151 (supplier, test_refs, sheets_json, classes_json, inserts_json, mfr_json, notes_json, page) values (?,?,?,?,?,?,?,?)",
               (r["supplier"], ", ".join(r["test_refs"]), json.dumps(r["sheets"]), json.dumps(r["classes"]), json.dumps(r["inserts"]),
                json.dumps(r["mfr"]), json.dumps(r["notes"]), r["page"]))
db.commit(); print("qpl_50151:", len(rows))
