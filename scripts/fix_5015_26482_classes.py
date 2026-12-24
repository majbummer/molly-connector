"""Class audit of the MIL-DTL-5015 series I and MIL-DTL-26482 series 1 MS sheets (Dec 2026).
Hide rows whose class has no support on the MS sheet, QPL or base spec; add MS3110 class J (sheet and QPL-26482 list E, F, J, P).
Kept but flagged in the decoder: MS3101 C, MS3102 F, MS3108 F (no figure on the sheet, but QPL-50151 groups or 5015H name them).
python fix_5015_26482_classes.py [--apply]"""
import sqlite3, os, sys
here = os.path.dirname(os.path.abspath(__file__)); APPLY = "--apply" in sys.argv
db = sqlite3.connect(os.path.join(here, "..", "Data", "connectors.db")); db.row_factory = sqlite3.Row
HIDE = {
 ("MS3100","B"): "MS3100F has figures for classes A, C, E, F, K and R - no class B (split shell); not on QPL-50151",
 ("MS3102","B"): "MS3102E has figures for classes A, C, E, K and R - no class B (split shell); not on QPL-50151",
 ("MS3106","B"): "MS3106D has figures for classes A, E, F, K and R - no class B; not on QPL-50151",
 ("MS3106","C"): "MS3106D has figures for classes A, E, F, K and R - no class C (pressurized, a receptacle class); not on QPL-50151",
 ("MS3108","C"): "MS3108D has figures for classes A, B, E, K and R - no class C (pressurized, a receptacle class); not on QPL-50151",
 ("MS3112","P"): "MS3112H shows class E only (PIN example) and every QPL-26482 listing for MS3112 is class E",
 ("MS3122","P"): "MS3122F shows class E only (PIN example; note 2 says the rear is suitable for potting) and every QPL-26482 listing for MS3122 is class E",
 ("MS3127","P"): "MS3127L title and figures are class E only, and the QPL-26482 listing for MS3127 is class E",
}
cols = [c[1] for c in db.execute("PRAGMA table_info(connectors)")]
for (p, c), why in HIDE.items():
    n = db.execute("SELECT count(*) FROM connectors WHERE prefix=? AND class=?", (p, c)).fetchone()[0]; print(p, c, n)
    if APPLY and n:
        db.execute(f"INSERT INTO connectors_unverified ({','.join(cols)}, hidden_reason) SELECT {','.join(cols)}, ? FROM connectors WHERE prefix=? AND class=?", (why, p, c))
        db.execute("DELETE FROM connectors WHERE prefix=? AND class=?", (p, c))
# MS3110 class J from the MS3110 class E rows
src = [dict(r) for r in db.execute("SELECT * FROM connectors WHERE prefix='MS3110' AND class='E'")]
add = []
for r in src:
    r["part_number"] = "MS3110J" + r["part_number"][7:]; r["class"] = "J"
    r["notes"] = "Series 1 (125 C), class J: insert seal with gland seal for jacketed cable. Rule-built part number."
    r["verified_source"] = "Rule-built: MS3110F w/Amd 1 (classes E, F, J and P) and QPL-26482 (MS3110 E, F, J, P) + MIL-STD-1669A arrangement - confirm on QPL"
    add.append(r)
print("MS3110 J rows:", len(add), "existing:", db.execute("SELECT count(*) FROM connectors WHERE prefix='MS3110' AND class='J'").fetchone()[0])
if APPLY:
    db.execute("DELETE FROM connectors WHERE prefix='MS3110' AND class='J'")
    db.executemany(f"INSERT INTO connectors ({','.join(cols)}) VALUES ({','.join('?'*len(cols))})", [[r[c] for c in cols] for r in add])
    db.commit(); print("COMMITTED")
