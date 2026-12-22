"""Load QPL-85049-35 (SAE AS85049 connector accessories, 27 Jan 2023) into qpl_85049, plus SPI-Connects from the NAVAIR
qualification letter AB43300/23-291 (20 Sep 2023), which post-dates the QPL. Columns are kept as printed."""
import sqlite3, os, json
here = os.path.dirname(os.path.abspath(__file__))
B = json.load(open(os.path.join(here, "qpl_85049_35.json"), encoding="utf-8"))
SRC = "QPL-85049-35 Supplemental Information Sheet, 27 Jan 2023"
SPI = [14, 17, 18, 19, 20, 26, 27, 31, 33, 38, 49, 52, 60, 62]
db = sqlite3.connect(os.path.join(here, "..", "Data", "connectors.db"))
db.execute("drop table if exists qpl_85049")
db.execute("create table qpl_85049 (id integer primary key, sheet integer, supplier text, mfr_designation text, gov_text text, mfr_text text, test_ref text, page integer, source text)")
for b in B:
    db.execute("insert into qpl_85049 (sheet, supplier, mfr_designation, gov_text, mfr_text, test_ref, page, source) values (?,?,?,?,?,?,?,?)",
               (b["sheet"], b["supplier"], b["mfr_designation"], " / ".join(b["gov_lines"]), " / ".join(b["mfr_lines"]), ", ".join(b["test_refs"]), b["page"], SRC))
for s in SPI:
    db.execute("insert into qpl_85049 (sheet, supplier, mfr_designation, gov_text, mfr_text, test_ref, page, source) values (?,?,?,?,?,?,?,?)",
               (s, "SPI Connects", f"SP85049/{s}", "", "", "04448902.AA/08-11-2023", None, "NAVAIR letter AB43300/23-291 (20 Sep 2023), Initial Qualification - not yet on QPL-85049-35"))
db.execute("create index ix_q85049 on qpl_85049(sheet)")
db.commit(); print("qpl_85049:", len(B) + len(SPI))
