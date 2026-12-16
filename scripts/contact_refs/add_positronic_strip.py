"""Strip lengths from Positronic Industries "Stripping Wire Insulation to Proper Length" / Strip Length Cross Reference
(Hook up Wire), revised 01/02/2012. Only the M39029 rows are used (positronic_strip_2012.json).
Rule: fill empty strip-length fields only; never overwrite an existing value (internal spec or TE). Where a value
already exists and differs, the Positronic value is added to the notes as a conflict."""
import sqlite3, os, json
here = os.path.dirname(os.path.abspath(__file__))
rows = json.load(open(os.path.join(here, "positronic_strip_2012.json")))
db = sqlite3.connect(os.path.join(here, "..", "..", "Data", "connectors.db"))
SRC = "Positronic Strip Length Cross Reference (Hook up Wire), rev. 01/02/2012, page {p} of 8"
filled, conflict, same, missing = [], [], [], []
for r in rows:
    cur = db.execute("select default_strip_length, notes from contacts where part_number = ?", (r["mil_pn"],)).fetchone()
    if cur is None:
        missing.append(r["mil_pn"]); continue
    nom, tol = r["nominal"], r["tol"]
    txt = f"Positronic: strip length {nom:.3f} ± {tol:.3f} in ({nom*25.4:.2f} ± {tol*25.4:.2f} mm). Source: {SRC.format(p=r['strip_page'])}."
    notes = cur[1] or ""
    if "Positronic: strip length" in notes:
        continue
    if cur[0] is None:
        db.execute("update contacts set default_strip_length=?, strip_length_min=?, strip_length_max=?, notes=? where part_number=?",
                   (nom, round(nom - tol, 3), round(nom + tol, 3), (notes + " " + txt).strip(), r["mil_pn"]))
        filled.append(r["mil_pn"])
    else:
        flag = "" if abs(cur[0] - nom) < 0.0005 else f" CONFLICT: value on file is {cur[0]:.3f} in - kept."
        db.execute("update contacts set notes=? where part_number=?", ((notes + " " + txt + flag).strip(), r["mil_pn"]))
        (same if not flag else conflict).append((r["mil_pn"], cur[0], nom))
db.commit()
print("filled:", filled); print("agree:", same); print("conflict (kept existing):", conflict); print("not in contacts table:", missing)
