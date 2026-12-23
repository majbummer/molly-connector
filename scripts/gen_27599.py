"""
New family: MIL-DTL-27599 (miniature, high density, quick disconnect bayonet, solder contacts; intermateable with the
matching MIL-DTL-38999 series I / II). Inactive for new design after 7 Dec 1998. Sources (ASSIST):
  MIL-DTL-27599E w/Amendment 1 (31 Jul 2017): PIN 1.1.1, classes P/T 1.3.1c, finishes A/B/T/Z 1.3.1d, contacts P/S,
     polarizing positions figure 7 (normal = no letter; A-D, shells 8 and 9 have A and D only).
  Supplement 1 (28 Apr 2016) sheet list; MS20026F, MS20027F, MS20028G, MS20029G (series I), MS27334E, MS27335E,
     MS27336G, MS27337E (series II), all 31 Aug 2010.
  Arrangements: MIL-STD-1560C (series I: odd shells 9-25, series II: even shells 8-24).
   python gen_27599.py [--apply]
"""
import sqlite3, sys, os, json, re
from collections import Counter
HERE = os.path.dirname(os.path.abspath(__file__)); APPLY = "--apply" in sys.argv
SHEETS = {  # sheet: (series, type, style, mount, classes, finishes, rev, mates)
 "MS20026": ("I", "Receptacle", "Wall Mount Receptacle", "Panel Wall", "T", "ABTZ", "MS20026F", ["MS20027", "MS20028"]),
 "MS20027": ("I", "Plug", "Line (In-Line) Plug", "Cable", "T", "ABTZ", "MS20027F", ["MS20026", "MS20029"]),
 "MS20028": ("I", "Plug", "Straight Plug", "Cable", "T", "ABFTZ", "MS20028G", ["MS20026", "MS20029"]),
 "MS20029": ("I", "Receptacle", "Jam Nut Receptacle", "Panel Jam Nut", "P", "ABTZ", "MS20029G", ["MS20027", "MS20028"]),
 "MS27334": ("II", "Receptacle", "Wall Mount Receptacle, flange", "Panel Wall", "PT", "ABTZ", "MS27334E", ["MS27336"]),
 "MS27335": ("II", "Receptacle", "Box Mount Receptacle, flange", "Panel Box", "T", "ABTZ", "MS27335E", ["MS27336"]),
 "MS27336": ("II", "Plug", "Straight Plug", "Cable", "PT", "ABTZ", "MS27336G", ["MS27334", "MS27335", "MS27337"]),
 "MS27337": ("II", "Receptacle", "Jam Nut Receptacle", "Panel Jam Nut", "PT", "ABTZ", "MS27337E", ["MS27336"]),
}
FIN = {"A": "Bright Cadmium over Nickel (-65 to +150 C)", "B": "Olive Drab Cadmium (-65 to +175 C)",
       "T": "Nickel Fluorocarbon Polymer (-65 to +175 C)", "Z": "Zinc-Nickel (-65 to +175 C)",
       "F": "Electroless Nickel (MS20028G only; not a MIL-DTL-27599E finish)"}
CLS = {"P": "P - for potting (includes potting form)", "T": "T - general duty, pressurized (receptacles)"}
arr = json.load(open(os.path.join(HERE, "mil-std-1560c-inserts.json")))["arrangements"]
def sizes_of(contacts): return "; ".join(dict.fromkeys(c["size"].split(" ")[0] for c in contacts)) or None
rows = []
for a in arr:
    ser = "II" if a["series"] == "II" else "I"
    sh = a["shell"]
    if ser == "I" and sh % 2 == 0: continue
    keys = ["", "A", "D"] if sh in (8, 9) else ["", "A", "B", "C", "D"]
    sz = sizes_of(a["contacts"])
    for ms, (s, ctype, style, mount, classes, fins, rev, mates) in SHEETS.items():
        if s != ser: continue
        for cls in classes:
            for fin in fins:
                for ct in "PS":
                    for key in keys:
                        opp = "S" if ct == "P" else "P"
                        mt = [f"{m}{c}{sh}{fin}{a['insert']}{opp}{key}" for m in mates for c in SHEETS[m][4] if fin in SHEETS[m][5]]
                        rows.append(dict(part_number=f"{ms}{cls}{sh}{fin}{a['insert']}{ct}{key}", spec="MIL-DTL-27599", series=f"Series {ser}",
                            prefix=ms, connector_type=ctype, shell_style=style + (" (scoop-proof)" if ser == "I" else " (low silhouette)"),
                            mounting_type=mount, insert_arrangement=str(a["insert"]), contact_size=sz, contact_type=ct,
                            contact_count=a["total"], shell_size_letter=None, shell_size_numeric=str(sh), keying=key or "N",
                            **{"class": cls}, shell_material="Aluminum", shell_plating=FIN[fin], termination_type="Solder",
                            environment_type="Environment resistant" + (", potting" if cls == "P" else ""), shielding="Yes",
                            mating_connectors="; ".join(mt), compatible_contact_sizes=sz,
                            notes=f"MIL-DTL-27599 is inactive for new design after 7 Dec 1998. Intermateable with MIL-DTL-38999 series {ser}. "
                                  + ("Finish F appears on MS20028G only; MIL-DTL-27599E lists finishes A, B, T and Z. " if fin == "F" else "")
                                  + ("Insert arrangement inactive for new design (MIL-STD-1560C). " if a["inactive"] else "") + "Rule-built part number.",
                            verified_source=f"Rule-built: {rev} (31 Aug 2010) classes and finishes + MIL-DTL-27599E w/Amendment 1 PIN and figure 7 positions + MIL-STD-1560C arrangement"))
con = sqlite3.connect(os.path.join(HERE, "..", "Data", "connectors.db")); cur = con.cursor()
have = {r[0] for r in cur.execute("select part_number from connectors")}
new = [r for r in rows if r["part_number"] not in have]
print("rule set", len(rows), "new", len(new), Counter(r["prefix"] for r in new))
N = lambda s: re.sub(r"[^A-Z0-9/]", "", str(s).upper()); built = {N(r["part_number"]) for r in rows}
fl = [N(p) for (p,) in cur.execute("select distinct pn from flis_pn_nsn where pn like 'MS2002%' or pn like 'MS2733%'")]
miss = [p for p in fl if p not in built]
print("FLIS", len(fl), "matched", len(fl) - len(miss), "unmatched", miss[:40])
if APPLY:
    cols = list(rows[0].keys()); q = ",".join("?" * len(cols))
    cur.executemany(f"insert or ignore into connectors ({','.join(chr(34)+c+chr(34) for c in cols)}) values ({q})", [tuple(r[c] for c in cols) for r in new])
    cur.execute("delete from milspec_reference where spec='MIL-DTL-27599'")
    cur.execute("insert into milspec_reference (spec, common_name, supersedes, superseded_by, description, connector_types, contact_sizes, shell_styles, environment, typical_use, notes, source) values (?,?,?,?,?,?,?,?,?,?,?,?)",
        ("MIL-DTL-27599", "MS20026-MS20029 (Series I), MS27334-MS27337 (Series II)", "MIL-C-27599", None,
         "Miniature, high density, quick disconnect, bayonet coupling circular connectors with fixed solder contacts, in two series: I scoop-proof, II low silhouette. Intermateable with the matching MIL-DTL-38999 series I and II; the two 27599 series do not intermate with each other (1.1, 1.3.1a).",
         "Plugs (straight, line) and receptacles (wall, box, jam nut) (1.3.1b, supplement 1)", "22D, 22M, 22, 20, 16 (figure 6)",
         "Classes P (potting) and T (general duty, pressurized receptacles); finishes A bright cadmium, B olive drab cadmium, T nickel fluorocarbon polymer, Z zinc-nickel (1.3.1c-d)",
         "-65 C to +175 C (finish A to +150 C) (1.2.2, 1.3.1d)", "Inactive for new design after 7 Dec 1998",
         "Insert arrangements per MIL-STD-1560. Polarizing positions A-D (shell 8 and 9: A and D only); no letter for normal (figure 7).",
         "MIL-DTL-27599E w/Amendment 1 (31 Jul 2017) and Supplement 1 (28 Apr 2016) (ASSIST)"))
    con.commit(); print("COMMITTED", len(new))
print([r[1] for r in cur.execute("pragma table_info(milspec_reference)")])
print(cur.execute("select * from milspec_reference where spec like '%26482%'").fetchall())
