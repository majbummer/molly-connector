"""Load QPL-24308 qualified sources (D-subminiature, MIL-DTL-24308K(1)) into qpl_24308.
Pulled 2026-12-22 from the DLA QPD report "QPL to Manufacturer Designation" (QPL published 10/17/2026), because the
PDF supplemental information sheet downloads on quicksearch.dla.mil were being rejected by DLA's firewall."""
import sqlite3, os, json
here = os.path.dirname(os.path.abspath(__file__))
d = json.load(open(os.path.join(here, "qpl_24308_qpd_2026-12-22.json"), encoding="utf-8"))
db = sqlite3.connect(os.path.join(here, "..", "Data", "connectors.db"))
db.execute("drop table if exists qpl_24308")
db.execute("create table qpl_24308 (id integer primary key, gov_pn text, supplier text, cage text, mfr_pn text)")
for r in d["rows"]:
    db.execute("insert into qpl_24308 (gov_pn, supplier, cage, mfr_pn) values (?,?,?,?)", (r["gov"], r["supplier"], r["cage"], r["mfr"]))
db.execute("create index ix_q24308 on qpl_24308(gov_pn)")
db.commit(); print("qpl_24308:", len(d["rows"]))
