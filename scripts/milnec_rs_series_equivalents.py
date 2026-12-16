"""Milnec RS / RC (SAE-AS95234 reverse bayonet) shell-style equivalents, from the Cross-Reference & Compatibility table on
each datasheet of the Milnec RS Series catalog (Rev. 1926). Compatible brands listed there are AS95234 / VG95234 only, so
the Milnec series is the only maker entry. Sheet /1 uses finish-letter prefixes so it does not also match /13.
Also transcribes the RS insert arrangement chart to scripts/milnec_rs_as95234_chart.json (done separately)."""
import sqlite3, os
here = os.path.dirname(os.path.abspath(__file__))
db = sqlite3.connect(os.path.join(here, "..", "Data", "connectors.db"))
SRC = "Milnec catalog, RS Series (AS95234) - {s} datasheet, Cross-Reference & Compatibility table"
T = {"1": "01", "2": "02", "3": "03", "4": "00", "5": "04", "6": "06", "7": "09", "8": "07", "9": "05"}
db.execute("delete from series_equivalents where family = 'SAE-AS95234'")
n = 0
for sheet, st in T.items():
    prefixes = [f"AS95234/1{f}" for f in "ABSWXYZ"] if sheet == "1" else [f"AS95234/{sheet}"]
    for p in prefixes:
        for ser in (f"RS{st}", f"RC{st}"):
            db.execute("insert into series_equivalents values (?,?,?,?,?)", (p, "SAE-AS95234", "Milnec", ser, SRC.format(s=f"RS{st}")))
            n += 1
db.commit(); print("series_equivalents rows added:", n)
