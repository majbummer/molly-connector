"""
Add MIL-DTL-24308/24 (PCB plugs), /27 (IDC receptacles) and /28 (IDC plugs) to the connectors table, in the same row format as gen_24308.py,
and link mates both ways. Existing rows of other sheets are only touched to append a /24 or /28 mate.

  python add_24308_24_28.py           -> dry run
  python add_24308_24_28.py --apply   -> write

Sources: MIL-DTL-24308/24H w/Amendment 5 (8 June 2018, ASSIST) Table I, figure 1 application data and finish list;
         MIL-DTL-24308/28E w/Amendment 1 (8 March 2013) Table I, figure 1 notes and finish list;
         MIL-DTL-24308/27E (1 December 2009) Table I, figure 1 notes and finish list (screenshots of the ASSIST copy);
         MIL-DTL-24308K Appendix A for contact counts (same table as gen_24308.py).
/24H lists finishes A, F, K, P, T, Z for classes G and N and says the sheet takes precedence over cited documents (note 11).
"""
import sqlite3, sys, os, re
from collections import Counter
HERE = os.path.dirname(os.path.abspath(__file__))
DB = os.path.join(HERE, "..", "Data", "connectors.db")
APPLY = "--apply" in sys.argv
SPEC = "MIL-DTL-24308"
APP = {(1, 1): (9, "20"), (1, 2): (15, "22D"), (2, 1): (15, "20"), (2, 2): (26, "22D"), (3, 1): (25, "20"), (3, 2): (44, "22D"),
       (4, 1): (37, "20"), (4, 2): (62, "22D"), (5, 1): (50, "20"), (5, 2): (78, "22D")}
FIN = {"A": "Pure electrodeposited aluminum", "F": "Cadmium", "K": "Zinc nickel", "P": "Passivated stainless steel",
       "T": "Nickel fluorocarbon polymer", "Z": "Zinc"}
NOSUF = {"D": "Nickel (class D, space)", "M": "Gold (class M, non-magnetic, space)"}
CLASS_DESC = {"G": "General purpose", "D": "General purpose, space applications", "N": "Non-magnetic", "M": "Non-magnetic, space applications"}
SRC24 = "MIL-DTL-24308/24H w/Amendment 5 (8 June 2018) Table I + MIL-DTL-24308K Appendix A"
SRC28 = "MIL-DTL-24308/28E w/Amendment 1 (8 March 2013) Table I + MIL-DTL-24308K Appendix A"
SRC27 = "MIL-DTL-24308/27E (1 December 2009) Table I + MIL-DTL-24308K Appendix A"
# /24 figure 1 application data: G dash range -> (tail, board thickness, nominal pin dia, M min-max, N min-max, configurations)
APPD = [((1, 5), "Straight", ".094", ".030", ".130-.185", ".027-.033", "1 and 2"), ((7, 11), "Straight", ".125", ".030", ".155-.210", ".027-.033", "1 and 2"),
        ((13, 17), "Straight", ".094", ".040", ".130-.185", ".037-.043", "1 and 2"), ((19, 23), "Straight", ".125", ".040", ".155-.210", ".037-.043", "1 and 2"),
        ((25, 29), "Right angle", ".062", ".030", ".099-.154", ".027-.033", "1 and 3"), ((31, 35), "Right angle", ".094", ".030", ".130-.185", ".027-.033", "1 and 3"),
        ((37, 41), "Right angle", ".062", ".040", ".099-.154", ".037-.043", "1 and 3"), ((43, 47), "Right angle", ".094", ".040", ".130-.185", ".037-.043", "1 and 3"),
        ((49, 53), "Right angle", ".125", ".030", ".155-.210", ".027-.033", "1 and 3"), ((55, 59), "Right angle", ".125", ".040", ".155-.210", ".037-.043", "1 and 3"),
        ((61, 65), "Straight", ".094", ".020", ".130-.185", ".017-.023", "1 and 2"), ((67, 71), "Straight", ".125", ".020", ".275-.320", ".017-.023", "1 and 2"),
        ((73, 77), "Right angle", ".062", ".020", ".099-.154", ".017-.023", "1 and 4")]
rows = []
def add(pn, sheet, cls, shell, arrno, style, mount, term, notes, src, fin, ctype="Plug"):
    count, csize = APP[(shell, arrno)]
    rows.append(dict(part_number=pn + fin, spec=SPEC, series=f"M24308/{sheet}", prefix=f"M24308/{sheet}", connector_type=ctype,
        shell_style=style, mounting_type=mount, insert_arrangement=f"A-{shell}-{arrno}", contact_size=csize, contact_type="P" if ctype == "Plug" else "S",
        contact_count=count, shell_size_letter=None, shell_size_numeric=str(shell), keying=None, **{"class": cls}, shell_material=None,
        shell_plating=FIN[fin] if fin else NOSUF.get(cls, ""), termination_type=term, environment_type="Non-environmental", shielding=None,
        compatible_contact_sizes=None, mating_connectors=None,
        notes=f"Class {cls}: {CLASS_DESC[cls]}. Shell size {shell}, insert arrangement A-{shell}-{arrno} ({count} x size {csize}). " + notes + "Built from the slash sheet dash table.",
        verified_source=src, _sheet=sheet, _cls=cls, _fin=fin, _arr=f"A-{shell}-{arrno}", _dash=int(pn.rsplit("-", 1)[1])))
# /24: G dash 1-77 (groups of five, skipping every sixth), M = 100+, N = 200+, D = 300+
for (lo, hi), tail, board, pin, mdim, ndim, cfg in APPD:
    for i, g in enumerate(range(lo, hi + 1)):
        shell = i + 1; arrno = 2 if g >= 61 else 1
        n = (f"PCB tails: {tail.lower()}; for board thickness {board}\", nominal pin diameter {pin}\", dimension M {mdim}\", N {ndim}\" "
             f"(shell detail configurations {cfg}). 90 degree bracket integral on right angle versions; spacers supplied loose. ")
        if arrno == 2: n += "The sheet calls the mating end \"Size 22\". "
        style = f"Plug, PCB, {'straight' if tail == 'Straight' else 'right angle'} tails"
        for cls, off in (("G", 0), ("M", 100), ("N", 200), ("D", 300)):
            for fin in ("AFKPTZ" if cls in "GN" else [""]):
                add(f"M24308/24-{g + off}", 24, cls, shell, arrno, style, "PCB", "PCB", n, SRC24, fin)
# /28: class G, dash -01 to -04 (printed with a leading zero), shells 1-4, arrangement A-s-1
for shell in range(1, 5):
    n = ("Insulation displacement (IDC) termination for 28 AWG stranded round-conductor flat cable on .050\" (1.27 mm) centers; "
         "mating end contact size 20; contact retention not applicable; height 1.030\" max with strain relief. ")
    for fin in "AFKPTZ":
        add(f"M24308/28-0{shell}", 28, "G", shell, 1, "Plug, IDC (flat cable)", "Panel", "IDC", n, SRC28, fin)
# /27: socket receptacle, dash -01 to -04, shells 1-4 (Z or no suffix = zinc per the sheet; only lettered PINs are built)
for shell in range(1, 5):
    n = ("Insulation displacement (IDC) termination for 28 AWG stranded round-conductor flat cable on .050\" (1.27 mm) centers; "
         "mating end contact size 20; contact retention not applicable; height 1.041\" max with strain relief. The sheet also accepts no finish suffix for zinc. ")
    for fin in "AFKPTZ":
        add(f"M24308/27-0{shell}", 27, "G", shell, 1, "Receptacle, IDC (flat cable)", "Panel", "IDC", n, SRC27, fin, ctype="Receptacle")
assert len({r["part_number"] for r in rows}) == len(rows)

con = sqlite3.connect(DB); cur = con.cursor()
# existing receptacles that these plugs mate with
MATES = {24: [1, 2, 5, 23], 28: [1, 2, 23]}
rec = []
for rid, pn, ser, cls, arr, notes, mates in cur.execute("select rowid, part_number, series, class, insert_arrangement, notes, mating_connectors from connectors where spec=? and series in ('M24308/1','M24308/2','M24308/5','M24308/23')", (SPEC,)):
    m = re.match(r"^M24308/(\d+)-(\d+)([A-Z]?)$", pn)
    rec.append(dict(rid=rid, pn=pn, sheet=int(m.group(1)), dash=int(m.group(2)), fin=m.group(3), cls=cls, arr=arr, mates=mates,
                    inactive="Inactive for new design" in (notes or ""), kit="Connector kit" in (notes or "") or "without contacts" in (notes or ""),
                    detail=(re.search(r"Shell detail (\w)", notes or "") or [None, "A"])[1]))
def best(cands): return sorted(cands, key=lambda c: ("ADBC".find(c["detail"]) % 9, c["dash"]))[0]["pn"] if cands else None
# /27 receptacles mate with /3, /4 (in the database) and /28 (built here); class G only among those sheets
plugs = []
for rid, pn, cls, arr, notes, mates in cur.execute("select rowid, part_number, class, insert_arrangement, notes, mating_connectors from connectors where spec=? and series in ('M24308/3','M24308/4')", (SPEC,)):
    m = re.match(r"^M24308/(\d+)-(\d+)([A-Z]?)$", pn)
    plugs.append(dict(rid=rid, pn=pn, sheet=int(m.group(1)), dash=int(m.group(2)), fin=m.group(3), cls=cls, arr=arr, mates=mates,
                      inactive="Inactive for new design" in (notes or ""), kit="Connector kit" in (notes or "") or "without contacts" in (notes or ""),
                      detail=(re.search(r"Shell detail (\w)", notes or "") or [None, "A"])[1]))
for r in rows:
    if r["_sheet"] != 27: continue
    out = []
    for s in (3, 4):
        c = [x for x in plugs if x["sheet"] == s and x["arr"] == r["_arr"] and x["cls"] == "G" and x["fin"] == r["_fin"] and not x["kit"]]
        pick = best([x for x in c if not x["inactive"]]) or best(c)
        if pick: out.append(pick)
    p28 = next((x["part_number"] for x in rows if x["_sheet"] == 28 and x["_arr"] == r["_arr"] and x["_fin"] == r["_fin"]), None)
    if p28: out.append(p28)
    r["mating_connectors"] = "; ".join(out)
for x in plugs:
    if x["cls"] != "G": continue
    p27 = next((r["part_number"] for r in rows if r["_sheet"] == 27 and r["_arr"] == x["arr"] and r["_fin"] == x["fin"]), None)
    if p27 and p27 not in (x["mates"] or ""): x["_new"] = "; ".join(([x["mates"]] if x["mates"] else []) + [p27])
for r in rows:
    if r["_sheet"] == 27: continue
    out = []
    for s in MATES[r["_sheet"]]:
        c = [x for x in rec if x["sheet"] == s and x["arr"] == r["_arr"] and x["cls"] == r["_cls"] and x["fin"] == r["_fin"] and not x["kit"]]
        # prefer a receptacle that is active for new design; fall back to an inactive one (still a real mate on old drawings)
        pick = best([x for x in c if not x["inactive"]]) or best(c)
        if pick: out.append(pick)
    if r["_sheet"] == 28:
        p27 = next((x["part_number"] for x in rows if x["_sheet"] == 27 and x["_arr"] == r["_arr"] and x["_fin"] == r["_fin"]), None)
        if p27: out.append(p27)
    r["mating_connectors"] = "; ".join(out) or None
# reverse links: one /24 and one /28 mate per receptacle (lowest dash, straight tails first)
upd = []
for x in rec:
    add_m = []
    for sheet in (24, 28):
        if x["sheet"] not in MATES[sheet]: continue
        c = [r for r in rows if r["_sheet"] == sheet and r["_arr"] == x["arr"] and r["_cls"] == x["cls"] and r["_fin"] == x["fin"]]
        if c:
            p = sorted(c, key=lambda r: r["_dash"])[0]["part_number"]
            if p not in (x["mates"] or ""): add_m.append(p)
    if add_m: upd.append(("; ".join(([x["mates"]] if x["mates"] else []) + add_m), x["rid"]))
upd += [(x["_new"], x["rid"]) for x in plugs if "_new" in x]
print(f"Mode: {'APPLY' if APPLY else 'DRY RUN'}  new rows: {len(rows)} by sheet {dict(Counter(r['_sheet'] for r in rows))}; receptacles getting a new mate: {len(upd)}")
for pn in ("M24308/24-50F", "M24308/24-301", "M24308/28-03F", "M24308/27-03F", "M24308/27-01Z"):
    r = next(r for r in rows if r["part_number"] == pn)
    print(f"  {pn:16} {r['shell_style']} | {r['insert_arrangement']} {r['contact_count']}x{r['contact_size']} | {r['shell_plating']} | mates {r['mating_connectors']}")
if APPLY:
    have = {p for (p,) in cur.execute("select part_number from connectors where series in ('M24308/24','M24308/27','M24308/28')")}
    if have: print("Removing", len(have), "earlier /24 /27 /28 rows"); cur.execute("delete from connectors where series in ('M24308/24','M24308/27','M24308/28')")
    keys = [k for k in rows[0] if not k.startswith("_")]
    cur.executemany(f"insert into connectors ({','.join(chr(34)+k+chr(34) for k in keys)}) values ({','.join('?'*len(keys))})", [tuple(r[k] for k in keys) for r in rows])
    cur.executemany("update connectors set mating_connectors=? where rowid=?", upd)
    con.commit(); print("COMMITTED")
# QPL-24308 coverage
try:
    q = {g for (g,) in cur.execute("select distinct gov_pn from qpl_24308 where gov_pn like 'M24308/24-%' or gov_pn like 'M24308/27-%' or gov_pn like 'M24308/28-%'")}
    built = {r["part_number"] for r in rows}
    print(f"QPL /24 /28 part numbers: {len(q)}; built: {len(q & built)}; on the QPL but not on the sheet: {sorted(q - built)}")
except sqlite3.OperationalError as e: print(e)
