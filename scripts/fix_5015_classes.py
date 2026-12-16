"""Hide MIL-DTL-5015 rows whose class cannot apply to the sheet's contact type.
MIL-DTL-5015H 1.2.1 names each class by contact type:
  solder only:  A (solid shell), B (split shell), C (pressurized), E (environment resistant), F (with clamp), P (potted)
  crimp only:   L, U (fluid resistant), W (general purpose), DJ (high impact with backshell)
  both:         D, H, K, R
MS3100-MS3108 are series I solder sheets; MS3400-MS3409 and MS3450-MS3459 are crimp sheets (front / rear release).
Rows are moved to connectors_unverified with a hidden_reason (nothing deleted). Re-runnable."""
import sqlite3, os, re
db = sqlite3.connect(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Data", "connectors.db"))
SOLDER_ONLY, CRIMP_ONLY = set("ABCEFP"), {"L", "U", "W", "DJ"}
rx = re.compile(r"^MS(3[14]\d\d)(DJ|[A-Z])")
cols = [r[1] for r in db.execute("pragma table_info(connectors)")]
ucols = {r[1] for r in db.execute("pragma table_info(connectors_unverified)")}
assert set(cols) <= ucols and "hidden_reason" in ucols
bad = []
for (pn,) in db.execute("select part_number from connectors where part_number like 'MS310%' or part_number like 'MS340%' or part_number like 'MS345%'"):
    m = rx.match(pn)
    if not m: continue
    solder_sheet = m.group(1).startswith("310"); cls = m.group(2)
    if solder_sheet and cls in CRIMP_ONLY:
        bad.append((pn, f"MIL-DTL-5015H 1.2.1: class {cls} is a crimp-contact class; MS{m.group(1)} is a solder (series I) sheet"))
    elif not solder_sheet and cls in SOLDER_ONLY:
        bad.append((pn, f"MIL-DTL-5015H 1.2.1: class {cls} is a solder-contact class; MS{m.group(1)} is a crimp sheet"))
q = ",".join('"' + c + '"' for c in cols)
for pn, why in bad:
    db.execute(f"insert or replace into connectors_unverified ({q}, hidden_reason) select {q}, ? from connectors where part_number = ?", (why, pn))
    db.execute("delete from connectors where part_number = ?", (pn,))
db.commit()
from collections import Counter
print("hidden:", len(bad), Counter(p[:6] + " class " + rx.match(p).group(2) for p, _ in bad).most_common())
