"""Load DLA QPL Supplemental Information Sheets for MIL-DTL-26482 (29 Oct 2026) and MIL-DTL-83723 (13 Oct 2026) into qpl_sis.
Parsed from QPDSIS_26482.pdf / QPDSIS_83723.pdf with parse_qpdsis.py. Per both sheets, connectors are qualified to any
combination of the listed class(es), shell and insert arrangement, and for all alternate insert positions / polarizations."""
import sqlite3, os, json, re
here = os.path.dirname(os.path.abspath(__file__))
SRC = {"26482": ("qpl_26482_sis_2026-10-29.json", "DLA QPL-26482 Supplemental Information Sheet, 29 Oct 2026"),
       "83723": ("qpl_83723_sis_2026-10-13.json", "DLA QPL-83723 Supplemental Information Sheet, 13 Oct 2026")}
def clean(s): return re.sub(r"\s*\d+-\s*or Electronic QPL-\d+", "", s or "").strip()
db = sqlite3.connect(os.path.join(here, "..", "Data", "connectors.db"))
db.execute("drop table if exists qpl_sis")
db.execute("""create table qpl_sis (id integer primary key, qpl text, gov_sheet text, supplier text, mfr_designation text, classes text,
              styles text, coupling text, shells_json text, test_ref text, note text, page integer, source text)""")
n = 0
for qpl, (fn, src) in SRC.items():
    for b in json.load(open(os.path.join(here, fn), encoding="utf-8")):
        gov = re.sub(r"\s*\(.*", "", b.get("Government Designation", "")).strip()
        shells = {k.lstrip("0") or "0": [t.strip() for t in re.split(r"[,;]", v) if t.strip()] for k, v in b["shells"].items() if v and b.get("shell_field") != "Component Design"}
        note = clean(b.get("Note", ""))
        supplier = b["supplier"].strip() or "(supplier name blank on the QPL)"
        db.execute("insert into qpl_sis (qpl, gov_sheet, supplier, mfr_designation, classes, styles, coupling, shells_json, test_ref, note, page, source) values (?,?,?,?,?,?,?,?,?,?,?,?)",
                   (qpl, gov, supplier, (b.get("Manufacturer Designation") or "").strip(), (b.get("Class") or "").strip(), (b.get("Contact Style") or "").strip(),
                    (b.get("Coupling") or "").strip(), json.dumps(shells), clean(b.get("Test or Qualification Reference", "")), note, b["page"], src))
        n += 1
db.execute("create index ix_qpl_sis on qpl_sis(gov_sheet)")
db.commit(); print("qpl_sis rows:", n)
