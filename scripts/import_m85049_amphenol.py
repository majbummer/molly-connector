"""Amphenol PCD cross-reference for AS85049 sheets, from the Amphenol PCD "QPL Connector Accessories" catalog
(Rev. 1, 6-24), Connector Accessories Overview table: military slash number -> Amphenol series, product family,
base material, angle, finishes offered and catalog page. Sheets that are not in the Glenair AS85049 index are added
to m85049_sheets from this table (source noted on the row)."""
import sqlite3, os, json
here = os.path.dirname(os.path.abspath(__file__))
rows = json.load(open(os.path.join(here, "m85049_amphenol.json"), encoding="utf-8"))
SRC = "Amphenol PCD QPL Connector Accessories catalog Rev. 1 (6-24), overview table"
db = sqlite3.connect(os.path.join(here, "..", "Data", "connectors.db"))
db.execute("drop table if exists m85049_makers")
db.execute("""create table m85049_makers (slash integer, sheet_label text, maker text, maker_series text, family text, material text,
              angle text, finishes text, catalog_page text, note text, source text)""")
NOTES = {30: "Amphenol's overview table code ends in L (Series III/IV), but its own /30 page (p. 60) shows Connector Group K, MIL-DTL-38999 Series I & II.",
         15: "Printed as BQIBRL (letter I) in the overview table; the other tie-wrap codes use the digit 1 (BQ1...).",
         124: "Printed as BS014SS in the overview table; the sibling codes end in a connector-group letter (BS014SSJ/K, BS014ASL), so an L may be missing.",
         43: "Amphenol lists S (stainless) for /43; the Glenair /43 page lists finishes A, N, W, X, Y, Z only.",
         128: "Amphenol's overview table gives the base material as aluminum alloy; the Glenair /128 page says the band is 300 series stainless steel, passivated."}
for r in rows:
    db.execute("insert into m85049_makers values (?,?,?,?,?,?,?,?,?,?,?)", (r["slash"], f"M85049/{r['slash']}{r['dash']}", "Amphenol PCD", r["series"],
               r["family"], r["material"], r["angle"], r["finishes"], f"p. {r['page']}", NOTES.get(r["slash"]), SRC))
# sheets missing from the Glenair index
have = {s for (s,) in db.execute("select slash from m85049_sheets")}
FITS = {"J": ("MIL-DTL-5015 (AS50151) / MIL-DTL-26482 Series 2 / MIL-DTL-83723 Series III", "A"),
        "K": ("MIL-DTL-38999 Series I & II", "F"), "L": ("MIL-DTL-38999 Series III & IV (and EN3645)", "H")}
added = []
for r in rows:
    if r["slash"] in have or r["dash"] not in ("",): continue
    if "V\u201d Thread" in r["family"] or 'V" Thread' in r["family"] or "V” Thread" in r["family"]:
        fits, code = 'MIL-DTL-5015 (MS "V" thread)', ""
    elif r["series"][-1] in FITS: fits, code = FITS[r["series"][-1]]
    else: fits, code = "Accessory (not connector-specific)", ""
    ang = r["angle"] if r["angle"] not in ("-",) else ""
    db.execute("insert into m85049_sheets (slash, sheet, as_number, superseded, description, angle, fits, interface_code, glenair, glenair_page, source) values (?,?,?,?,?,?,?,?,?,?,?)",
               (r["slash"], f"M85049/{r['slash']}", f"AS85049/{r['slash']}", "", f"{(ang + ' ') if ang else ''}{r['family']}".strip(), ang, fits, code, "", "",
                SRC + " (not in the Glenair index; fits from Amphenol's connector-group letter)"))
    have.add(r["slash"]); added.append(r["slash"])
db.commit(); print("m85049_makers:", len(rows), "sheets added:", added)
