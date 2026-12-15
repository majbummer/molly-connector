"""M39029/29-216 and /30-222 are size 0 (1/0) contacts. The Daniels guide prints '1/0'; the import read it as size 1.
Confirmed by the Amphenol CIT M39029 selection guide (contact size 0, wire barrel 0) and matches /44-293 (size 0) in this table."""
import sqlite3, os
c = sqlite3.connect(os.path.join(os.path.dirname(__file__), "..", "Data", "connectors.db"))
for pn, g in (("M39029/29-216", "pin"), ("M39029/30-222", "socket")):
    c.execute("""update contacts set contact_size = '0',
                 notes = replace(notes, ?, ?) || ' Size corrected from 1 to 0 (1/0) per the Amphenol CIT M39029 selection guide.'
                 where part_number = ? and contact_size = '1'""", (f"Size 1 {g}.", f"Size 0 (1/0) {g}.", pn))
c.commit()
print(c.execute("select part_number, contact_size, substr(notes,1,30) from contacts where part_number in ('M39029/29-216','M39029/30-222')").fetchall())
