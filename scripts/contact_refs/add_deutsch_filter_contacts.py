"""TE DEUTSCH contact numbers printed beside the AS39029 slash numbers in the TE "DEUTSCH Filter Connectors" catalog
1-1773870-7 (04/26), p.77 (Crimp Contacts, Tooling, and Sealing Plugs). Size 22 row: only the first slash number listed
(/58-360 pin, /56-348 socket) is paired; /87-471, /87-472, /89-495, /89-496 are also printed in that row without their own
TE numbers, so they are not paired. Coax size 8 (/59, /60) and the shielded rows are skipped: the MIL dash numbers are
incomplete in the table. Re-runnable."""
import sqlite3, os
here = os.path.dirname(os.path.abspath(__file__))
db = sqlite3.connect(os.path.join(here, "..", "..", "Data", "connectors.db"))
SRC = "TE DEUTSCH Filter Connectors catalog 1-1773870-7 (04/26), p.77"
PAIRS = [("M39029/58-360", "38941-22L"), ("M39029/56-348", "38943-22L"), ("M39029/58-363", "38941-20L"), ("M39029/56-351", "38943-20L"),
         ("M39029/58-364", "38941-16L"), ("M39029/56-352", "38943-16L"), ("M39029/58-365", "38941-12L"), ("M39029/56-353", "38943-12L"),
         ("M39029/76-424", "724-0004-16"), ("M39029/77-428", "182-0013-16"), ("M39029/102-558", "182-0100-12"), ("M39029/103-559", "182-0101-12")]
db.execute("delete from contact_equivalents where source = ?", (SRC,))
n = 0
for mil, te in PAIRS:
    if db.execute("select 1 from contacts where part_number=?", (mil,)).fetchone() is None: print("not in contacts:", mil); continue
    if db.execute("select 1 from contact_equivalents where mil_pn=? and maker_pn=?", (mil, te)).fetchone(): continue
    db.execute("insert into contact_equivalents (mil_pn, maker, maker_pn, source) values (?,?,?,?)", (mil, "TE DEUTSCH", te, SRC)); n += 1
db.commit(); print("added", n)
