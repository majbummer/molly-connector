"""
Align MIL-DTL-26482 Series 2 rows with the current MS sheet titles on ASSIST (checked 23 Dec 2026):
  MS3470E, MS3471E, MS3472E, MS3474J, MS3475G, MS3476G: "Classes A, D, L, T, W and K".
1. MS3475 class A was left out (our generator followed the 2009 Supplement 1A, "MS3475 classes L and W"); MS3475G now lists A,
   and the QPL-26482 SIS lists a class A source. Build MS3475 class A from the MS3475 class L rows (same arrangements and positions).
2. Class D rows: the MS sheets list class D, but MIL-DTL-26482H and J table I do not define a class D. Keep the rows, cite the MS
   sheet, and say so.                     python fix_26482_ms_sheets.py [--apply]
"""
import sqlite3, os, sys
here = os.path.dirname(os.path.abspath(__file__)); APPLY = "--apply" in sys.argv
db = sqlite3.connect(os.path.join(here, "..", "Data", "connectors.db")); db.row_factory = sqlite3.Row
cols = [c[1] for c in db.execute("pragma table_info(connectors)")]
a_ref = db.execute("select shell_material, shell_plating from connectors where part_number like 'MS3476A%' limit 1").fetchone()
print("class A material from MS3476A rows:", tuple(a_ref) if a_ref else None)
src = [dict(r) for r in db.execute("select * from connectors where part_number like 'MS3475L%'")]
have = {p for (p,) in db.execute("select part_number from connectors where part_number like 'MS3475A%'")}
new = []
for r in src:
    r = dict(r); r["part_number"] = "MS3475A" + r["part_number"][7:]
    if r["part_number"] in have: continue
    r["class"] = "A"
    if a_ref: r["shell_material"], r["shell_plating"] = a_ref["shell_material"], a_ref["shell_plating"]
    r["verified_source"] = "Rule-built: MS3475G title (classes A, D, L, T, W and K) + MIL-DTL-26482J Series 2 PIN + MIL-STD-1669A arrangement - confirm on MS sheet or QPL"
    if "id" in r: r.pop("id")
    new.append(r)
print("MS3475 class A rows to add:", len(new), new[0]["part_number"] if new else None)
nD = db.execute("select count(*) from connectors where spec='MIL-DTL-26482' and class='D'").fetchone()[0]
print("class D rows to re-cite:", nD)
if APPLY:
    if new:
        k = [c for c in new[0].keys() if c in cols]
        db.executemany(f"insert into connectors ({','.join(chr(34)+c+chr(34) for c in k)}) values ({','.join('?'*len(k))})", [tuple(r[c] for c in k) for r in new])
    db.execute("""update connectors set verified_source = 'Rule-built: MS sheet title (MS3470E, MS3471E, MS3472E, MS3474J, MS3475G, MS3476G: classes A, D, L, T, W and K) + MIL-STD-1669A arrangement - class D is not defined in MIL-DTL-26482H or J table I; confirm on MS sheet or QPL'
                  where spec='MIL-DTL-26482' and class='D'""")
    db.commit(); print("COMMITTED")
