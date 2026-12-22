"""M22520 (AS22520) crimp tooling -> Daniels (DMC) part numbers, NSNs and gage GO/NO-GO sizes, from the DMC
"AS22520 to DMC Cross Reference" sheet."""
import sqlite3, os, json
here = os.path.dirname(os.path.abspath(__file__))
rows = json.load(open(os.path.join(here, "m22520_dmc.json"), encoding="utf-8"))
NOTES = {"M22520/3-01": "The DMC sheet's description for this gage reads 'M22520/30-1' (typo for M22520/3-01).",
         "M22520/3-02": "Same NSN (5220-00-116-1911) as M22520/3-05 on the DMC sheet.",
         "M22520/3-05": "Same NSN (5220-00-116-1911) as M22520/3-02 on the DMC sheet.",
         "M22520/1-08": "The DMC AF8 datasheet gives NSN 5120-00-016-7654 for TH199S.",
         "M22520/1-13": "The DMC AF8 datasheet gives NSN 5120-01-036-9221 for TH285.",
         "M22520/1-14": "The DMC AF8 datasheet gives NSN 5120-01-036-9222 for TH286."}
db = sqlite3.connect(os.path.join(here, "..", "Data", "connectors.db"))
db.execute("drop table if exists m22520_tools")
db.execute("create table m22520_tools (mil_pn text primary key, dmc_pn text, kind text, description text, nsn text, gage_go text, gage_nogo text, note text, source text)")
for r in rows:
    db.execute("insert into m22520_tools values (?,?,?,?,?,?,?,?,?)", (r["mil"], r["dmc"], r["kind"], r["desc"], r["nsn"], r["go"], r["nogo"],
               NOTES.get(r["mil"]), "DMC AS22520 to DMC Cross Reference"))
db.execute("create index if not exists ix_m22520_dmc on m22520_tools(dmc_pn)")
db.commit(); print("m22520_tools:", len(rows))
