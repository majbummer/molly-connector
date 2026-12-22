"""Load QPL-81969-16 (SAE AS81969 contact installing/removal tools, 2 June 2026) into m81969_tools."""
import sqlite3, os, json, re
here = os.path.dirname(os.path.abspath(__file__))
d = json.load(open(os.path.join(here, "qpl_81969_16.json"), encoding="utf-8"))
db = sqlite3.connect(os.path.join(here, "..", "Data", "connectors.db"))
db.execute("drop table if exists m81969_tools")
db.execute("create table m81969_tools (id integer primary key, mil_pn text, supplier text, maker_pn text, maker_key text, tool_type text, sheet_title text, test_ref text)")
for r in d["rows"]:
    sheet = r["mil"].split("/")[1].split("-")[0]
    title = d["titles"].get(sheet, "")
    t = "Installing and removal" if "TYPE III" in title else "Removal" if "TYPE II," in title or "TYPE II " in title else "Installing" if "TYPE I," in title or "TYPE I " in title else \
        ("Installing" if r["mfr"].startswith("DAK") else "Removal" if r["mfr"].startswith(("DRK", "DHK")) else "")
    db.execute("insert into m81969_tools (mil_pn, supplier, maker_pn, maker_key, tool_type, sheet_title, test_ref) values (?,?,?,?,?,?,?)",
               (r["mil"], r["supplier"], r["mfr"], re.sub(r"[^A-Z0-9]", "", r["mfr"].upper()), t, title, r["test_ref"]))
db.execute("create index ix_m81969 on m81969_tools(mil_pn)")
db.commit(); print("m81969_tools:", len(d["rows"]))
