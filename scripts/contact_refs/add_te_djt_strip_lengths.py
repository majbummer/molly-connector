"""Strip lengths, wire sealing range and wire hole fillers for the M39029/56 and /58 contacts, as printed in the
TE DEUTSCH DJT Series MIL-DTL-38999 Series I catalog (contact tables p.53 and the Wire Stripping instructions).
Fills default_strip_length only where it is EMPTY - strip lengths from Matt's internal contact specs are never overwritten.
Sealing range and filler are added to the notes. Re-runnable (notes are only appended once)."""
import sqlite3, os
here = os.path.dirname(os.path.abspath(__file__))
SRC = "TE DEUTSCH DJT Series MIL-DTL-38999 Series I catalog, contact tables p.53"
# pn: (strip in, strip mm, seal min in, seal max in, filler, filler color)
T = {
    "M39029/58-360": (0.125, 3.18, 0.030, 0.054, "MS27488-22-2", "black"),
    "M39029/58-363": (0.188, 4.77, 0.040, 0.083, "MS27488-20-2", "red"),
    "M39029/58-364": (0.188, 4.77, 0.065, 0.109, "MS27488-16-2", "blue"),
    "M39029/58-365": (0.188, 4.77, 0.097, 0.142, "MS27488-12-2", "yellow"),
    "M39029/56-348": (0.125, 3.18, 0.030, 0.054, "MS27488-22-2", "black"),
    "M39029/56-351": (0.188, 4.77, 0.040, 0.083, "MS27488-20-2", "red"),
    "M39029/56-352": (0.188, 4.77, 0.065, 0.109, "MS27488-16-2", "blue"),
    "M39029/56-353": (0.188, 4.77, 0.097, 0.142, "MS27488-12-2", "yellow"),
}
db = sqlite3.connect(os.path.join(here, "..", "..", "Data", "connectors.db"))
filled, kept = [], []
for pn, (s_in, s_mm, lo, hi, plug, color) in T.items():
    row = db.execute("select default_strip_length, notes from contacts where part_number = ?", (pn,)).fetchone()
    if row is None: continue
    cur, notes = row
    tag = f"TE DJT catalog: strip length {s_in:.3f} in ({s_mm} mm)"
    if tag in (notes or ""): continue
    extra = (f" {tag}; wire insulation sealing range {lo:.3f}-{hi:.3f} in; wire hole filler {plug} ({color}). Source: {SRC}.")
    if cur is None:
        db.execute("update contacts set default_strip_length = ?, notes = replace(coalesce(notes,''), 'Strip length not in the sources on file - use the approved work instruction.', '') || ? where part_number = ?",
                   (s_in, extra, pn)); filled.append(pn)
    else:
        extra += f" Note: your internal spec on file says {cur} in nominal - kept; TE prints {s_in:.3f} in."
        db.execute("update contacts set notes = coalesce(notes,'') || ? where part_number = ?", (extra, pn)); kept.append((pn, cur, s_in))
db.commit()
print("filled:", filled); print("kept internal value (differs or matches):", kept)
