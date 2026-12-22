"""Load Astro Tool Corp. M22520 part numbers and NSNs into astro_tools.
Sources: Astro 'Crimp Tool Cross Reference - Military Specification Number to Part Number' (2025) and the
'Online Astro Catalog 2025' (07/2025). The cross reference also lists other makers' numbers (G-series gages,
X-series dies, MH80x tools); on_qpd_cage shows which CAGE the QPD qualifies each number under."""
import sqlite3, os, json, re
here = os.path.dirname(os.path.abspath(__file__))
d = json.load(open(os.path.join(here, "astro_tools_2025.json"), encoding="utf-8"))
db = sqlite3.connect(os.path.join(here, "..", "Data", "connectors.db"))
key = lambda s: "".join(t.lstrip("0") for t in re.split("[^A-Z0-9]+", (s or "").upper()))
qpd = {}
try:
    for g, c, m in db.execute("select gov_pn, cage, mfr_pn from qpd_listings where qpl='QPL-AS22520'"): qpd.setdefault((g, key(m)), c)
except sqlite3.OperationalError: pass
db.execute("drop table if exists astro_tools")
db.execute("create table astro_tools (id integer primary key, mil_pn text, astro_pn text, description text, nsn text, in_xref int, in_catalog int, qpd_cage text, note text)")
for r in d["rows"]:
    db.execute("insert into astro_tools (mil_pn, astro_pn, description, nsn, in_xref, in_catalog, qpd_cage, note) values (?,?,?,?,?,?,?,?)",
               (r["mil_pn"], r["astro_pn"], r["description"], r["nsn"], r["in_xref"], r["in_catalog"], qpd.get((r["mil_pn"], key(r["astro_pn"]))), r["note"]))
db.execute("create index ix_astro_mil on astro_tools(mil_pn)")
db.commit(); print("astro_tools:", len(d["rows"]))
# NSN cross-check against the Daniels (DMC) cross reference
for mil, ap, an, dp, dn in db.execute("""select a.mil_pn, a.astro_pn, a.nsn, m.dmc_pn, m.nsn from astro_tools a join m22520_tools m on m.mil_pn = a.mil_pn
                                         where a.nsn is not null and m.nsn is not null and replace(a.nsn,'-','') <> replace(m.nsn,'-','') order by a.mil_pn"""):
    print(f"  NSN differs {mil}: Astro {ap} {an} | DMC {dp} {dn}")
print("  same NSN:", db.execute("select count(*) from astro_tools a join m22520_tools m on m.mil_pn=a.mil_pn where a.nsn is not null and replace(a.nsn,'-','')=replace(m.nsn,'-','')").fetchone()[0])
print("  xref numbers the QPD lists under another CAGE:", db.execute("select group_concat(mil_pn||' '||astro_pn||' ('||qpd_cage||')', ', ') from astro_tools where qpd_cage is not null and qpd_cage <> '58164'").fetchone()[0])
