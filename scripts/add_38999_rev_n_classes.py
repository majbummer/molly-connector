"""
Add MIL-DTL-38999N (2026) classes V and AA to D38999/20, /24 and /26 where the QPL-38999 Supplemental Information Sheet
(29 Oct 2026, table qpl_listings) shows a qualified source:
  class AA - Amphenol Aerospace (/20, /24, /26), contact styles and arrangements as listed for that supplier
  class V  - Amphenol/Socapex and Glenair (/20, /24, /26), union of their listed styles and arrangements
Class AB has no qualified source and is not built (the decoder still covers it).
Rows are copied from the existing class F rows of the same sheet (same shell, arrangement, contact style, polarization),
re-classed. Two-letter classes take a trailing hyphen (38999N 1.3b): D38999/20AA-J35PN.  Both classes are not approved for
NAVAIR use (38999N table II note 4).          python add_38999_rev_n_classes.py [--apply]
"""
import sqlite3, os, sys, json, re, collections
here = os.path.dirname(os.path.abspath(__file__)); APPLY = "--apply" in sys.argv
db = sqlite3.connect(os.path.join(here, "..", "Data", "connectors.db")); db.row_factory = sqlite3.Row
cols = [c[1] for c in db.execute("pragma table_info(connectors)")]
MAT = {"V": ("Aluminum", "Tin-zinc (SnZn), conductive", "-65 to +175 C"), "AA": ("Aluminum", "Tri-nickel alloy, conductive plating", "-65 to +200 C")}
rx = re.compile(r"^D38999/(\d{2})F([A-HJ])(\d{1,3})([A-Z])([A-Z])$")
new, per = [], collections.Counter()
for sheet in ("20", "24", "26"):
    qual = collections.defaultdict(lambda: {"styles": set(), "ins": set(), "sup": set()})
    for r in db.execute("select * from qpl_listings where gov_sheet=?", (f"D38999/{sheet}",)):
        cl = {c.strip() for c in (r["classes"] or "").split(",")}
        for k in ("V", "AA"):
            if k in cl:
                q = qual[k]; q["sup"].add(r["supplier"]); q["styles"] |= {s.strip() for s in (r["styles"] or "").split(",") if s.strip()}
                for sl, arrs in json.loads(r["inserts_json"] or "{}").items(): q["ins"] |= {(sl, a) for a in arrs}
    tmpl = [dict(r) for r in db.execute("select * from connectors where part_number like ?", (f"D38999/{sheet}F%",))]
    for k, q in qual.items():
        for t in tmpl:
            m = rx.match(t["part_number"])
            if not m: continue
            sl, arr, style, pol = m.group(2), m.group(3), m.group(4), m.group(5)
            if style not in q["styles"] or (sl, arr) not in q["ins"]: continue
            r = dict(t); r.pop("id", None)
            r["part_number"] = f"D38999/{sheet}{k}{'-' if len(k) > 1 else ''}{sl}{arr}{style}{pol}"
            r["class"] = k; r["shell_material"], r["shell_plating"] = MAT[k][0], MAT[k][1]
            r["verified_source"] = (f"Rule-built (QPL-38999 SIS 29 Oct 2026 lists class {k} on D38999/{sheet} from {', '.join(sorted(q['sup']))} for this arrangement and contact style): "
                                    "MIL-DTL-38999N w/Amd 2 PIN and table II + MIL-STD-1560C arrangement")
            r["notes"] = (f"Class {k}: aluminum shell, {MAT[k][1].lower()}, {MAT[k][2]} (MIL-DTL-38999N table II). Added in revision N; "
                          "not approved for NAVAIR use (table II note 4). " + ("" if len(k) == 1 else "Two-letter class: trailing hyphen in the PIN (38999N 1.3b). ")
                          + "Arrangement, contact count and contact sizes as for the other classes of this sheet.")
            new.append(r); per[(sheet, k)] += 1
have = {p for (p,) in db.execute("select part_number from connectors where part_number like 'D38999/2_V%' or part_number like 'D38999/2_AA-%'")}
new = [r for r in new if r["part_number"] not in have]
print("to add:", len(new), dict(per)); print("samples:", [r["part_number"] for r in new[:3]])
if APPLY and new:
    k = [c for c in new[0] if c in cols]
    db.executemany(f"insert into connectors ({','.join(chr(34)+c+chr(34) for c in k)}) values ({','.join('?'*len(k))})", [tuple(r[c] for c in k) for r in new])
    db.commit(); print("COMMITTED")
