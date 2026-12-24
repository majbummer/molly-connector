"""MS27480 (MIL-DTL-38999 series II straight plug, crimp, bayonet) rows.
MS27480H w/Amendment 1 (10 Sep 2024): classes E and T (figure 1 'Plug, classes E and T'), shells 8-24, PIN MS27480 T 24 C 61 P A,
inserts per MIL-STD-1560; inactive for new design after 27 Jun 2012 (use MS27473).
Rows are cloned from the existing MS27473 class E and T rows (same series II plug shells, finishes, arrangements, contacts)
with the MS27480 sheet details substituted.  python gen_ms27480.py [--apply]"""
import sqlite3, os, sys
here = os.path.dirname(os.path.abspath(__file__)); APPLY = "--apply" in sys.argv
db = sqlite3.connect(os.path.join(here, "..", "Data", "connectors.db")); db.row_factory = sqlite3.Row
src = [dict(r) for r in db.execute("SELECT * FROM connectors WHERE prefix='MS27473' AND class IN ('E','T')")]
rows = []
for r in src:
    r["part_number"] = "MS27480" + r["part_number"][7:]; r["prefix"] = "MS27480"
    r["shell_style"] = "Straight Plug, Crimp"
    r["notes"] = (r["notes"] or "") + " MS27480H: inactive for new design after 27 June 2012 - use MS27473. Classes E and T only."
    r["verified_source"] = "Rule-built: MS27480H w/Amd 1 PIN (classes E and T, shells 8-24) + MIL-STD-1560C arrangement; finish and contact combinations as the MS27473 rows - confirm on QPL"
    rows.append(r)
print(len(rows), "rows; sample", rows[0]["part_number"] if rows else None, "| existing", db.execute("SELECT count(*) FROM connectors WHERE prefix='MS27480'").fetchone()[0])
if APPLY and rows:
    cols = list(rows[0].keys())
    db.execute("DELETE FROM connectors WHERE prefix='MS27480'")
    db.executemany(f"INSERT INTO connectors ({','.join(cols)}) VALUES ({','.join('?'*len(cols))})", [[r[c] for c in cols] for r in rows])
    db.commit(); print("COMMITTED")
