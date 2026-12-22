"""Load QPD 'QPL to Manufacturer Designation' listings (QPL-AS22520, QPL-AS81969, QPL-AS39029) into qpd_listings / qpd_makers.
Pulled 2026-12-22 from qpldocs.dla.mil. The QPD report gives only CAGE codes; each CAGE is given the supplier name used for the
same maker part numbers in our QPL supplemental information sheet tables (qpl_39029_pns, m81969_tools) or, for Daniels, the DMC
cross reference (m22520_tools). CAGE codes with no document match are shown as the CAGE code only."""
import sqlite3, os, json, re, collections
here = os.path.dirname(os.path.abspath(__file__))
d = json.load(open(os.path.join(here, "qpd_listings_2026-12-22.json"), encoding="utf-8"))
db = sqlite3.connect(os.path.join(here, "..", "Data", "connectors.db"))
key = lambda s: re.sub(r"[^A-Z0-9]", "", (s or "").upper())
votes = collections.defaultdict(collections.Counter)
known = {}
for mil, sup, mk in db.execute("select mil_pn, supplier, maker_pn from qpl_39029_pns"): known.setdefault((mil, key(mk)), sup)
for mil, sup, mk in db.execute("select mil_pn, supplier, maker_pn from m81969_tools"): known.setdefault((mil, key(mk)), sup)
dmc = {(mil, key(p)) for mil, p in db.execute("select mil_pn, dmc_pn from m22520_tools")}
dmc_votes = collections.Counter()
# The QPD packs alternates into one field: "516-2222-A136-L OR 516-2222-A136", "M39029/112-0-2 or MS3348-0-2"
rows = []
for r in d["rows"]:
    gov = re.split(r"\s+or\s+", r["gov"], flags=re.I)[0].strip()
    for m in re.split(r"\s+OR\s+", r["mfr"], flags=re.I):
        rows.append(dict(qpl=r["qpl"], cage=r["cage"], gov=gov, mfr=m.strip(), raw_gov=r["gov"], raw_mfr=r["mfr"]))
for r in rows:
    s = known.get((r["gov"], key(r["mfr"])))
    if s: votes[r["cage"]][s] += 1
    if (r["gov"], key(r["mfr"])) in dmc: dmc_votes[r["cage"]] += 1
names = {c: v.most_common(1)[0][0] for c, v in votes.items() if v.most_common(1)[0][1] >= 1}
# Daniels' and Astro's own AS22520 cross references name a CAGE only where they match broadly
for c, n in dmc_votes.items():
    if n >= 50 and c not in names: names[c] = "Daniels Manufacturing Corp."
astro = {(r["mil_pn"], key(r["astro_pn"])) for r in json.load(open(os.path.join(here, "astro_tools_2025.json"), encoding="utf-8"))["rows"]}
astro_votes = collections.Counter(r["cage"] for r in rows if (r["gov"], key(r["mfr"])) in astro)
for c, n in astro_votes.items():
    if n >= 50 and c not in names: names[c] = "Astro Tool Corp."
db.execute("drop table if exists qpd_listings"); db.execute("drop table if exists qpd_makers")
db.execute("create table qpd_listings (id integer primary key, qpl text, gov_pn text, cage text, supplier text, mfr_pn text, qpd_text text)")
db.execute("create table qpd_makers (qpl text, cage text, supplier text, listings integer, note text)")
for r in rows:
    db.execute("insert into qpd_listings (qpl, gov_pn, cage, supplier, mfr_pn, qpd_text) values (?,?,?,?,?,?)",
               (r["qpl"], r["gov"], r["cage"], names.get(r["cage"]), r["mfr"],
                None if (r["raw_gov"], r["raw_mfr"]) == (r["gov"], r["mfr"]) else f'{r["raw_mfr"]} = {r["raw_gov"]}'))
makers = d["makers"] + [dict(qpl="QPL-AS22520", cage="56501", rows=0)]
for m in makers:
    db.execute("insert into qpd_makers values (?,?,?,?,?)", (m["qpl"], m["cage"], names.get(m["cage"]), m["rows"],
               "Listed as a supplier on the QPL, but the QPD report shows no part numbers for this CAGE" if m["rows"] == 0 else None))
db.execute("create index ix_qpd_gov on qpd_listings(gov_pn)")
db.commit()
print("qpd_listings:", len(rows), "from", len(d["rows"]), "report lines")
for c in sorted({m["cage"] for m in makers}):
    print(f"  CAGE {c}: {names.get(c, '(no document match)')}  {dict(votes.get(c, {}))} dmc={dmc_votes.get(c,0)} astro={astro_votes.get(c,0)}")
