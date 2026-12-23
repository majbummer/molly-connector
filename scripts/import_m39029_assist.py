"""
Import MIL-C-39029 contact slash sheets transcribed from ASSIST (last MIL revisions before the 29 Apr 2005 transfer to SAE AS39029):
/7, /23, /24, /26, /50, /51, /54, /55, /71, /72, /73, /74, /79, /80, /85, /86.  Data: scripts/m39029_assist_2026-12.json
(read page by page from the scanned sheets). Existing contacts rows are left alone. Superseded numbers go to contact_equivalents
with maker 'Superseded number' (the decoder already handles that).  python import_m39029_assist.py [--apply]
"""
import sqlite3, os, sys, json
here = os.path.dirname(os.path.abspath(__file__)); APPLY = "--apply" in sys.argv
rows = json.load(open(os.path.join(here, "m39029_assist_2026-12.json"), encoding="utf-8"))
db = sqlite3.connect(os.path.join(here, "..", "Data", "connectors.db"))
have = {p for (p,) in db.execute("select part_number from contacts")}
new = [r for r in rows if r["part_number"] not in have]
print(f"{len(rows)} rows, {len(rows)-len(new)} already in contacts, {len(new)} new")
ins = []
for r in new:
    lo = hi = None
    if r["wire_gauge_min"]: lo, hi = sorted([r["wire_gauge_min"], r["wire_gauge_max"]])
    notes = (f"Size {r['contact_size']} {r['gender'].lower()}. {r['title']}. {r['note']} Color bands: {r['colors']}. Mates with {r['mates']}."
             + (f" Supersedes {r['supersedes']}." if r['supersedes'] else "")
             + f" Source: {r['rev']} (ASSIST), the last MIL revision; the sheet was cancelled 29 Apr 2005 and transferred to SAE AS39029 - check the current SAE sheet for changes."
             + " Strip length not on the sheet - use the approved work instruction.")
    ins.append((r["part_number"], r["slash_sheet"], r["contact_size"], r["contact_type"], r["gender"], lo, hi, f"{lo}-{hi}" if lo else None,
                r["contact_material"] or None, r["plating"], r["termination"], r["compatible_specs"], r["crimper_tool"], r["positioner"],
                r["inserter_tool"], r["extractor_tool"], notes))
eq = [(r["part_number"], "Superseded number", r["supersedes"], r["rev"] + " table of superseded part numbers (ASSIST)") for r in rows if r["supersedes"]]
have_eq = {(a, c) for (a, c) in db.execute("select mil_pn, maker_pn from contact_equivalents")}
eq = [e for e in eq if (e[0], e[2]) not in have_eq]
print("superseded numbers to add:", len(eq), [e[2] for e in eq][:12])
# compare with DLA FLIS
fl = {p for (p,) in db.execute("select distinct pn from flis_pn_nsn where pn like 'M39029/%'")}
sheets = {r["slash_sheet"][1:] for r in rows}
dla = sorted(p for p in fl if p.split('/')[1].split('-')[0].lstrip('0') in sheets)
built = {r["part_number"] for r in rows}
print("DLA numbers on these sheets:", len(dla), "matched:", len([p for p in dla if p in built]), "unmatched:", [p for p in dla if p not in built])
if APPLY:
    db.executemany("insert into contacts (part_number, slash_sheet, contact_size, contact_type, gender, wire_gauge_min, wire_gauge_max, wire_gauge_range, contact_material, plating, termination, compatible_specs, crimper_tool, positioner, inserter_tool, extractor_tool, notes) values (?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?)", ins)
    db.executemany("insert into contact_equivalents (mil_pn, maker, maker_pn, source) values (?,?,?,?)", eq)
    db.commit(); print("COMMITTED")
