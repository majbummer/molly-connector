"""Load NSNs for military part numbers (M39029 contacts, M85049/MS3057 backshells, M24308, D38999/MS274xx, M83723,
MS 26482 and MS 5015 connectors) from DLA PUB LOG FLIS data (REFERENCE.zip 22 Nov 2026, IDENTIFICATION.zip 19 Nov 2026),
filtered in the browser. For contacts every part number filed on each NSN is kept (flis_contact_refs).
cage_status is FLIS's CAGE status code for the reference as delivered."""
import sqlite3, os, json, re, collections
here = os.path.dirname(os.path.abspath(__file__))
d = json.load(open(os.path.join(here, "flis_pn_nsn_2026-11.json"), encoding="utf-8"))
db = sqlite3.connect(os.path.join(here, "..", "Data", "connectors.db"))
for t in ("flis_pn_nsn", "flis_contact_refs", "cage_names"): db.execute(f"drop table if exists {t}")
db.execute("create table flis_pn_nsn (id integer primary key, pn text, nsn text, item_name text, family text, cage_status text, pn_key text)")
db.execute("create table flis_contact_refs (id integer primary key, nsn text, ref text, cage text, cage_status text)")
db.execute("create table cage_names (cage text primary key, name text)")
# keep only electrical connector / contact / accessory classes (59xx): a reference number can coincide with an unrelated item
# Backshell sheets also cover gaskets, dust caps, bushings and grommets (classes 5330, 5340, 5365, 5325).
# MS hose/hardware standards share the MS274xx number range with 38999 connectors, so other classes are dropped.
ok = lambda r: r[1].startswith("59") or (r[3] == "backshell" and (r[1][:4] in ("5330", "5340", "5365", "5325") or "BACKSHELL" in r[2] or "CONNECTOR" in r[2]))
keep = [r for r in d["pn_nsn"] if ok(r)]
dropped = [r for r in d["pn_nsn"] if not ok(r)]
print("dropped (not class 59xx):", len(dropped), dropped[:8])
d["pn_nsn"] = keep
# pn_key: letters, digits and slashes only, so "MS3106A-14S-6P" in DLA's records matches our MS3106A14S-6P
# Only for families where dashes are punctuation; in slash-dash numbers (M24308/2-1 vs M24308/21, M39029, M85049) the dash matters.
pk = lambda r: re.sub(r"[^A-Z0-9/]", "", r[0].upper()) if r[3] in ("ms5015", "ms26482", "d38999", "m83723") else None
db.executemany("insert into flis_pn_nsn (pn, nsn, item_name, family, cage_status, pn_key) values (?,?,?,?,?,?)", [r + [pk(r)] for r in d["pn_nsn"]])
db.executemany("insert into flis_contact_refs (nsn, ref, cage, cage_status) values (?,?,?,?)",
               [(n, r, c, s) for n, refs in d["contact_refs"].items() for r, c, s in refs])
names = {}
for c, s in db.execute("select cage, supplier from qpd_makers where supplier is not null"): names.setdefault(c, s)
for c, s in db.execute("select distinct cage, supplier from qpl_24308"): names.setdefault(c, s)
names.update({"11851": "Daniels Manufacturing", "58164": "Astro Tool Corp.", "81349": "DoD specification", "96906": "DoD MS standard", "0U583": "SAE (AS specification)"})
db.executemany("insert into cage_names values (?,?)", names.items())
db.execute("create index ix_flispn on flis_pn_nsn(pn)"); db.execute("create index ix_flispnkey on flis_pn_nsn(pn_key)"); db.execute("create index ix_fliscref on flis_contact_refs(nsn)")
db.commit()
print("flis_pn_nsn:", len(d["pn_nsn"]), " flis_contact_refs:", sum(len(v) for v in d["contact_refs"].values()), " cage names:", len(names))
# coverage
fam = collections.defaultdict(set)
for pn, nsn, item, f, st in d["pn_nsn"]: fam[f].add(pn)
for f, pns in sorted(fam.items()):
    if f == "contact":
        have = {p for (p,) in db.execute("select part_number from contacts")}
    elif f == "backshell":
        have = set()
    else:
        have = set()
        for i in range(0, len(pns), 900):
            chunk = list(pns)[i:i+900]
            have |= {p for (p,) in db.execute(f"select part_number from connectors where part_number in ({','.join('?'*len(chunk))})", chunk)}
    print(f"  {f:10} FLIS part numbers {len(pns):6}  in our database {len(pns & have):6}")
# contact cross-check: maker part numbers we list as equivalent to one M39029 that DLA files on a different M39029's NSN
key = lambda s: re.sub(r"[^A-Z0-9]", "", (s or "").upper())
nsn_mil = collections.defaultdict(set)
for pn, nsn, item, f, st in d["pn_nsn"]:
    if f == "contact": nsn_mil[nsn].add(pn)
ref_mil = collections.defaultdict(set)
for nsn, refs in d["contact_refs"].items():
    for r, c, s in refs: ref_mil[key(r)] |= nsn_mil[nsn]
bad = []
for mil, maker, mpn, src in db.execute("select mil_pn, maker, maker_pn, source from contact_equivalents"):
    m = ref_mil.get(key(mpn))
    if m and mil not in m: bad.append((mil, maker, mpn, sorted(m)))
print("  contact equivalents that DLA files under a different M39029:", len(bad))
for b in bad[:40]: print("   ", b)
