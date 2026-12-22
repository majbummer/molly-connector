"""
Build MIL-DTL-38999 Series I MS part numbers (MS27466 etc.).

  python gen_38999_s1.py           -> dry run
  python gen_38999_s1.py --apply   -> insert rows (old invalid Series I/II rows stay hidden in connectors_unverified)

PIN (MIL-C-38999J 3.4.3a; Conesys Series I catalog p.5; TE DEUTSCH 38999 catalog p.20; NASA NEPP Series I & II page):
    MS<sheet> <class> <shell> <finish> <arrangement> <contact> [polarization]     e.g. MS27466T23B35SD
  sheet     27466 front wall mount rcpt, 27467 plug with EMI grounding fingers, 27468 jam nut rcpt,
            27656 rear wall mount rcpt, 27496 front box mount rcpt, 27505 rear box mount rcpt
  class     T = environment resisting with accessory thread (27466/27467/27468/27656)
            E = same as T, not approved for new design (those four sheets); E = box mount, no accessory thread (27496/27505)
  shell     9 11 13 15 17 19 21 23 25 (no leading zero)
  finish    A bright cadmium (inactive for new design), B olive drab cadmium, F electroless nickel
  contact   P/S 500-cycle pin/socket, H/J 1500-cycle pin/socket (A/B less contacts: valid, not rule-built)
  polar.    N normal (omitted), A B C D; B and C not available in shell 9
Arrangements: those shown in the Conesys Series I catalog (pp.19-21) that are also in MIL-STD-1560C;
contact counts and sizes from MIL-STD-1560C. Not built: hermetic sheets (MS27470/27471), space grade (class G),
Series II (MS27472 etc.).
"""
import sqlite3, sys, os, json

HERE = os.path.dirname(os.path.abspath(__file__))
DB = os.path.join(HERE, "..", "Data", "connectors.db")
APPLY = "--apply" in sys.argv
SRC = "Rule-built (QPL-38999 SIS 29 Oct 2026 lists a qualified source for every arrangement, class and finish built): MIL-C-38999J PIN + Conesys and TE Series I catalogs + MIL-STD-1560C arrangement - confirm on MS sheet or QPL"

STD = json.load(open(os.path.join(HERE, "mil-std-1560c-inserts.json")))["arrangements"]
T1560 = {(a["shell"], a["insert"]): a for a in STD if a["series"] == "I/III/IV"}
CATALOG = ["9-35", "9-98", "11-2", "11-4", "11-5", "11-35", "11-98", "11-99", "13-4", "13-8", "13-35", "13-98",
           "15-5", "15-15", "15-18", "15-19", "15-35", "15-97", "17-6", "17-8", "17-26", "17-35", "17-99",
           "19-11", "19-28", "19-30", "19-32", "19-35", "21-11", "21-16", "21-35", "21-39", "21-41", "21-75",
           "23-2", "23-21", "23-32", "23-35", "23-53", "23-55", "25-4", "25-19", "25-24", "25-29", "25-35",
           "25-43", "25-46", "25-61"]
# 21-48 omitted: not a MIL-STD-1560 layout. 25-46: 2 #8 coax + 4 #16 + 40 #20 = 46, checked in MIL-STD-1560C fig. 9.
LETTER = {9: "A", 11: "B", 13: "C", 15: "D", 17: "E", 19: "F", 21: "G", 23: "H", 25: "J"}

SHEETS = {  # sheet: (type, style, mounting, classes)
    "27466": ("Receptacle", "Wall Mount Receptacle, Front Panel Mount", "Panel Wall", "TEP"),
    "27467": ("Plug", "Straight Plug with EMI Grounding Fingers", "Cable", "TEP"),
    "27468": ("Receptacle", "Jam Nut Receptacle", "Panel Jam Nut", "TEP"),
    "27656": ("Receptacle", "Wall Mount Receptacle, Rear Panel Mount", "Panel Wall", "TEP"),
    "27496": ("Receptacle", "Box Mount Receptacle, Front Panel Mount", "Panel Box", "EP"),
    "27505": ("Receptacle", "Box Mount Receptacle, Rear Panel Mount", "Panel Box", "EP"),
}
RCPTS = ["27466", "27468", "27656"]
FINISH = {"A": "Cadmium, Bright (over nickel)", "B": "Cadmium, Olive Drab", "F": "Electroless Nickel", "C": "Anodic, black (non-conductive)"}  # C: qualified per QPL-38999 SIS (Corsair)
CONTACT = {"P": ("P", "S", "500-cycle pin"), "S": ("S", "P", "500-cycle socket"),
           "H": ("P", "J", "1500-cycle pin"), "J": ("S", "H", "1500-cycle socket")}

def class_note(sheet, cls):
    if cls == "P": return "Class P: for potting (inactive for new design for Air Force, MIL-DTL-38999M 6.1.1d); qualified per QPL-38999 SIS."
    if sheet in ("27496", "27505"): return "Class E: environment resisting, box mount, no accessory thread."
    if cls == "T": return "Class T: environment resisting, accessory thread."
    return "Class E: same as class T but not approved for new design (E-nut not included)."

rows = []
for arr in CATALOG:
    shell, ins = (int(x) for x in arr.split("-"))
    a = T1560.get((shell, ins))
    if not a:
        print("  skip", arr, "- not in MIL-STD-1560C"); continue
    sizes = "; ".join(dict.fromkeys(c["size"].split(" ")[0] for c in a["contacts"]))
    keys = [""] + [k for k in "ABCD" if not (shell == 9 and k in "BC")]
    for sheet, (ctype, style, mount, classes) in SHEETS.items():
        for cls in classes:
            for fin, plat in FINISH.items():
                for ct, (pinsock, opp, ctdesc) in CONTACT.items():
                    for key in keys:
                        pn = f"MS{sheet}{cls}{shell}{fin}{ins}{ct}{key}"
                        if sheet == "27467":
                            mates = [f"MS{r}T{shell}{fin}{ins}{opp}{key}" for r in RCPTS]
                        else:
                            mates = [f"MS27467T{shell}{fin}{ins}{opp}{key}"]
                        notes = [class_note(sheet, cls), f"Finish {fin}: {plat}" + (" (inactive for new design)." if fin == "A" else "."),
                                 f"Contacts: {ctdesc}.", "Polarization " + (key if key else "N (normal, omitted)") + "."]
                        if a.get("inactive"): notes.append("Insert arrangement inactive for new design (MIL-STD-1560C).")
                        notes.append("Series I scoop-proof, bayonet coupling. Rule-built part number.")
                        rows.append(dict(part_number=pn, spec="MIL-DTL-38999", series="Series I", prefix=f"MS{sheet}",
                            connector_type=ctype, shell_style=style, mounting_type=mount, insert_arrangement=str(ins),
                            contact_size=sizes, contact_type=pinsock, contact_count=a["total"],
                            shell_size_letter=LETTER[shell], shell_size_numeric=str(shell), keying=key or "N",
                            **{"class": cls}, shell_material="Aluminum", shell_plating=plat, termination_type="Crimp",
                            environment_type="Environment Resisting", shielding="Yes (EMI grounding fingers)" if sheet == "27467" else None,
                            mating_connectors="; ".join(mates), compatible_contact_sizes=sizes,
                            notes=" ".join(notes), verified_source=SRC))

con = sqlite3.connect(DB); cur = con.cursor()
cols = {r[1] for r in cur.execute("pragma table_info(connectors)")}
missing = set(rows[0]) - cols
assert not missing, missing
have = {r[0] for r in cur.execute("select part_number from connectors where part_number like 'MS27%'")}
new = [r for r in rows if r["part_number"] not in have]
assert len({r["part_number"] for r in rows}) == len(rows), "duplicate PNs"
print(f"Mode: {'APPLY' if APPLY else 'DRY RUN'}\nRule set {len(rows):,}; new {len(new):,}; arrangements {len({r['shell_size_numeric']+'-'+r['insert_arrangement'] for r in rows})}")
for pn in ("MS27466T23B35SD", "MS27467T23B35PD", "MS27466E23B35SD", "MS27466T9B35SB", "MS27505E25F35PA", "MS27466T23B35HD"):
    print("  ", pn, "->", "built" if any(r["part_number"] == pn for r in rows) else "NOT BUILT")
if APPLY:
    keys_ = list(rows[0].keys()); q = ",".join("?" * len(keys_))
    cur.executemany(f"insert or ignore into connectors ({','.join(chr(34)+k+chr(34) for k in keys_)}) values ({q})",
                    [tuple(r[k] for k in keys_) for r in new])
    cur.executemany("delete from connectors_unverified where part_number=?", [(r["part_number"],) for r in new])
    con.commit(); print("COMMITTED. Series I live:", cur.execute("select count(*) from connectors where series='Series I' and prefix like 'MS27%'").fetchone()[0])
else:
    print("Dry run only - nothing written.")
