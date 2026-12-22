"""Load the DLA QPL-38999 Supplemental Information Sheet (29 Oct 2026) into table qpl_listings.
Source data: scripts/qpl_38999_sis_2026-10-29.json, parsed from QPDSIS_38999.pdf (360 supplier listings).
Each listing: government designation (MS sheet or D38999 slash sheet), supplier, manufacturer designation,
qualified classes / finishes / contact styles, and the insert arrangements qualified per shell.
Markers kept as printed: * inactive for new design, ** inactive for new design for Air Force, # except class P.
Known typo in the source: Amphenol MS27472 shell 20 prints "1635, 3941" (commas missing) -> 16, 35, 39, 41."""
import sqlite3, os, json, re
here = os.path.dirname(os.path.abspath(__file__))
q = json.load(open(os.path.join(here, "qpl_38999_sis_2026-10-29.json")))
db = sqlite3.connect(os.path.join(here, "..", "Data", "connectors.db"))
db.execute("drop table if exists qpl_listings")
db.execute("""create table qpl_listings (id integer primary key, gov_sheet text, supplier text, mfr_designation text,
              classes text, finishes text, styles text, inserts_json text, test_ref text, note text, page integer)""")
n = 0
for e in q:
    g = re.sub(r"\s*\(.*", "", e.get("Government Designation", "")).strip()
    ins = {}
    for sh, v in e["inserts"].items():
        v = v.replace("1635, 3941", "16, 35, 39, 41")
        ins[sh] = [t.strip() for t in re.split(r"[,;]", v) if t.strip()]
    db.execute("insert into qpl_listings (gov_sheet, supplier, mfr_designation, classes, finishes, styles, inserts_json, test_ref, note, page) values (?,?,?,?,?,?,?,?,?,?)",
               (g, e["supplier"].strip(), (e.get("Manufacturer Designation") or "").strip(), (e.get("Class") or "").strip(),
                (e.get("Finish") or "").strip(), (e.get("Style") or "").strip(), json.dumps(ins),
                (e.get("Test or Qualification Reference") or "").strip(), (e.get("Note") or "").strip(), e["page"]))
    n += 1
db.execute("create index ix_qpl_sheet on qpl_listings(gov_sheet)")
db.commit(); print("qpl_listings rows:", n)
