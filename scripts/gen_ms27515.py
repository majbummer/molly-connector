"""MS27515 (MIL-DTL-38999 series I wall mount receptacle, back panel, class E) rows.
MS27515C w/Amendment 2 (27 Jun 2025): class E only, shells 9-25, PIN MS27515 E 15 A 18 P A, inserts per MIL-STD-1560,
mates with MS27467, MS27653 and MS27661; inactive for new design after 7 Jul 1971 (use MS27656).
Rows are cloned from the existing MS27505 class E rows (same series I class E shell, finish, arrangement and contact
combinations), with the MS27515 sheet details substituted.  python gen_ms27515.py [--apply]"""
import sqlite3, os, sys
here = os.path.dirname(os.path.abspath(__file__)); APPLY = "--apply" in sys.argv
db = sqlite3.connect(os.path.join(here, "..", "Data", "connectors.db")); db.row_factory = sqlite3.Row
src = [dict(r) for r in db.execute("SELECT * FROM connectors WHERE prefix='MS27505' AND class='E'")]
rows = []
for r in src:
    r["part_number"] = "MS27515" + r["part_number"][7:]
    r["prefix"] = "MS27515"
    r["shell_style"] = "Wall Mount Receptacle, Back Panel Mount"
    r["mounting_type"] = "Panel Wall"
    r["notes"] = (r["notes"] or "").replace("Class E: environment resisting, box mount, no accessory thread.", "Class E: environment resisting (MS27515C shows class E only).") + \
        " MS27515C: inactive for new design after 7 July 1971 - use MS27656. Mates with MS27467, MS27653 and MS27661."
    r["verified_source"] = "Rule-built: MS27515C w/Amd 2 PIN (class E, shells 9-25) + MIL-STD-1560C arrangement; finish and contact combinations as the MS27505 class E rows - confirm on QPL"
    rows.append(r)
print(len(src), "MS27505 class E rows ->", len(rows), "MS27515 rows; sample", rows[0]["part_number"] if rows else None)
have = db.execute("SELECT count(*) FROM connectors WHERE prefix='MS27515'").fetchone()[0]; print("existing MS27515:", have)
if APPLY and rows:
    cols = list(rows[0].keys())
    db.execute("DELETE FROM connectors WHERE prefix='MS27515'")
    db.executemany(f"INSERT INTO connectors ({','.join(cols)}) VALUES ({','.join('?'*len(cols))})", [[r[c] for c in cols] for r in rows])
    db.commit(); print("COMMITTED")
