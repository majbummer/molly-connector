"""Load current NSNs for M22520 / M81969 tools and the status of the NSNs quoted in the Daniels and Astro documents.
Source: DLA PUB LOG FLIS data from the FOIA Electronic Reading Room (REFERENCE.zip 22 Nov 2026, IDENTIFICATION.zip 19 Nov 2026),
filtered in the browser to the NSNs that carry an M22520 / AS22520 / M81969 / AS81969 reference, the Daniels (11851) or
Astro (58164) CAGE, or an NSN quoted in our documents. 'ty' is the TY1/TY2/TY3 marker DLA files with the military number."""
import sqlite3, os, json
here = os.path.dirname(os.path.abspath(__file__))
d = json.load(open(os.path.join(here, "flis_nsn_2026-11.json"), encoding="utf-8"))
db = sqlite3.connect(os.path.join(here, "..", "Data", "connectors.db"))
db.execute("drop table if exists flis_nsn"); db.execute("drop table if exists flis_doc_nsn")
db.execute("create table flis_nsn (id integer primary key, mil_pn text, nsn text, item_name text, ty text, makers text, kit text)")
db.execute("create table flis_doc_nsn (id integer primary key, doc text, mil_pn text, maker_pn text, doc_nsn text, status text, note text)")
db.executemany("insert into flis_nsn (mil_pn, nsn, item_name, ty, makers, kit) values (?,?,?,?,?,?)",
               [(r["mil"], r["nsn"], r["item"], r["ty"], r["makers"], r.get("kit") or None) for r in sorted(d["flis"], key=lambda r: (r["mil"], r["ty"] or "z", r["nsn"]))])
db.executemany("insert into flis_doc_nsn (doc, mil_pn, maker_pn, doc_nsn, status, note) values (?,?,?,?,?,?)",
               [(r["doc"], r["mil"], r["mpn"], r["nsn"], r["status"], r["note"]) for r in d["doc_status"]])
db.execute("create index ix_flis_mil on flis_nsn(mil_pn)"); db.execute("create index ix_flisdoc_mil on flis_doc_nsn(mil_pn)")
db.commit(); print("flis_nsn:", len(d["flis"]), " flis_doc_nsn:", len(d["doc_status"]))
