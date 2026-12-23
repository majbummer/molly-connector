"""
Superseded part numbers from the 'Supersedes' tables of the last MIL-C-39029 revisions on ASSIST (read from the page images):
/4F, /5G, /16C, /17C, /22B, /46C, /47C, /56E, /57C, /58E. Goes to contact_equivalents with maker 'Superseded number'.
Also appends the /56-/58 usage footnotes to those contacts' notes.   python import_m39029_superseded.py [--apply]
"""
import sqlite3, os, sys
here = os.path.dirname(os.path.abspath(__file__)); APPLY = "--apply" in sys.argv
S = {}
def add(src, pn, *old): S.setdefault(src, []).extend((pn, o) for o in old)
for sh, ms in (("4", "33"), ("5", "34")):
    b0 = 110 if sh == "4" else 115
    for i, (a, b, c) in enumerate([("20-20", "001", f"M83723/{ms}B20"), ("16-16", "002", f"M83723/{ms}B16"), ("16-20", "003", None), ("12-12", "004", f"M83723/{ms}B12"), ("12-16", "005", None)]):
        add(f"MIL-C-39029/{sh}{'F (10 Apr 1987)' if sh=='4' else 'G (10 Apr 1987)'}", f"M39029/{sh}-{b0+i}", f"M39029/{sh}-{a}", f"M39029/{sh}-{b}", *([c] if c else []))
for sh, b0 in (("16", 166), ("17", 171)):
    for i, a in enumerate(["23-28", "23-22", "20-20", "16-16", "12-12"]):
        add(f"MIL-C-39029/{sh}C (25 Apr 1980)", f"M39029/{sh}-{b0+i}", f"M39029/{sh}-{a}")
R22 = "MIL-C-39029/22B (3 Nov 1989)"
add(R22, "M39029/22-190", "M39029/22-22-28", "M39029/15-22-28"); add(R22, "M39029/22-191", "M39029/22-22-22", "M39029/15-22-22")
add(R22, "M39029/22-192", "M39029/22-20-20"); add(R22, "M39029/22-193", "M39029/22-16-16"); add(R22, "M39029/22-605", "AFLC B207520-2-1")
for sh, ms, bins in (("46", "MS90460", [302, 304, 306, 308, 310]), ("47", "MS90461", [312, 314, 316, 337, 339])):
    olds = [301, 303, 305, 307, 309] if sh == "46" else [311, 313, 315, 336, 338]
    for b, o, (sa, sb) in zip(bins, olds, [("A23-28", "B23-28"), ("B23-22", None), ("A20-20", "B20-20"), ("A16-16", "B16-16"), ("A12-12", "B12-12")]):
        add(f"MIL-C-39029/{sh}C (18 Nov 1985) w/Amendment 1", f"M39029/{sh}-{b}", f"M39029/{sh}-{o}", f"{ms}{sa}", *([f"{ms}{sb}"] if sb else []))
for sh, ms, bins, rev in (("56", "MS27490", range(348, 354), "56E (14 Feb 1995)"), ("57", "MS27491", range(354, 360), "57C (14 Feb 1995)"), ("58", "MS27493", range(360, 366), "58E (14 Feb 1995)")):
    for b, s in zip(bins, ["22D", "22M", "22", "20", "16", "12"]):
        add(f"MIL-C-39029/{rev}", f"M39029/{sh}-{b}", f"{ms}-{s}")
FOOT = {  # footnotes on the /56-/58 PIN tables
 "M39029/56-349": "Inactive for new design.", "M39029/56-350": "Inactive for new design.",
 **{f"M39029/57-{b}": n for b, n in [("355", "Inactive for new design. Not for MIL-DTL-83733 or MIL-DTL-24308 connectors (use /4 and /5). Not for MIL-DTL-55302."),
     ("356", "Inactive for new design. Not for MIL-DTL-83733 or MIL-DTL-24308 connectors (use /4 and /5). Not for MIL-DTL-55302."),
     ("357", "Not for MIL-DTL-83733 or MIL-DTL-24308 connectors (use /4 and /5)."), ("358", "Not for MIL-DTL-83733 or MIL-DTL-24308 connectors (use /4 and /5). Not for MIL-DTL-55302."),
     ("359", "Not for MIL-DTL-83733 or MIL-DTL-24308 connectors (use /4 and /5). Not for MIL-DTL-55302.")]},
 **{f"M39029/58-{b}": n for b, n in [("361", "Inactive for new design. Not for MIL-DTL-83733 or MIL-DTL-24308 connectors (use /4 and /5). Not for MIL-DTL-55302."),
     ("362", "Inactive for new design. Not for MIL-DTL-83733 or MIL-DTL-24308 connectors (use /4 and /5). Not for MIL-DTL-55302."),
     ("363", "Not for MIL-DTL-83733 or MIL-DTL-24308 connectors (use /4 and /5)."), ("364", "Not for MIL-DTL-83733 or MIL-DTL-24308 connectors (use /4 and /5). Not for MIL-DTL-55302."),
     ("365", "Not for MIL-DTL-83733 or MIL-DTL-24308 connectors (use /4 and /5). Not for MIL-DTL-55302."), ("528", "Not for MIL-DTL-83733 or MIL-DTL-24308 connectors (use /4 and /5). Not for MIL-DTL-55302.")]},
}
db = sqlite3.connect(os.path.join(here, "..", "Data", "connectors.db"))
have_c = {p for (p,) in db.execute("select part_number from contacts")}
have_eq = {(a, c.upper()) for (a, c) in db.execute("select mil_pn, maker_pn from contact_equivalents")}
old_owner = {c.upper(): a for (a, c) in db.execute("select mil_pn, maker_pn from contact_equivalents")}
rows, clash = [], []
for src, pairs in S.items():
    for pn, old in pairs:
        if pn not in have_c: print("  no contact row for", pn); continue
        if (pn, old.upper()) in have_eq: continue
        if old.upper() in old_owner and old_owner[old.upper()] != pn: clash.append((old, old_owner[old.upper()], pn)); continue
        rows.append((pn, "Superseded number", old, src + " table of superseded part numbers (ASSIST)")); have_eq.add((pn, old.upper()))
print("new superseded numbers:", len(rows)); print("already mapped to a different contact:", clash)
fl = {p for (p,) in db.execute("select distinct pn from flis_pn_nsn where pn like 'M39029/%' or pn like 'MS2749%' or pn like 'MS9046%'")}
olds = {r[2] for r in rows} | {c for (a, c) in have_eq}
print("DLA FLIS numbers now resolved via superseded table:", sorted(p for p in fl if p in {o for (_, _, o, _) in rows}))
note_upd = [(n, p) for p, n in FOOT.items() if p in have_c]
if APPLY:
    db.executemany("insert into contact_equivalents (mil_pn, maker, maker_pn, source) values (?,?,?,?)", rows)
    for n, p in note_upd:
        cur = db.execute("select notes from contacts where part_number=?", (p,)).fetchone()[0] or ""
        if n not in cur: db.execute("update contacts set notes=? where part_number=?", ((cur + " " if cur else "") + n + " (MIL-C-39029 PIN table footnotes)", p))
    db.commit(); print("COMMITTED")
