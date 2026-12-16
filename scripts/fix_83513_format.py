"""Hide M83513 rows written as 'M83513/03-9P'. The M83513 PIN uses a size LETTER after the dash (A = 9 ... H = 100 contacts),
e.g. 'M83513/10-A' type numbers in the Milnec micro-D catalog - a contact count + P/S is not an M83513 part number.
These rows had no verified_source. Moved to connectors_unverified (nothing deleted) until the 83513 slash sheets are on file."""
import sqlite3, os, re
db = sqlite3.connect(os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Data", "connectors.db"))
cols = [r[1] for r in db.execute("pragma table_info(connectors)")]
q = ",".join('"' + c + '"' for c in cols)
bad = [pn for (pn,) in db.execute("select part_number from connectors where part_number like 'M83513/%'") if not re.match(r"^M83513/\d{2}-[A-H]", pn)]
why = "Not an M83513 PIN: the size after the dash is a letter A-H (Milnec micro-D catalog, e.g. M83513/10-A); no source on the row"
for pn in bad:
    db.execute(f"insert or replace into connectors_unverified ({q}, hidden_reason) select {q}, ? from connectors where part_number = ?", (why, pn))
    db.execute("delete from connectors where part_number = ?", (pn,))
db.commit(); print("hidden:", len(bad))
