"""
Build Samtec mini mate (2.54 mm / .100" pitch) part numbers - first commercial (non mil-spec) family.

  python gen_samtec_minimate.py           -> dry run
  python gen_samtec_minimate.py --apply   -> insert connectors, contacts and contact tooling

Sources (Samtec ordering pages; Samtec may change them without notice):
  IPD1 + CC79L/R ............ F-226 mini mate wire to board assembly/components (Rev 16JUN26)
  IPM1 + T1M74-L/R .......... F-226 supplement, MMTD/IPM1 wire to board components & tooling
  IPR1 ...................... F-226 supplement, MRTD/IPR1 wire to board panel mount cables
  IPL1 ...................... F-226 mini mate wire to board terminal
  IPT1 / IPS1 ............... F-226 isolated power systems (Rev 20AUG26)
Standard sizes only. Cable assemblies (MMSD, MMTD, MRTD ...) have a free length field, so they are
decoded by PartNumberDecoder rather than listed.
"""
import sqlite3, sys, os

HERE = os.path.dirname(os.path.abspath(__file__))
DB = os.path.join(HERE, "..", "Data", "connectors.db")
APPLY = "--apply" in sys.argv
SPEC = "Samtec Mini Mate"
SRC_226 = "Samtec catalog F-226 mini mate ordering information (commercial part, not mil-spec) - confirm at samtec.com"
SRC_PWR = "Samtec catalog F-226 Rev 20AUG26 isolated power systems (commercial part, not mil-spec) - confirm at samtec.com"

SIZES = ["02", "03", "04", "05", "06", "08", "10", "12", "15", "16", "20", "25"]
IPR_SIZES = ["02", "03", "04", "05", "06", "08", "10", "12", "15"]
PWR_SIZES = ["05", "10", "15", "20", "25"]
ROWS = {"S": (1, "single row"), "D": (2, "double row")}
PLATE = {"F": "Gold flash on contact, matte tin on tail", "L": '10 µ" (0.25 µm) gold on contact, matte tin on tail'}

def arr(n, rows): return f"{int(n)} per row x {rows} row{'s' if rows > 1 else ''}"
def numbering(n, rows):
    n = int(n)
    return (f"Position numbering (Samtec drawing): row 1 = 01-{n:02d}, row 2 = {n+1:02d}-{2*n:02d}. "
            if rows == 2 else f"Positions 01-{n:02d} in one row. ")

rows_out = []
def add(**kw):
    base = dict(spec=SPEC, shell_size_letter=None, shell_size_numeric=None, **{"class": None},
                shell_plating=None, environment_type=None, shielding=None, compatible_contact_sizes=None)
    base.update(kw); rows_out.append(base)

# IPD1 - crimp socket housing (cable end of MMSD/MMSS); CC79 socket contacts
for n in SIZES:
    for r, (nr, rdesc) in ROWS.items():
        for k in ("", "-K"):
            for m in ("", "-M"):
                pn = f"IPD1-{n}-{r}{k}{m}"
                mates = [f"IPL1-1{n}-01-L-{r}{k}", f"IPL1-1{n}-02-L-{r}{k}", f"IPM1-{n}-{r}"]
                if r == "D" and n in IPR_SIZES: mates.append(f"IPR1-{n}-D")
                add(part_number=pn, series="IPD1", prefix="IPD1", connector_type="Cable Housing",
                    shell_style="Socket housing, crimp (cable end of MMSD/MMSS assemblies)", mounting_type="Cable",
                    insert_arrangement=arr(n, nr), contact_size="CC79", contact_type="S", contact_count=int(n) * nr,
                    keying="K (keyed polarization)" if k else "None", shell_material="Nylon 66 insulator",
                    termination_type="Crimp (CC79 socket contacts)", mating_connectors="; ".join(mates),
                    compatible_contact_sizes="CC79",
                    notes=(f".100\" (2.54 mm) pitch, {rdesc}. Latch: {'metal' if m else 'plastic'}. "
                           "Contacts CC79L/CC79R (-2630 = 26-30 AWG, -2024 = 20-24 AWG). Rated 4.8 A (2 pins powered), 275 VAC/389 VDC. "
                           "Board mates IPL1 (does not mate with IPT1). Commercial part, catalog-built part number."),
                    verified_source=SRC_226)

# IPM1 - crimp pin housing (cable end of MMTD/MMTS); T1M74 pin contacts
for n in SIZES:
    for r, (nr, rdesc) in ROWS.items():
        add(part_number=f"IPM1-{n}-{r}", series="IPM1", prefix="IPM1", connector_type="Cable Housing",
            shell_style="Pin housing, crimp (cable end of MMTD/MMTS assemblies)", mounting_type="Cable",
            insert_arrangement=arr(n, nr), contact_size="T1M74", contact_type="P", contact_count=int(n) * nr,
            keying="None", shell_material="Nylon insulator, white", termination_type="Crimp (T1M74 pin contacts)",
            mating_connectors=f"IPD1-{n}-{r}-K; IPD1-{n}-{r}", compatible_contact_sizes="T1M74",
            notes=(f".100\" (2.54 mm) pitch, {rdesc}. " + numbering(n, nr) +
                   "Contacts T1M74-L/T1M74-R (-01 = 26-30 AWG, -02 = 20-24 AWG). Mates with MMSD(T)/MMSS(T) cable ends. "
                   "Commercial part, catalog-built part number."),
            verified_source=SRC_226)

# IPR1 - panel mount pin housing (cable end of MRTD); double row only
for n in IPR_SIZES:
    add(part_number=f"IPR1-{n}-D", series="IPR1", prefix="IPR1", connector_type="Cable Housing",
        shell_style="Pin housing, panel mount, crimp (cable end of MRTD assemblies)", mounting_type="Panel",
        insert_arrangement=arr(n, 2), contact_size="T1M74", contact_type="P", contact_count=int(n) * 2,
        keying="None", shell_material="Nylon insulator", termination_type="Crimp (T1M74 pin contacts)",
        mating_connectors=f"IPD1-{n}-D-K; IPD1-{n}-D",  compatible_contact_sizes="T1M74",
        notes=(".100\" (2.54 mm) pitch, double row. " + numbering(n, 2) +
               "Panel thickness .0329-.0897\" (0.84-2.28 mm). Contacts T1M74-L/T1M74-R. Mates with MMSD(T) cable ends. "
               "Commercial part, catalog-built part number."),
        verified_source=SRC_226)

# IPL1 - board terminal (pins), mates with IPD1 cable ends
for n in SIZES:
    for lead, ldesc in (("01", "Through-hole"), ("02", "Surface mount")):
        for plate in PLATE:
            rows_opts = ["S", "D"] + (["SH"] if lead == "02" else [])
            tails = ["", "-RA", "-RE1"] if lead == "01" else [""]
            packs = ["", "-TR", "-FR"] if lead == "02" else [""]
            for r in rows_opts:
                nr = 2 if r == "D" else 1
                for t in tails:
                    for k in ("", "-K"):
                        if t == "-RE1" and not k: continue          # -K is a required callout with -RE1
                        for p in packs:
                            pn = f"IPL1-1{n}-{lead}-{plate}-{r}{t}{k}{p}"
                            style = {"": "Vertical", "-RA": "Right-angle", "-RE1": "Right-angle, elevated"}[t]
                            if r == "SH": style = "Single row horizontal"
                            mate_row = "S" if r in ("S", "SH") else "D"
                            add(part_number=pn, series="IPL1", prefix="IPL1", connector_type="Board Header",
                                shell_style=f"Terminal (pin) header, {style}", mounting_type=f"PCB, {ldesc}",
                                insert_arrangement=arr(n, nr), contact_size=None, contact_type="P",
                                contact_count=int(n) * nr, keying="K (keyed polarization)" if k else "None",
                                shell_material="Natural LCP insulator", shell_plating=PLATE[plate],
                                termination_type=f"PCB {ldesc.lower()}",
                                mating_connectors=f"IPD1-{n}-{mate_row}{k}; IPD1-{n}-{mate_row}{k}-M",
                                notes=(f".100\" (2.54 mm) pitch. Plating: {PLATE[plate]}. "
                                       + ("Packaging: tape & reel with polyimide pick & place pad. " if p == "-TR" else
                                          "Packaging: full reel tape & reel with polyimide pick & place pad. " if p == "-FR" else "")
                                       + "Rated 4.8 A per pin (2 pins powered, 20 AWG), 275 VAC/389 VDC, -55 to +125 C. "
                                       "Cable mates MMSD/MMSS/MMSDT/MMSST (IPD1 housing). Commercial part, catalog-built part number."),
                                verified_source=SRC_226)

# IPT1 (terminal strip) / IPS1 (socket strip) - isolated power board-to-board set, double row
LEADS = ["01", "02", "03", "04", "05", "06", "07", "08", "09"]
for n in PWR_SIZES:
    cnt = int(n) * 2
    ipt = []
    for lead in LEADS: ipt.append((f"IPT1-1{n}-{lead}-L-D", "Through-hole, vertical", f"lead style -{lead}"))
    ipt.append((f"IPT1-1{n}-01-L-D-RA", "Through-hole, right-angle", "lead style -01"))
    for a in ("", "-A", "-LC"):
        for k in ("", "-K"):
            for p in ("", "-TR", "-FR"):
                ipt.append((f"IPT1-1{n}-01-L-D-VS{a}{k}{p}", "Surface mount, vertical", "lead style -01"))
    for pn, style, ls in ipt:
        add(part_number=pn, series="IPT1", prefix="IPT1", connector_type="Board Header",
            shell_style=f"Shrouded power terminal strip (pins), {style}", mounting_type="PCB",
            insert_arrangement=arr(n, 2), contact_size=None, contact_type="P", contact_count=cnt, keying="None",
            shell_material="Black LCP insulator", shell_plating=PLATE["L"], termination_type=style.split(",")[0],
            mating_connectors=f"IPS1-1{n}-01-L-D; IPS1-1{n}-01-L-D-VS; IPS1-1{n}-01-L-D-RA",
            notes=(f".100\" (2.54 mm) pitch, double row, individually shrouded contacts. {ls.capitalize()} (sets mated height). "
                   "Options: -A alignment pin, -LC locking clip, -K pick & place pad, -TR/-FR tape & reel (-VS only). "
                   "6.2 A (2 pins powered), 700 VAC/990 VDC, -55 to +125 C. Board mate IPS1. Commercial part, catalog-built part number."),
            verified_source=SRC_PWR)
    ips = [(f"IPS1-1{n}-01-L-D", "Through-hole, vertical"), (f"IPS1-1{n}-01-L-D-RA", "Through-hole, right-angle")]
    for lc in ("", "-LC"):
        for k in ("", "-K"):
            for p in ("", "-TR", "-FR"):
                ips.append((f"IPS1-1{n}-01-L-D-VS{lc}{k}{p}", "Surface mount, vertical"))
    for pn, style in ips:
        add(part_number=pn, series="IPS1", prefix="IPS1", connector_type="Board Header",
            shell_style=f"Shrouded power socket strip, {style}", mounting_type="PCB",
            insert_arrangement=arr(n, 2), contact_size=None, contact_type="S", contact_count=cnt, keying="None",
            shell_material="Black LCP insulator", shell_plating=PLATE["L"], termination_type=style.split(",")[0],
            mating_connectors=f"IPT1-1{n}-01-L-D; IPT1-1{n}-01-L-D-VS; IPT1-1{n}-01-L-D-RA",
            notes=(".100\" (2.54 mm) pitch, double row, individually shrouded contacts. "
                   "Options: -LC locking clip, -K pick & place pad, -TR/-FR tape & reel (-VS only). "
                   "6.2 A (2 pins powered), 700 VAC/990 VDC, -55 to +125 C. Board mate IPT1. Commercial part, catalog-built part number."),
            verified_source=SRC_PWR)

# Contacts + tooling
CONTACTS = []
for series, reel in (("CC79L", "loose"), ("CC79R", "full reel, 12,000 per reel")):
    for wg, (lo, hi) in (("2630", (26, 30)), ("2024", (20, 24))):
        for pl in PLATE:
            CONTACTS.append(dict(part_number=f"{series}-{wg}-01-{pl}", slash_sheet=None, contact_size="CC79", contact_type="S",
                gender="Socket", wire_gauge_min=lo, wire_gauge_max=hi, wire_gauge_range=f"{lo}-{hi}",
                strip_length_min=None, strip_length_max=None, default_strip_length=None,
                contact_material="Phosphor bronze", plating=PLATE[pl].replace("matte tin", "tin"), termination="Crimp",
                compatible_specs="Samtec Mini Mate IPD1 (MMSD/MMSS)", crimper_tool="CAT-HT-179-2030-13",
                positioner=None, locator=None, inserter_tool=None, extractor_tool="CAT-EX-179-01", tool_family="Samtec CAT-179",
                notes=(f"Samtec mini mate socket contact, {reel}. Hand tool CAT-HT-179-2030-13 (20-30 AWG); mini applicator "
                       f"CAT-MC-179-{wg}-XX-01. Extraction tool CAT-EX-179-01. Source: Samtec F-226. Commercial part.")))
for series, reel in (("T1M74-L", "loose"), ("T1M74-R", "full reel, 15,300 per reel")):
    for wg, (lo, hi), app in (("01", (26, 30), "2630"), ("02", (20, 24), "2024")):
        for pl in PLATE:
            CONTACTS.append(dict(part_number=f"{series}-{wg}-{pl}", slash_sheet=None, contact_size="T1M74", contact_type="P",
                gender="Pin", wire_gauge_min=lo, wire_gauge_max=hi, wire_gauge_range=f"{lo}-{hi}",
                strip_length_min=None, strip_length_max=None, default_strip_length=None,
                contact_material="Phosphor bronze", plating=("Gold flash on contact" if pl == "F" else '10 µ" (0.25 µm) gold on contact'),
                termination="Crimp", compatible_specs="Samtec Mini Mate IPM1, IPR1 (MMTD/MMTS, MRTD)",
                crimper_tool="CAT-HT-174-2030-13", positioner=None, locator=None, inserter_tool=None,
                extractor_tool="CAT-EX-74-01", tool_family="Samtec CAT-174",
                notes=(f"Samtec mini mate pin contact, {reel}. Hand tool CAT-HT-174-2030-13 (20-30 AWG); mini applicator "
                       f"CAT-MC-174-{app}-XX-01. Extraction tool CAT-EX-74-01. Source: Samtec F-226 supplements. Commercial part.")))
TOOLS = [
    dict(mapping_key="CC79|S", contact_part_number="CC79L-2630-01-L (26-30 AWG) / CC79L-2024-01-L (20-24 AWG)", contact_size="CC79",
         contact_type="S", wire_gauge_range="20-30", crimper_tool="CAT-HT-179-2030-13", positioner=None, locator=None,
         inserter_tool=None, extractor_tool="CAT-EX-179-01", tool_family="Samtec CAT-179",
         notes="Mini applicators CAT-MC-179-2024-XX-01 / CAT-MC-179-2630-XX-01. Source: Samtec F-226."),
    dict(mapping_key="T1M74|P", contact_part_number="T1M74-L-01-L (26-30 AWG) / T1M74-L-02-L (20-24 AWG)", contact_size="T1M74",
         contact_type="P", wire_gauge_range="20-30", crimper_tool="CAT-HT-174-2030-13", positioner=None, locator=None,
         inserter_tool=None, extractor_tool="CAT-EX-74-01", tool_family="Samtec CAT-174",
         notes="Mini applicators CAT-MC-174-2024-XX-01 / CAT-MC-174-2630-XX-01. Source: Samtec F-226 supplements."),
]

assert len({r["part_number"] for r in rows_out}) == len(rows_out), "duplicate part numbers"
con = sqlite3.connect(DB); cur = con.cursor()
have = {r[0] for r in cur.execute("select part_number from connectors where spec=?", (SPEC,))}
new = [r for r in rows_out if r["part_number"] not in have]
from collections import Counter
print(f"Mode: {'APPLY' if APPLY else 'DRY RUN'}\nConnectors {len(rows_out):,} (new {len(new):,}):", dict(Counter(r['series'] for r in rows_out)))
print(f"Contacts {len(CONTACTS)}, tooling rows {len(TOOLS)}")
for pn in ("IPD1-08-D-K-M", "IPM1-08-D", "IPR1-06-D", "IPL1-110-01-L-D-K", "IPL1-110-01-L-D-RE1", "IPT1-110-01-L-D-VS-A-K-TR", "IPS1-110-01-L-D-VS-LC"):
    print("  ", pn, "->", "built" if any(r["part_number"] == pn for r in rows_out) else "NOT BUILT")
if APPLY:
    def ins(table, rows, verb="insert or ignore"):
        ks = list(rows[0]); q = ",".join("?" * len(ks))
        cur.executemany(f"{verb} into {table} ({','.join(chr(34)+k+chr(34) for k in ks)}) values ({q})", [tuple(r[k] for k in ks) for r in rows])
    ins("connectors", new); ins("contacts", CONTACTS, "insert or replace"); ins("contacts_tools", TOOLS, "insert or replace")
    con.commit()
    print("COMMITTED.", cur.execute("select count(*) from connectors where spec=?", (SPEC,)).fetchone()[0], "Samtec rows live")
else:
    print("Dry run only - nothing written.")
