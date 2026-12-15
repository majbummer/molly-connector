"""Amphenol CIT Tri-Star contact part numbers <-> AS39029 (M39029), from the Amphenol CIT 'M39029 Contacts' selection guide
(Selection Guide - Contacts Per AS39029: Spec/Sheet Number, Bin Code, Tri-Star Part Number, Style, Contact Size, Wire Barrel Size).
Data in tristar_data.txt: "<slash>-<dash> <Tri-Star PN> <contact size> <wire barrel> <Pin|Skt>".
Footnote digits printed after some BIN codes (e.g. 3551, 3601) are dropped (M39029 dash numbers are 3 digits).
Rows marked 'Consult Factory' are not imported. Also cross-checks gender / size against the contacts table."""
import sqlite3, os
here = os.path.dirname(os.path.abspath(__file__))
MAKER = "Amphenol CIT (Tri-Star)"
SRC = "Amphenol CIT 'M39029 Contacts' selection guide (Contacts Per AS39029 tables)"
rows = []
for item in open(os.path.join(here, "tristar_data.txt"), encoding="utf-8").read().replace("\n", "").split("|"):
    dash, pn, size, barrel, style = item.split(" ")
    rows.append(("M39029/" + dash, pn, size, barrel, "Pin" if style == "Pin" else "Socket"))

db = sqlite3.connect(os.path.join(here, "..", "Data", "connectors.db"))
db.execute("""create table if not exists contact_equivalents (mil_pn text not null, maker text not null, maker_pn text not null,
              source text, primary key (maker, maker_pn))""")
db.execute("delete from contact_equivalents where maker = ?", (MAKER,))
db.executemany("insert or replace into contact_equivalents values (?,?,?,?)", [(m, MAKER, p, SRC) for m, p, *_ in rows])
db.commit()
print("Tri-Star rows", len(rows))

have = {r[0]: r[1:] for r in db.execute("select part_number, gender, contact_size from contacts")}
missing, issues = [], []
for mil, pn, size, barrel, gender in rows:
    if mil not in have: missing.append(mil); continue
    g, cs = have[mil]
    expect = barrel if barrel in ("22D", "22M") else size.rstrip("S")
    if g != gender: issues.append(f"{mil}: gender db={g} guide={gender}")
    if str(cs).split()[0] != expect: issues.append(f"{mil}: size db={cs} guide contact {size} / barrel {barrel}")
print("on contacts page:", len(rows) - len(missing), "| not on contacts page:", len(missing))
print("MISMATCHES:", len(issues)); print("\n".join(issues))
