"""
Rebuild Molex Mini-Fit Jr. housings from the Molex sales drawings (replaces the Waytek-only Mini-Fit Jr. rows).

  python gen_molex_minifit.py           -> dry run
  python gen_molex_minifit.py --apply   -> replace the 'Molex Mini-Fit Jr.' connector rows

Sources:
  SD-5557-003 rev K1 (2024-03-04)  Mini-Fit Jr. receptacle housing, dual row, 2-24 ckt (scripts/molex-minifit-tables.json)
  55590020-SD rev A4 (2024-04-18)   Mini-Fit Jr. dual row plug housing WITH EARS, 2-24 ckt
  Waytek catalog p.90               free hanging plug housings 39-01-3023 / 39-01-3043, terminals and tools
Terminals and tools (Molex numbers): female 39-00-0039 (5556), male 39-00-0041 (5558), crimp 63819-0900, extraction 11-03-0044.
"""
import sqlite3, sys, os, json

HERE = os.path.dirname(os.path.abspath(__file__))
DB = os.path.join(HERE, "..", "Data", "connectors.db")
APPLY = "--apply" in sys.argv
SPEC = "Molex Mini-Fit Jr."
T = json.load(open(os.path.join(HERE, "molex-minifit-tables.json")))
MAT = {"": ("Natural", "UL 94V-2"), "BL": ("Black", "UL 94V-2"), "BU": ("Blue", "UL 94V-2"), "RE": ("Red", "UL 94V-2"),
       "YE": ("Yellow", "UL 94V-2"), "GRE": ("Green", "UL 94V-2"), "210": ("Natural", "UL 94V-0"), "400": ("Black", "UL 94V-0")}
TOOLS = "Tools (Molex): hand crimp tool 63819-0900, extraction tool 11-03-0044. "

def numbering(n):
    h = n // 2
    return (f"Circuit numbering per the Molex drawing's circuit size layout: row 1 = 1-{h}, row 2 = {h + 1}-{n}; "
            "numbers are molded on the housing. ") if n > 2 else "Circuits 1 and 2, one per row. "

rcpt = [r for r in T if r["eng"].startswith("5557")]
plug = [r for r in T if r["eng"].startswith("5559")]
def opt(eng): return eng.split("-", 2)[2] if eng.count("-") == 2 else ""

rows = []
def mates_for(n, side):
    pool = plug if side == "R" else rcpt
    pref = sorted([r for r in pool if r["ckts"] == n and not r["consult"]], key=lambda r: ["", "210", "BL", "400"].index(opt(r["eng"])) if opt(r["eng"]) in ("", "210", "BL", "400") else 9)
    out = [r["edp"] for r in pref[:3]]
    if side == "R" and n in (2, 4): out.append(f"39-01-30{n}3")   # Waytek free hanging plugs 39-01-3023 / -3043
    return out

for r in rcpt:
    n, o = r["ckts"], opt(r["eng"])
    color, ul = MAT[o]
    mates = mates_for(n, "R")
    rows.append(dict(part_number=r["edp"], spec=SPEC, series="5557 Receptacle", prefix=r["eng"], connector_type="Receptacle",
        shell_style="Receptacle housing, dual row (wire-to-wire / mates headers)", mounting_type="Cable (free hanging)",
        insert_arrangement=f"{n} circuits, dual row ({max(n // 2, 1)} x 2)" if n > 2 else "2 circuits, dual row (1 x 2)",
        contact_size="Mini-Fit Jr.", contact_type="S", contact_count=n, shell_size_letter=None, shell_size_numeric=None,
        keying="Fully polarized housing", **{"class": None}, shell_material=f"Nylon 6/6, {ul}, {color.lower()}", shell_plating=None,
        termination_type="Crimp (female terminals 39-00-0039)", environment_type=None, shielding=None,
        mating_connectors="; ".join(mates) or None, compatible_contact_sizes="39-00-0039",
        notes=(f"Molex {r['eng']}. 4.20 mm pitch. " + numbering(n) + "Takes Molex female terminals series 5556 / 45750 "
               "(39-00-0039, 24-18 AWG). Mates with plugs series 5559 and 172762 and headers 5566 / 5569. " + TOOLS
               + ("Molex: consult factory for availability. " if r["consult"] else "") + "Commercial part."),
        verified_source="Molex SD-5557-003 rev K1 (2024-03-04) - commercial part, not mil-spec"))

for r in plug:
    n, o = r["ckts"], opt(r["eng"])
    color, ul = MAT[o]
    rows.append(dict(part_number=r["edp"], spec=SPEC, series="5559 Plug", prefix=r["eng"], connector_type="Plug",
        shell_style="Plug housing with mounting ears (panel mount), dual row", mounting_type="Panel (ears; panel 0.8-2.0 mm thick)",
        insert_arrangement=f"{n} circuits, dual row ({max(n // 2, 1)} x 2)" if n > 2 else "2 circuits, dual row (1 x 2)",
        contact_size="Mini-Fit Jr.", contact_type="P", contact_count=n, shell_size_letter=None, shell_size_numeric=None,
        keying="Fully polarized housing", **{"class": None}, shell_material=f"Nylon 6/6, {ul}, {color.lower()}", shell_plating=None,
        termination_type="Crimp (male terminals 39-00-0041)", environment_type=None, shielding=None,
        mating_connectors="; ".join(mates_for(n, "P")) or None, compatible_contact_sizes="39-00-0041",
        notes=(f"Molex {r['eng']}. 4.20 mm pitch. " + numbering(n) + "Takes Molex male terminals series 5558 / 46012 "
               "(39-00-0041, 24-18 AWG). Mates with receptacles series 5557 and 172708. Recommended panel cutout per the drawing; "
               "punch the panel hole in the direction of insertion. " + TOOLS + "Commercial part."),
        verified_source="Molex 55590020-SD rev A4 (2024-04-18) - commercial part, not mil-spec"))

# Waytek free hanging plugs (not on these drawings)
for n, pn in ((2, "39-01-3023"), (4, "39-01-3043")):
    rows.append(dict(part_number=pn, spec=SPEC, series="Free Hanging Plug", prefix="39-01-30", connector_type="Plug",
        shell_style="Free hanging plug housing (wire-to-wire)", mounting_type="Cable (free hanging)",
        insert_arrangement=f"{n} circuits, dual row ({max(n // 2, 1)} x 2)", contact_size="Mini-Fit Jr.", contact_type="P",
        contact_count=n, shell_size_letter=None, shell_size_numeric=None, keying="Fully polarized housing", **{"class": None},
        shell_material="6/6 nylon", shell_plating=None, termination_type="Crimp (male terminals 39-00-0041)",
        environment_type=None, shielding=None, mating_connectors=f"39-01-20{n}0", compatible_contact_sizes="39-00-0041",
        notes="4.20 mm pitch, dual row. Takes male terminals 39-00-0041 (24-18 AWG). Mates with receptacle housings. " + TOOLS
              + "Not on the Molex 5557/5559 drawings - listed by Waytek.",
        verified_source="Waytek catalog p.90, Molex part numbers (commercial part, not mil-spec) - confirm at molex.com"))

assert len({r["part_number"] for r in rows}) == len(rows), "duplicate"

con = sqlite3.connect(DB); cur = con.cursor()
old = cur.execute("select count(*) from connectors where spec=?", (SPEC,)).fetchone()[0]
print(f"Mode: {'APPLY' if APPLY else 'DRY RUN'}\nOld {SPEC} rows: {old} -> new {len(rows)} (5557: {len(rcpt)}, 5559: {len(plug)}, Waytek free hanging: 2)")
for pn in ("39-01-2060", "39-01-2061", "39-01-2066", "39-01-2100", "39-01-2101", "46999-0157", "39-02-7108"):
    x = next((r for r in rows if r["part_number"] == pn), None)
    print("  ", pn, "->", None if not x else f"{x['prefix']} | {x['shell_style']} | {x['shell_material']} | mates {x['mating_connectors']}")
if APPLY:
    cur.execute("delete from connectors where spec=?", (SPEC,))
    ks = list(rows[0]); q = ",".join("?" * len(ks))
    cur.executemany(f"insert into connectors ({','.join(chr(34)+k+chr(34) for k in ks)}) values ({q})", [tuple(r[k] for k in ks) for r in rows])
    cur.execute("update contacts set compatible_specs='Molex Mini-Fit Jr. receptacle housings, series 5557 (female terminal series 5556)' where part_number='39-00-0039'")
    cur.execute("update contacts set compatible_specs='Molex Mini-Fit Jr. plug housings, series 5559 (male terminal series 5558)' where part_number='39-00-0041'")
    con.commit(); print("COMMITTED.")
else:
    print("Dry run only - nothing written.")
