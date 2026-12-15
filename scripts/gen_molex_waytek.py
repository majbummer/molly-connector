"""
Add Molex Mini-Fit Jr. and Molex MLX housings, terminals and tools - commercial parts.

  python gen_molex_waytek.py           -> dry run
  python gen_molex_waytek.py --apply   -> insert connectors, contacts and contact tooling

Source: Waytek catalog page 90 (Molex Mini-Fit Jr. and Molex MLX 2.13 mm). Only the Molex part numbers are used
(Waytek stock numbers are left out). Only the part numbers printed on that page are listed - Molex makes more sizes.
"""
import sqlite3, sys, os

HERE = os.path.dirname(os.path.abspath(__file__))
DB = os.path.join(HERE, "..", "Data", "connectors.db")
APPLY = "--apply" in sys.argv
SRC = "Waytek catalog p.90, Molex part numbers (commercial part, not mil-spec) - confirm at molex.com"
MFJ, MLX = "Molex Mini-Fit Jr.", "Molex MLX"

rows = []
def add(**kw):
    base = dict(shell_size_letter=None, shell_size_numeric=None, keying="Fully polarized housing", **{"class": None},
                shell_plating=None, environment_type=None, shielding=None, verified_source=SRC)
    base.update(kw); rows.append(base)

# Mini-Fit Jr. (4.20 mm pitch, dual row) - receptacles take female terminals, plugs take male terminals
MFJ_RCPT = {2: "39-01-2020", 4: "39-01-2040", 6: "39-01-2060", 8: "39-01-2080", 10: "39-01-2100"}
MFJ_PANEL = {2: "39-01-2021", 4: "39-01-2041", 8: "39-01-2081"}
MFJ_FREE = {2: "39-01-3023", 4: "39-01-3043"}
MFJ_NOTE = ("4.20 mm pitch, dual row. 6/6 nylon, UL 94V-2, -40 to +105 C, 600 VDC, 13 A. Positive locking thumb latch. "
            "Tools: hand crimp tool Molex 63819-0900, extraction tool Molex 11-03-0044. ")
for n, pn in MFJ_RCPT.items():
    mates = [p for d in (MFJ_PANEL, MFJ_FREE) for k, p in d.items() if k == n]
    add(part_number=pn, spec=MFJ, series="Receptacle Housing", prefix="39-01", connector_type="Receptacle",
        shell_style="Receptacle housing (wire-to-wire)", mounting_type="Cable (free hanging)",
        insert_arrangement=f"{n} circuits, dual row ({n // 2} x 2)", contact_size="Mini-Fit Jr.", contact_type="S",
        contact_count=n, shell_material="6/6 nylon", termination_type="Crimp (female terminals 39-00-0039)",
        mating_connectors="; ".join(mates) or None, compatible_contact_sizes="39-00-0039",
        notes=MFJ_NOTE + "Takes female terminals 39-00-0039 (24-18 AWG). Mates with plug housings"
              + ("" if mates else f" ({n} circuit plug housings are not on the source page)") + ".")
for kind, d, mount in (("Panel mount plug housing", MFJ_PANEL, "Panel"), ("Free hanging plug housing", MFJ_FREE, "Cable (free hanging)")):
    for n, pn in d.items():
        add(part_number=pn, spec=MFJ, series="Plug Housing", prefix="39-01", connector_type="Plug",
            shell_style=f"{kind} (wire-to-wire)", mounting_type=mount,
            insert_arrangement=f"{n} circuits, dual row ({n // 2} x 2)", contact_size="Mini-Fit Jr.", contact_type="P",
            contact_count=n, shell_material="6/6 nylon", termination_type="Crimp (male terminals 39-00-0041)",
            mating_connectors=MFJ_RCPT.get(n), compatible_contact_sizes="39-00-0041",
            notes=MFJ_NOTE + "Takes male terminals 39-00-0041 (24-18 AWG). Mates with receptacle housings.")

# MLX 2.13 mm - plug takes socket terminals, cap takes pin terminals (per the page's drawing)
MLX_NOTE = ("Interchangeable and intermateable with industry-standard connectors such as Mate-N-Lok. 600 VDC, 20 A. "
            "Tools: crimp tool Molex 64016-0204 (20-14 AWG pin and socket), extraction tool Molex 11-01-0168. ")
for n in (1, 2, 3, 4, 6, 9, 12, 15):
    plug, cap = f"50-84-1{n:02d}0", f"50-84-2{n:02d}0"
    add(part_number=plug, spec=MLX, series="Plug", prefix="50-84-1", connector_type="Plug",
        shell_style="Plug connector body (wire-to-wire)", mounting_type="Cable (free hanging)",
        insert_arrangement=f"{n} circuit{'s' if n > 1 else ''}", contact_size="MLX", contact_type="S", contact_count=n,
        shell_material="Nylon", termination_type="Crimp (socket terminals 02-08-1002)", mating_connectors=cap,
        compatible_contact_sizes="02-08-1002", notes=MLX_NOTE + "Takes socket terminals 02-08-1002 (20-14 AWG). Mates with cap " + cap + ".")
    add(part_number=cap, spec=MLX, series="Cap", prefix="50-84-2", connector_type="Receptacle",
        shell_style="Cap connector body (wire-to-wire)", mounting_type="Cable (free hanging)",
        insert_arrangement=f"{n} circuit{'s' if n > 1 else ''}", contact_size="MLX", contact_type="P", contact_count=n,
        shell_material="Nylon", termination_type="Crimp (pin terminals 02-08-2004)", mating_connectors=plug,
        compatible_contact_sizes="02-08-2004", notes=MLX_NOTE + "Takes pin terminals 02-08-2004 (20-14 AWG). Mates with plug " + plug + ".")

def contact(pn, size, ctype, gender, lo, hi, specs, crimp, extract, notes):
    return dict(part_number=pn, slash_sheet=None, contact_size=size, contact_type=ctype, gender=gender,
                wire_gauge_min=lo, wire_gauge_max=hi, wire_gauge_range=f"{lo}-{hi}", strip_length_min=None,
                strip_length_max=None, default_strip_length=None, contact_material=None, plating=None, termination="Crimp",
                compatible_specs=specs, crimper_tool=crimp, positioner=None, locator=None, inserter_tool=None,
                extractor_tool=extract, tool_family="Molex", notes=notes + " Source: Waytek catalog p.90 (Molex part numbers). Commercial part.")
CONTACTS = [
    contact("39-00-0039", "Mini-Fit Jr.", "S", "Socket", 18, 24, "Molex Mini-Fit Jr. receptacle housings (39-01-20x0)",
            "Molex 63819-0900", "Molex 11-03-0044", "Mini-Fit Jr. female terminal."),
    contact("39-00-0041", "Mini-Fit Jr.", "P", "Pin", 18, 24, "Molex Mini-Fit Jr. plug housings (39-01-20x1, 39-01-30x3)",
            "Molex 63819-0900", "Molex 11-03-0044", "Mini-Fit Jr. male terminal."),
    contact("02-08-1002", "MLX", "S", "Socket", 14, 20, "Molex MLX plug bodies (50-84-1xx0)",
            "Molex 64016-0204", "Molex 11-01-0168", "MLX socket terminal."),
    contact("02-08-2004", "MLX", "P", "Pin", 14, 20, "Molex MLX cap bodies (50-84-2xx0)",
            "Molex 64016-0204", "Molex 11-01-0168", "MLX pin terminal."),
]
TOOLS = [dict(mapping_key=f"{c['contact_size']}|{c['contact_type']}", contact_part_number=c["part_number"],
              contact_size=c["contact_size"], contact_type=c["contact_type"], wire_gauge_range=c["wire_gauge_range"],
              crimper_tool=c["crimper_tool"], positioner=None, locator=None, inserter_tool=None,
              extractor_tool=c["extractor_tool"], tool_family="Molex", notes=c["notes"]) for c in CONTACTS]

assert len({r["part_number"] for r in rows}) == len(rows)
con = sqlite3.connect(DB); cur = con.cursor()
clash = cur.execute(f"select part_number, spec from connectors where part_number in ({','.join('?' * len(rows))})",
                    [r["part_number"] for r in rows]).fetchall()
print(f"Mode: {'APPLY' if APPLY else 'DRY RUN'}\nConnectors: {len(rows)}  contacts: {len(CONTACTS)}  tooling rows: {len(TOOLS)}")
print("Already in the database:", clash or "none")
for r in rows[:3] + rows[-2:]: print("  ", r["part_number"], "|", r["spec"], "|", r["shell_style"], "| mates", r["mating_connectors"])
if APPLY:
    def ins(table, data, verb):
        ks = list(data[0]); q = ",".join("?" * len(ks))
        cur.executemany(f"{verb} into {table} ({','.join(chr(34)+k+chr(34) for k in ks)}) values ({q})", [tuple(d[k] for k in ks) for d in data])
    ins("connectors", [r for r in rows if r["part_number"] not in {c[0] for c in clash}], "insert")
    ins("contacts", CONTACTS, "insert or replace"); ins("contacts_tools", TOOLS, "insert or replace")
    con.commit(); print("COMMITTED.")
else:
    print("Dry run only - nothing written.")
