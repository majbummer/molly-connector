"""Load official CAGE names (DLA PUB LOG CAGE.zip, P_CAGE.CSV, 19 Nov 2026) for the CAGE codes that appear in our
contact / tool cross references and QPL data, and rebuild cage_names: the short supplier name already used on the site
(from the QPL documents) wins; otherwise DLA's company name. Run after import_flis_pn_nsn.py and import_qpd_listings.py."""
import sqlite3, os, json
here = os.path.dirname(os.path.abspath(__file__))
d = json.load(open(os.path.join(here, "cage_2026-11.json"), encoding="utf-8"))
db = sqlite3.connect(os.path.join(here, "..", "Data", "connectors.db"))
db.execute("drop table if exists cage")
db.execute("create table cage (cage text primary key, status text, company text, city text, state text, zip text, country text)")
db.executemany("insert into cage values (?,?,?,?,?,?,?)", [r[:7] for r in d["rows"]])
short = dict(db.execute("select cage, name from cage_names"))
db.execute("delete from cage_names")
names = {r[0]: r[2] for r in d["rows"]}
names.update(short)
db.executemany("insert into cage_names values (?,?)", names.items())
# the QPL-AS22520 supplier the QPD lists without part numbers
for c, in db.execute("select cage from qpd_makers where supplier is null").fetchall():
    if c in names: db.execute("update qpd_makers set supplier = ? where cage = ? and supplier is null", (names[c], c))
db.commit(); print("cage:", len(d["rows"]), " cage_names:", len(names))
