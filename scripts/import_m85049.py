"""M85049 / AS85049 backshell and accessory slash sheets, from the Glenair "Mil-Spec Backshells and Connector
Accessories" catalog, Section B "AS85049 Qualified Products" index (pp. A-2 to A-6): slash sheet, superseded document,
description, connector interface and Glenair's equivalent part number.
"fits" uses Glenair's connector designator letter in its part number (A = AS50151 / MIL-DTL-26482 Series 2 /
MIL-DTL-83723 Series III, F = MIL-DTL-38999 Series I & II, H = MIL-DTL-38999 Series III & IV, C = MIL-DTL-22992,
D = MIL-DTL-26482 Series 1). "MIL-C-85049/N" in superseded = the sheet's own former MIL-C designation."""
import sqlite3, os, json
here = os.path.dirname(os.path.abspath(__file__))
rows = json.load(open(os.path.join(here, "m85049_sheets.json")))
FIX = {90: dict(fits="MIL-DTL-38999 Series III & IV (and EN3645)", interface_code="H"),
       130: dict(fits="Accessory (not connector-specific)"), 140: dict(fits="Accessory (not connector-specific)")}
db = sqlite3.connect(os.path.join(here, "..", "Data", "connectors.db"))
db.execute("drop table if exists m85049_sheets")
db.execute("""create table m85049_sheets (slash integer primary key, sheet text, as_number text, superseded text, description text,
              angle text, fits text, interface_code text, glenair text, glenair_page text, source text)""")
SRC = "Glenair Mil-Spec Backshells and Connector Accessories catalog, Section B AS85049 index"
NORM = {"F": "MIL-DTL-38999 Series I & II", "H": "MIL-DTL-38999 Series III & IV (and EN3645)",
        "A": "MIL-DTL-5015 (AS50151) / MIL-DTL-26482 Series 2 / MIL-DTL-83723 Series III"}
for r in rows:
    r.update(FIX.get(r["slash"], {}))
    f = r["fits"]
    if not r["interface_code"]:
        if "Ser. I & II" in f or "Series I & I" in f: r["interface_code"] = "F"
        elif "Ser. III" in f: r["interface_code"] = "H"
        elif "AS50151" in f or "AS81703" in f or "83723" in f: r["interface_code"] = "A"
        if r["interface_code"]: r["fits"] = NORM[r["interface_code"]]
    if r["fits"] == "MIL-DTL-38999": r["fits"] = "MIL-DTL-38999 (all series)"
    db.execute("insert into m85049_sheets values (?,?,?,?,?,?,?,?,?,?,?)", (r["slash"], r["sheet"], r["as_number"], r["superseded"], r["description"],
               r["angle"], r["fits"], r["interface_code"], r["glenair"], r["glenair_page"], SRC))
db.commit(); print("m85049_sheets:", len(rows))
