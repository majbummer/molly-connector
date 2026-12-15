"""Manufacturer contact part numbers <-> AS39029 (M39029) - only pairs printed side by side in a catalog.
Creates/refreshes table contact_equivalents(mil_pn, maker, maker_pn, source).
Sources:
  Amphenol AMPHS12790 signal contacts data sheet, SAE39029 tables p.6 (the crimp-tool table on p.8 repeats 900045
    for /18-177 and is not used).
  Glenair 'AS39029 QPL and Commercial Contacts' catalog (Military Part / Glenair Part columns; Glenair dash = MIL dash).
  ITT Cannon 38999-Style Series I, II, III catalog, contacts pages."""
import sqlite3, os
SRC = {
 "A": "Amphenol signal contacts data sheet AMPHS12790, SAE39029 contacts tables p.6",
 "G": "Glenair 'AS39029 QPL and Commercial Contacts' catalog (Military Part / Glenair Part columns)",
 "I": "ITT Cannon 38999-Style Series I, II, III catalog, contacts pages (Cannon / AS39029 columns)",
}
AMPH = """106-614 900322|106-615 900323|106-616 900324|106-617 900325|107-620 900317|107-621 900318|107-622 900319|107-623 900320|
17-172 900048|18-177 900049|56-348 900044|56-351 900041|56-352 900040|56-353 900045|57-354 900014|57-357 900011|57-358 900010|
57-359 071315|58-360 900004|58-363 900001|58-364 900000|58-365 900005"""
ITT = """106-614 980-0008-993|106-615 980-0008-994|106-616 980-0008-995|106-617 980-0008-996|107-620 980-0010-032|107-621 980-0010-033|
107-622 980-0010-034|107-623 980-0010-035|56-348 980-0008-870|56-351 980-0008-871|56-352 980-0008-872|56-353 980-0008-873|
57-354 980-0008-874|57-357 980-0008-875|57-358 980-0008-876|57-359 980-0008-877|58-360 980-0008-878|58-363 980-0008-879|
58-364 980-0008-880|58-365 980-0008-881"""
GLEN = """102-558 852-004-12|103-559 852-005-12|106-614 850-006-22|106-615 850-006-20|106-616 850-006-16|106-617 850-006-12|
106-618 850-006-10|107-620 850-007-22|107-621 850-007-20|107-622 850-007-16|107-623 850-007-12|107-624 850-007-10|
113-625 853-003-08|113-626 853-003-08|114-628 853-004-08|114-629 853-004-08|121-663 850-318-23|122-670 850-319-23|
27-210 852-001-12|27-402 852-001-12|27-403 852-001-12|27-404 852-001-12|27-405 852-001-12|27-406 852-001-12|27-407 852-001-12|
27-408 852-001-12|28-211 852-002-12|28-409 852-002-12|28-410 852-002-12|28-411 852-002-12|28-412 852-002-12|28-413 852-002-12|
28-414 852-002-12|28-415 852-002-12|56-348 850-001-22|56-351 850-001-20|56-352 850-001-16|56-353 850-001-12|56-527 850-001-10|
57-354 850-003-22|57-357 850-003-20|57-358 850-003-16|57-359 850-003-12|58-360 850-002-22|58-363 850-002-20|58-364 850-002-16|
58-365 850-002-12|58-528 850-002-10|59-366 852-006-08|60-367 852-007-08|63-368 850-021-20|64-369 850-022-20|75-416 852-003-12|
75-417 852-003-12|75-418 852-003-12|75-419 852-003-12|75-420 852-003-12|75-421 852-003-12|75-422 852-003-12|75-423 852-003-12|
76-424 852-008-16|76-425 852-008-16|76-426 852-008-16|76-427 852-008-16|77-428 852-009-16|77-429 852-009-16|77-430 852-009-16|
77-431 852-009-16|78-432 852-010-16|78-433 852-010-16|78-434 852-010-16|78-435 852-010-16|83-450 850-004-20|83-451 850-004-20|
83-508 850-004-20|84-452 850-005-20|84-453 850-005-20|84-509 850-005-20|87-470 850-023-22|87-471 850-023-22|87-472 850-023-22|
87-473 850-023-22|87-474 850-023-20|87-475 850-023-20|87-476 850-023-20|87-477 850-023-20|87-478 850-023-16|87-479 850-023-16|
87-480 850-023-16|87-481 850-023-16|88-482 850-024-22|88-483 850-024-22|88-484 850-024-22|88-485 850-024-22|88-486 850-024-20|
88-487 850-024-20|88-488 850-024-20|88-489 850-024-20|88-490 850-024-16|88-491 850-024-16|88-492 850-024-16|88-493 850-024-16|
89-494 850-025-22|89-495 850-025-22|89-496 850-025-22|89-497 850-025-22|89-498 850-025-20|89-499 850-025-20|89-500 850-025-20|
89-501 850-025-20|89-502 850-025-16|89-503 850-025-16|89-504 850-025-16|89-505 850-025-16|90-529 853-001-08|91-530 853-002-08"""

def pairs(block):
    for item in block.replace("\n", "").split("|"):
        a, b = item.split(" ")
        yield "M39029/" + a, b

rows = []
rows += [(m, "Amphenol", p, SRC["A"]) for m, p in pairs(AMPH)]
rows += [(m, "ITT Cannon", p, SRC["I"]) for m, p in pairs(ITT)]
rows += [(m, "Glenair", f"{p}-{m.split('-')[1]}", SRC["G"]) for m, p in pairs(GLEN)]   # Glenair dash number = MIL dash number

db = sqlite3.connect(os.path.join(os.path.dirname(__file__), "..", "Data", "connectors.db"))
db.execute("""create table if not exists contact_equivalents (mil_pn text not null, maker text not null, maker_pn text not null,
              source text, primary key (maker, maker_pn))""")
db.execute("create index if not exists ix_ce_mil on contact_equivalents(mil_pn)")
db.execute("delete from contact_equivalents where maker in ('Amphenol', 'ITT Cannon', 'Glenair')")
db.executemany("insert into contact_equivalents values (?,?,?,?)", rows)
db.commit()
have = {r[0] for r in db.execute("select part_number from contacts")}
print("rows", len(rows), "| mil contacts with a contacts-page entry:", len({r[0] for r in rows} & have), "of", len({r[0] for r in rows}))
print("not on contacts page:", sorted({r[0] for r in rows} - have))
