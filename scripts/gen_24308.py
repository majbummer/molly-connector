"""
Rebuild MIL-DTL-24308 (D-subminiature) part numbers from the slash-sheet Table I dash tables.

  python gen_24308.py           -> dry run
  python gen_24308.py --apply   -> hide old MIL-DTL-24308 rows (connectors_unverified), insert sheet-built rows

Sources (all downloaded from ASSIST 2026-12-15):
  MIL-DTL-24308K w/Amd 1 ........ PIN format, classes, Table XIV sheet selection, Appendix A insert arrangements
  /1K /2T /3J /4P /5M /6R /7J /8R /9H /23H .... Table I dash numbers (scripts/m24308-dash-tables.json),
                                                 finish lists, shell details, mating sheets, inactive-for-new-design notes
PIN = M24308/<sheet>-<dash>[finish]. Finish suffix only for classes G and N; classes D, M, H, K take no suffix.
Not built: /24 (PCB plug) and /25-/41 - sheets not on file.
"""
import sqlite3, sys, os, json, re
from collections import Counter

HERE = os.path.dirname(os.path.abspath(__file__))
DB = os.path.join(HERE, "..", "Data", "connectors.db")
APPLY = "--apply" in sys.argv
SPEC = "MIL-DTL-24308"
DASH = json.load(open(os.path.join(HERE, "m24308-dash-tables.json")))

# Appendix A, table A-I: (shell, arrangement) -> (count, contact size)
APP = {(1, 1): (9, "20"), (1, 2): (15, "22D"), (2, 1): (15, "20"), (2, 2): (26, "22D"), (3, 1): (25, "20"), (3, 2): (44, "22D"),
       (4, 1): (37, "20"), (4, 2): (62, "22D"), (5, 1): (50, "20"), (5, 2): (78, "22D"), (6, 1): (104, "22D")}
FIN = {"A": "Pure electrodeposited aluminum", "F": "Cadmium", "K": "Zinc nickel", "P": "Passivated stainless steel",
       "T": "Nickel fluorocarbon polymer", "Z": "Zinc"}
FIN_G, FIN_N = "AFKPTZ", "AFPZ"
NOSUF = {"D": "Nickel (class D, space)", "M": "Gold (class M, non-magnetic, space)", "H": "Tin (class H, hermetic)", "K": "Nickel (class K, hermetic)"}
CLASS_DESC = {"G": "General purpose", "D": "General purpose, space applications", "N": "Non-magnetic",
              "M": "Non-magnetic, space applications", "H": "Hermetic", "K": "Hermetic (nickel)"}
RIGID = "rigid mount, .125 dia mounting holes"
FLOAT = "floating mounting bushing"
SHEETS = {  # sheet: (type, gender, termination, classes (col a, col b), details, mating sheets, rev)
    1: ("Receptacle", "S", "Solder cup", ("G", "D"), {"A": RIGID, "B": FLOAT, "C": "dual floating mounting bushing"}, [3, 4, 9, 24]),
    2: ("Receptacle", "S", "Crimp", ("G", "D"), {"A": RIGID, "B": FLOAT, "C": "reverse floating mounting bushing", "D": "dual floating mounting bushing"}, [3, 4, 9, 24]),
    3: ("Plug", "P", "Solder cup", ("G", "D"), {"A": RIGID, "B": FLOAT, "D": "dual floating mounting bushing"}, [1, 2, 23]),
    4: ("Plug", "P", "Crimp", ("G", "D"), {"A": RIGID, "B": FLOAT, "D": "dual floating mounting bushing"}, [1, 2, 23]),
    5: ("Receptacle", "S", "Solder cup", ("N", "M"), {"A": RIGID, "B": FLOAT, "C": "dual floating mounting bushing"}, [7, 8, 9, 24]),
    6: ("Receptacle", "S", "Crimp", ("N", "M"), {"A": RIGID, "B": FLOAT, "C": "reverse floating mounting bushing", "D": "dual floating mounting bushing"}, [7, 8]),
    7: ("Plug", "P", "Solder cup", ("N", "M"), {"A": RIGID, "B": FLOAT, "D": "dual floating mounting bushing"}, [5, 6]),
    8: ("Plug", "P", "Crimp", ("N", "M"), {"A": RIGID, "B": FLOAT, "D": "dual floating mounting bushing"}, [5, 6]),
    9: ("Plug", "P", "Solder cup / eyelet (hermetic)", ("H", "K"), {"A": RIGID, "B": "with lockpost"}, [1, 2, 23]),
    23: ("Receptacle", "S", "PCB", ("G", "M", "N", "D"), {}, [3, 4, 6, 24]),
}
INACTIVE_DETAILS = {1: "B", 2: "BC", 3: "B", 4: "B", 5: "B", 6: "BC", 7: "B", 8: "B"}
def rng(a, b): return set(range(a, b + 1))
INACTIVE = {1: rng(12, 16) | rng(45, 49), 2: rng(23, 44) | rng(538, 559) | rng(292, 341) | rng(571, 584) | {509, 510, 515, 621, 622, 627},
            3: rng(12, 16) | rng(34, 38), 4: rng(302, 334) | rng(368, 400), 5: rng(12, 16) | rng(45, 49),
            6: rng(259, 280) | rng(518, 539), 7: rng(12, 16) | rng(34, 38), 8: rng(302, 334) | rng(368, 400)}
PCB_DATA = [((1, 5), ".094", ".030"), ((7, 11), ".125", ".030"), ((13, 17), ".094", ".040"), ((19, 23), ".125", ".040"),
            ((25, 29), ".062", ".030"), ((31, 35), ".094", ".030"), ((37, 41), ".062", ".040"), ((43, 47), ".094", ".040"),
            ((49, 53), ".125", ".030"), ((55, 59), ".125", ".040"), ((61, 65), ".094", ".020"), ((67, 71), ".125", ".020"),
            ((73, 77), ".062", ".020")]
TOOLS = {"20": "M81969/39-01 (plastic tips) or M81969/1-02 (metal tips)", "22D": "M81969/14-01 (plastic tips) or M81969/1-04 (metal tips)"}
SRC = "MIL-DTL-24308K w/Amd 1 + MIL-DTL-24308/{sheet}{rev} Table I (ASSIST, downloaded 2026-12-15)"

def dash(pn): return int(pn.rsplit("-", 1)[1])

# 1. resolve kits to their base connector
base = {}
for r in DASH:
    if r["kind"] in ("std", "nc"):
        base[r["a"]] = r
        base[r["b"]] = r
recs = []
for r in DASH:
    if r["kind"] == "kit":
        b = base[r["base"]]
        recs.append(dict(b, a=r["a"], b=r["b"], kind="kit", kit_of=(r["base"], b["b"] if r["base"] == b["a"] else b["a"])))
    else:
        recs.append(r)

# MIL-DTL-24308/6R prints class M PINs M24308/6-518 to -523 twice: for kits -17 to -22 and for detail B
# connectors -259 to -264 (which the inactive note 6/ also covers). Keep the detail B assignment; the kits'
# class M PIN is left out as ambiguous.
seen = Counter(p for r in recs for p in ((r["pins"].values()) if "pins" in r else (r["a"], r["b"])))
DUP_SKIP = {p for p, n in seen.items() if n > 1}
print("Ambiguous PINs in the sheets (kit copy not built):", sorted(DUP_SKIP))

# 2. expand to part numbers
rows = []
for r in recs:
    sh = r["sheet"]; ctype, gender, term, classes, details, mates, = SHEETS[sh]
    shell = r["shell"]; arr_no = int(r["arr"].split("-")[2])
    count, csize = APP[(shell, arr_no)]
    pins = r["pins"] if sh == 23 else dict(zip(classes, (r["a"], r["b"])))
    for cls, pin in pins.items():
        if pin in DUP_SKIP and r["kind"] == "kit": continue
        n = dash(pin)
        inactive = n in INACTIVE.get(sh, set()) or r.get("detail", "") in INACTIVE_DETAILS.get(sh, "")
        if sh == 23:
            tl = next((t for (lo, hi), *t in PCB_DATA if lo <= dash(pins["G"]) <= hi), None)
            style = f"Receptacle, PCB, {'straight' if r['tail'] == 'Straight' else 'right angle'} tails"
            mount = "PCB"
            extra = f"PCB tails: {r['tail'].lower()}; for board thickness {tl[0]}\", nominal pin diameter {tl[1]}\" (configurations {r['config']}). " if tl else ""
        else:
            d = details[r["detail"]]
            style = f"{ctype}, {term.lower()}, {d}"
            mount = "Panel"
            extra = f"Shell detail {r['detail']} ({d}). "
        if r["kind"] == "kit":
            extra += f"Connector kit: {r['kit_of'][0] if cls in ('G', 'N', 'H') else r['kit_of'][1]} with installation/removal tool {TOOLS[csize]}. "
        elif r["kind"] == "nc":
            extra += "Supplied without contacts. "
        if term == "Crimp":
            contact = r.get("contact") or next((x.get("contact") for x in DASH if x["kind"] == "std" and x["sheet"] == sh and x["shell"] == shell
                                                 and x["arr"] == r["arr"] and x.get("contact", "").startswith("M39029")), None)
            extra += f"Crimp contacts {contact}" + (" (not supplied)" if r["kind"] == "nc" else "") + f"; insertion/removal tool {TOOLS[csize]}. "
        else:
            contact = None
            if sh == 9: extra += f"Contacts: {'solder cup' if r.get('contact') == 'B-4' else 'eyelet'} (Appendix B figure {r.get('contact')}). "
            elif sh != 23: extra += "Solder cup contacts, non-removable (Appendix B). "
        suffixes = FIN_G if cls == "G" else FIN_N if cls == "N" else [""]
        for s in suffixes:
            plating = FIN[s] if s else NOSUF.get(cls, "")
            rows.append(dict(part_number=pin + s, spec=SPEC, series=f"M24308/{sh}", prefix=f"M24308/{sh}",
                connector_type=ctype, shell_style=style, mounting_type=mount, insert_arrangement=r["arr"],
                contact_size=csize, contact_type=gender, contact_count=count, shell_size_letter=None,
                shell_size_numeric=str(shell), keying=None, **{"class": cls}, shell_material=None, shell_plating=plating,
                termination_type=term, environment_type="Non-environmental", shielding=None,
                compatible_contact_sizes=contact, mating_connectors=None,
                notes=(f"Class {cls}: {CLASS_DESC[cls]}. Shell size {shell}, insert arrangement {r['arr']} ({count} x size {csize}). "
                       + extra + ("Inactive for new design. " if inactive else "") + "Built from the slash sheet dash table."),
                verified_source=SRC.format(sheet=sh, rev=r["rev"]),
                _arr=(shell, r["arr"]), _inactive=inactive, _kind=r["kind"], _detail=r.get("detail", "A"), _fin=s, _cls=cls, _sheet=sh))

# 3. mates: per mating sheet, an active standard connector with the same shell/arrangement and a compatible class/finish
CLS_MATE = {"G": "G", "D": "D", "N": "N", "M": "M", "H": "D", "K": "D"}
idx = {}
for x in rows:
    if x["_kind"] == "std" and not x["_inactive"]:
        idx.setdefault((x["_sheet"], x["_arr"], x["_cls"], x["_fin"]), []).append(x)
for x in rows:
    out = []
    for ms in SHEETS[x["_sheet"]][5]:
        if ms not in SHEETS or SHEETS[ms][1] == SHEETS[x["_sheet"]][1]: continue    # opposite gender only
        want_cls = CLS_MATE[x["_cls"]]
        if ms == 9: cand = idx.get((9, x["_arr"], "H", ""), [])
        else:
            if want_cls not in SHEETS[ms][3]: continue
            cand = idx.get((ms, x["_arr"], want_cls, x["_fin"] if want_cls in "GN" else ""), [])
        cand = sorted(cand, key=lambda c: ("ADBC".index(c["_detail"]) if c["_detail"] in "ADBC" else 9, dash(c["part_number"].rstrip("AFKPTZ"))))
        if cand: out.append(cand[0]["part_number"])
    x["mating_connectors"] = "; ".join(out) or None

assert len({x["part_number"] for x in rows}) == len(rows), "duplicate part numbers"
for x in rows:
    assert re.match(r"^M24308/\d+-\d+[AFKPTZ]?$", x["part_number"]), x["part_number"]

con = sqlite3.connect(DB); cur = con.cursor()
cols = [c[1] for c in cur.execute("pragma table_info(connectors)")]
old = cur.execute("select rowid, part_number from connectors where spec=?", (SPEC,)).fetchall()
print(f"Mode: {'APPLY' if APPLY else 'DRY RUN'}\nOld {SPEC} rows to hide: {len(old)}")
print(f"Sheet-built rows: {len(rows):,}  by sheet:", dict(sorted(Counter(x['_sheet'] for x in rows).items())))
print("  inactive for new design:", sum(x["_inactive"] for x in rows))
for pn in ("M24308/1-26F", "M24308/2-3F", "M24308/4-361F", "M24308/23-50F", "M24308/9-10", "M24308/6-502", "M24308/1-1P", "M24308/1-1Z"):
    x = next((r for r in rows if r["part_number"] == pn), None)
    print(f"   {pn:16} ->", "NOT BUILT" if not x else f"{x['shell_style']} | {x['insert_arrangement']} {x['contact_count']}x{x['contact_size']} | mates {x['mating_connectors']}")
if APPLY:
    cur.execute("create index if not exists idx_unverified_pn on connectors_unverified(part_number)")
    cur.executemany(f"insert into connectors_unverified ({','.join(cols)}, hidden_reason) select {','.join(cols)}, ? from connectors where rowid=?",
                    [("replaced by MIL-DTL-24308K slash-sheet rebuild (old rows treated the finish letter as plug/receptacle)", rid) for rid, _ in old])
    cur.executemany("delete from connectors where rowid=?", [(rid,) for rid, _ in old])
    keys = [k for k in rows[0] if not k.startswith("_")]; q = ",".join("?" * len(keys))
    cur.executemany(f"insert into connectors ({','.join(chr(34)+k+chr(34) for k in keys)}) values ({q})", [tuple(x[k] for k in keys) for x in rows])
    for pn in ("M39029/57-354", "M39029/58-360"):
        cur.execute("update contacts set compatible_specs = compatible_specs || ', MIL-DTL-24308 (D-sub high density)' "
                    "where part_number=? and compatible_specs not like '%24308%'", (pn,))
    con.commit(); print("COMMITTED.", cur.execute("select count(*) from connectors where spec=?", (SPEC,)).fetchone()[0], "rows live")
else:
    print("Dry run only - nothing written.")
