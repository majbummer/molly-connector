"""
Build MIL-DTL-38999 Series II MS part numbers (MS27472 etc.).

  python gen_38999_s2.py           -> dry run
  python gen_38999_s2.py --apply   -> insert rows

PIN (MIL-DTL-38999M w/Amd 2, 1.3a and 1.4; same form as series I):
    MS<sheet> <class> <shell> <finish> <arrangement> <contact> [polarization]     e.g. MS27472T10F35P
  sheets (MIL-DTL-38999M 2.2 / Amphenol, Socapex and ITT Cannon military nomenclature pages):
            27472 wall mount rcpt (front panel), 27497 wall mount rcpt (back panel), 27474 jam nut rcpt,
            27473 straight plug, 27484 straight plug with EMI grounding fingers,
            27499 box mount rcpt (front panel), 27508 box mount rcpt (back panel), 27513 box mount rcpt with grommet
  class     T = environment resisting with accessory thread (wall, jam nut, plug)
            E = environment resisting box mount (no accessory thread); on wall / jam nut / plug sheets E is
                inactive for new design (MIL-DTL-38999M 6.1.1d(2)). Class T is not applicable to 27499/27508/27513
                (ITT Cannon catalog). Not built: G (space grade), P (potting), hermetic sheets, MS27500 90 deg plug.
  shell     8 10 12 14 16 18 20 22 24 (no leading zero, as series I)
  finish    A (inactive for new design), B olive drab cadmium, F electroless nickel (the finishes the Amphenol, Socapex
            and ITT military pages list for crimp series II; other spec finishes are not built)
  contact   P / S (500-cycle). A / B less contacts are valid but not rule-built.
  polar.    N normal (omitted), A B C D; shell 8 has A and D only (Amphenol Series II keying table)
Arrangements: MIL-STD-1560C series II arrangements (27599-only layouts excluded) that also appear in an
Amphenol, Socapex or ITT Cannon series II arrangement table. Contact counts and sizes from MIL-STD-1560C,
checked figure by figure against the standard (all 64 series II arrangements match).
"""
import sqlite3, sys, os, json

HERE = os.path.dirname(os.path.abspath(__file__))
DB = os.path.join(HERE, "..", "Data", "connectors.db")
APPLY = "--apply" in sys.argv
SRC = "Rule-built (QPL-38999 SIS 29 Oct 2026 lists a qualified source for every arrangement, class and finish built): MIL-DTL-38999M PIN + Amphenol, Socapex and ITT Cannon series II catalogs + MIL-STD-1560C arrangement - confirm on MS sheet or QPL"
SHEET_SRC = {"27500": "Rule-built: MIL-DTL-38999M PIN + Amphenol JT/LJT catalog 12-090 (JT08RE = MS27500E) + Conesys AE200 datasheet + MIL-STD-1560C arrangement",
             "27472": "Rule-built: MS27472J sheet (classes E, P, T) + MIL-DTL-38999M PIN + MIL-STD-1560C arrangement",
             "27473": "Rule-built: MS27473M sheet (classes E, P, T; inactive for new design) + MIL-DTL-38999M PIN + MIL-STD-1560C arrangement"}

STD = json.load(open(os.path.join(HERE, "mil-std-1560c-inserts.json")))["arrangements"]
T1560 = {(a["shell"], a["insert"]): a for a in STD if a["series"] == "II"}
CATALOG = ["8-6", "8-35", "8-98", "10-5", "10-13", "10-35", "10-98", "10-99", "12-3", "12-4", "12-8", "12-22", "12-35",
           "12-98", "14-5", "14-15", "14-18", "14-35", "14-37", "14-97", "16-6", "16-8", "16-26", "16-35", "16-55", "16-99",
           "18-11", "18-28", "18-30", "18-32", "18-35", "18-53", "18-66", "18-96", "20-1", "20-2", "20-16", "20-35", "20-39",
           "20-41", "22-1", "22-2", "22-21", "22-32", "22-35", "22-53", "22-55", "24-1", "24-2", "24-4", "24-19", "24-24",
           "24-29", "24-35", "24-61"]
# In MIL-STD-1560C series II but in none of the three catalogs (not built): 18-45, 18-67, 20-24, 20-25, 20-27, 22-34,
# 22-36, 22-97, 22-99. 27599-only (not 38999): 8-3, 8-44, 16-42. 16-7 (shielded size 12A) not built.

SHEETS = {  # sheet: (type, style, mounting, classes)
    "27472": ("Receptacle", "Wall Mount Receptacle, Front Panel Mount", "Panel Wall", "TEP"),   # MS27472J: classes E, P, T
    "27497": ("Receptacle", "Wall Mount Receptacle, Back Panel Mount", "Panel Wall", "TEP"),
    "27474": ("Receptacle", "Jam Nut Receptacle", "Panel Jam Nut", "TEP"),
    "27473": ("Plug", "Straight Plug", "Cable", "TEP"),   # MS27473M: classes E, P, T; inactive for new design
    "27484": ("Plug", "Straight Plug with EMI Grounding Fingers", "Cable", "TEP"),
    "27499": ("Receptacle", "Box Mount Receptacle, Front Panel Mount", "Panel Box", "EP"),
    "27508": ("Receptacle", "Box Mount Receptacle, Back Panel Mount", "Panel Box", "EP"),
    "27513": ("Receptacle", "Box Mount Receptacle with Grommet", "Panel Box", "EP"),
    "27500": ("Plug", "Plug with 90 deg Backshell", "Cable", "E"),   # class E only: Amphenol JT08RE (MS27500E), Conesys AE200 (MS27500E14B15PD)
}
PLUGS = ["27473", "27484", "27500"]
RCPT_MATES = [("27472", "T"), ("27497", "T"), ("27474", "T"), ("27499", "E"), ("27508", "E"), ("27513", "E")]
FINISH = {"A": "Cadmium, Bright (over nickel)", "B": "Cadmium, Olive Drab", "F": "Electroless Nickel", "C": "Anodic, black (non-conductive)"}  # C: QPL-38999 SIS, 3-6 qualified sources per sheet
CONTACT = {"P": ("P", "S", "500-cycle pin"), "S": ("S", "P", "500-cycle socket")}

def class_note(sheet, cls):
    if SHEETS[sheet][2] == "Panel Box": return "Class E: environment resisting, box mount, no accessory thread."
    if cls == "T": return "Class T: environment resisting, accessory thread."
    if cls == "P": return "Class P: for potting - includes potting form and short rear spacer grommet (inactive for new design for Air Force, MIL-DTL-38999M 6.1.1d)."
    return "Class E: used with compression (E) nuts; inactive for new design on wall / jam nut / plug types (MIL-DTL-38999M 6.1.1d)."

rows = []
for arr in CATALOG:
    shell, ins = (int(x) for x in arr.split("-"))
    a = T1560[(shell, ins)]
    sizes = "; ".join(dict.fromkeys(c["size"].split(" ")[0] for c in a["contacts"]))
    keys = [""] + [k for k in "ABCD" if not (shell == 8 and k in "BC")]
    for sheet, (ctype, style, mount, classes) in SHEETS.items():
        for cls in classes:
            for fin, plat in FINISH.items():
                for ct, (pinsock, opp, ctdesc) in CONTACT.items():
                    for key in keys:
                        pn = f"MS{sheet}{cls}{shell}{fin}{ins}{ct}{key}"
                        if sheet in PLUGS:
                            mates = [f"MS{r}{c}{shell}{fin}{ins}{opp}{key}" for r, c in RCPT_MATES]
                        else:
                            mates = [f"MS{p}T{shell}{fin}{ins}{opp}{key}" for p in ("27473", "27484")] + [f"MS27500E{shell}{fin}{ins}{opp}{key}"]
                        notes = [class_note(sheet, cls), f"Finish {fin}: {plat}" + (" (inactive for new design)." if fin == "A" else "."),
                                 f"Contacts: {ctdesc}.", "Polarization " + (key if key else "N (normal, omitted)") + "."]
                        if a.get("inactive"): notes.append("Insert arrangement inactive for new design (MIL-STD-1560C).")
                        if sheet == "27473": notes.append("MS27473M (12 July 2002): inactive for new design.")
                        if sheet == "27500": notes.append("MS27500: straight plug with 90 deg backshell; class E per the Amphenol JT/LJT catalog (JT08RE = MS27500E) and the Conesys AE200 datasheet. QPL-38999 SIS (29 Oct 2026): INACTIVE FOR NEW DESIGN - use an MS27473 plug with an MS27507 90 deg elbow (MS27507 is now AS85049/47).")
                        if sheet == "27472": notes.append("MS27472J (2 Feb 2012): reactivated, may be used for new and existing designs.")
                        notes.append("Series II non-scoop-proof, low silhouette, bayonet coupling - see MIL-DTL-38999M 6.1.1a "
                                     "for application cautions (blind mating, scooping). Rule-built part number.")
                        rows.append(dict(part_number=pn, spec="MIL-DTL-38999", series="Series II", prefix=f"MS{sheet}",
                            connector_type=ctype, shell_style=style, mounting_type=mount, insert_arrangement=str(ins),
                            contact_size=sizes, contact_type=pinsock, contact_count=a["total"],
                            shell_size_letter=None, shell_size_numeric=str(shell), keying=key or "N",
                            **{"class": cls}, shell_material="Aluminum", shell_plating=plat, termination_type="Crimp",
                            environment_type="Environment Resisting",
                            shielding="Yes (EMI grounding fingers)" if sheet == "27484" else None,
                            mating_connectors="; ".join(mates), compatible_contact_sizes=sizes,
                            notes=" ".join(notes), verified_source=SHEET_SRC.get(sheet, SRC)))

con = sqlite3.connect(DB); cur = con.cursor()
cols = {r[1] for r in cur.execute("pragma table_info(connectors)")}
missing = set(rows[0]) - cols
assert not missing, missing
assert len({r["part_number"] for r in rows}) == len(rows), "duplicate PNs"
have = {r[0] for r in cur.execute("select part_number from connectors where part_number like 'MS27%'")}
new = [r for r in rows if r["part_number"] not in have]
print(f"Mode: {'APPLY' if APPLY else 'DRY RUN'}\nRule set {len(rows):,}; new {len(new):,}; arrangements {len(CATALOG)}")
for pn in ("MS27472P10F35P", "MS27473P24F61PA", "MS27472T10F35P", "MS27473T18F35S", "MS27513E14B35P", "MS27474T8B35SB", "MS27484T24B61PA", "MS27499E16F26S"):
    print("  ", pn, "->", "built" if any(r["part_number"] == pn for r in rows) else "NOT BUILT")
if APPLY:
    keys_ = list(rows[0].keys()); q = ",".join("?" * len(keys_))
    cur.executemany(f"insert or ignore into connectors ({','.join(chr(34)+k+chr(34) for k in keys_)}) values ({q})",
                    [tuple(r[k] for k in keys_) for r in new])
    cur.executemany("delete from connectors_unverified where part_number=?", [(r["part_number"],) for r in new])
    cur.executemany("update connectors set notes=?, verified_source=? where part_number=?",
                    [(r["notes"], r["verified_source"], r["part_number"]) for r in rows if r["prefix"] in ("MS27472", "MS27473")])
    cur.executemany("update connectors set mating_connectors=? where part_number=?", [(r["mating_connectors"], r["part_number"]) for r in rows])
    con.commit(); print("COMMITTED. Series II live:", cur.execute("select count(*) from connectors where series='Series II' and prefix like 'MS27%'").fetchone()[0])
else:
    print("Dry run only - nothing written.")
