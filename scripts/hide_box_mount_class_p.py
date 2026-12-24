"""Hide class P rows on MIL-DTL-38999 series I/II box mount sheets whose current MS sheet shows class E only.
MS27496H w/Amd 1, MS27499J w/Amd 2, MS27505G w/Amd 2: figure 1 titled 'Receptacle, class E'; PIN example class E.
MS27508H w/Amd 1, MS27513F w/Amd 2: no class other than E appears (PIN example class E).
Rows move to connectors_unverified with hidden_reason; nothing is deleted.  python hide_box_mount_class_p.py [--apply]"""
import sqlite3, os, sys
here = os.path.dirname(os.path.abspath(__file__)); APPLY = "--apply" in sys.argv
db = sqlite3.connect(os.path.join(here, "..", "Data", "connectors.db"))
REASON = {
 "MS27496": "MS27496H w/Amd 1 shows class E only (figure 1 'Receptacle, class E'; PIN example MS27496E15F18PA) - class P is not on the sheet",
 "MS27499": "MS27499J w/Amd 2 shows class E only (figure 1 'Receptacle, class E'; PIN example MS27499E24B61PA) - class P is not on the sheet",
 "MS27505": "MS27505G w/Amd 2 shows class E only (figure 1 'Receptacle, class E'; PIN example MS27505E15B18PA) - class P is not on the sheet",
 "MS27508": "MS27508H w/Amd 1 names no class other than E (PIN example MS27508E24F61PA) - class P is not on the sheet",
 "MS27513": "MS27513F w/Amd 2 names no class other than E (PIN example MS27513E24F61PA) - class P is not on the sheet",
}
cols = [c[1] for c in db.execute("PRAGMA table_info(connectors)")]
ucols = [c[1] for c in db.execute("PRAGMA table_info(connectors_unverified)")]
assert all(c in ucols for c in cols) and "hidden_reason" in ucols, "column mismatch"
for p, why in REASON.items():
    n = db.execute("SELECT count(*) FROM connectors WHERE prefix=? AND class='P'", (p,)).fetchone()[0]
    print(p, n, "class P rows")
    if APPLY and n:
        db.execute(f"INSERT INTO connectors_unverified ({','.join(cols)}, hidden_reason) SELECT {','.join(cols)}, ? FROM connectors WHERE prefix=? AND class='P'", (why, p))
        db.execute("DELETE FROM connectors WHERE prefix=? AND class='P'", (p,))
if APPLY: db.commit(); print("COMMITTED")
