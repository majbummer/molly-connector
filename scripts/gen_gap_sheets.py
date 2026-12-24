"""
Connector sheets DLA lists that the database did not have yet, built from the sheets themselves (ASSIST):
  MS3107C (20 Aug 1992)          MIL-C-5015 quick-disconnect plug, solder; classes A (solid shell) and B (split shell),
                                 both cancelled 30 Jun 1992; shells 8S-28 (sheet table; shell 28 added Dec 2026); sheet cancelled 23 Dec 2009
                                 (superseded by SAE-AS31071).
  MS3113J (4 Jun 2009)           MIL-DTL-26482 series 1 hermetic solder-mount receptacle, class H, pin insert only,
                                 shells 8-24; termination/material letter A, B, C or Y (MIL-DTL-26482J 1.2.3);
                                 PIN MS3113H12C10PW. Inactive for new design 10 Jun 1993 (use MS3443).
  MS3114M w/Amd 2 (5 Mar 2024)   class H (figure 2, pin and socket inserts), same PIN form; class H inactive (use MS3449).
  MS3119E w/Amd 2 (3 Apr 2009)   series 1 thru-bulkhead adapter, class E; PIN MS3119E12-3W (no contact style; finish W default).
  MIL-DTL-38999/49B w/Amd 1 (2 Jul 2024)  series IV in-line cable receptacle, breech coupling; classes C F R T W Z
                                 (the sheet also lists X, which MIL-DTL-38999N does not define - not built); shells B-J.
Arrangements: MIL-STD-1651B (5015), MIL-STD-1669A (26482), MIL-STD-1560C (38999).   python gen_gap_sheets.py [--apply]
"""
import sqlite3, sys, os, json, re
from collections import Counter
HERE = os.path.dirname(os.path.abspath(__file__)); APPLY = "--apply" in sys.argv
J = lambda f: json.load(open(os.path.join(HERE, f)))
def sizes_of(contacts): return "; ".join(dict.fromkeys(c["size"].split(" ")[0] for c in contacts)) or None
rows = []
def add(**r): rows.append(r)

# MS3107 (MIL-C-5015 series I quick-disconnect plug)
S3107 = {"8S", "10S", "10SL", "12S", "14S", "16S", "12", "14", "16", "18", "20", "22", "24", "28"}  # MS3107C table runs 8S-28
J1651 = J("mil-std-1651b-arrangements.json")
for key, status in J1651["active"].items():
    shell, ins = key.rsplit("-", 1)
    if shell not in S3107: continue
    det = J1651["details"].get(key) or {}; csz = sizes_of(det["contacts"]) if det.get("contacts") else None
    for cls, desc in (("A", "Solid shell"), ("B", "Split shell")):
        for ct in "PS":
            for pos in [""] + (det.get("alternates") or []):
                add(part_number=f"MS3107{cls}{shell}-{ins}{ct}{pos}", spec="MIL-DTL-5015", series="Solder", prefix="MS3107",
                    connector_type="Plug", shell_style=f"Quick Disconnect Plug, {desc.lower()}", mounting_type="Cable",
                    insert_arrangement=ins, contact_size=csz, contact_type=ct, contact_count=det.get("total"),
                    shell_size_letter=None, shell_size_numeric=shell, keying=pos or "N", **{"class": cls},
                    shell_material="Aluminum", shell_plating="Olive Drab Cadmium", termination_type="Solder",
                    environment_type="General purpose", shielding=None, mating_connectors=None, compatible_contact_sizes=csz,
                    notes=f"Class {cls} plugs cancelled after 30 Jun 1992 (MS3107C note a). MS3107 cancelled 23 Dec 2009, superseded by SAE-AS31071. "
                          "A trailing modification letter per MIL-C-5015 may follow (e.g. MS3107A18-5S(C)). "
                          + ("Insert arrangement inactive for new design (MIL-STD-1651B). " if status != "active" else "") + "Rule-built part number.",
                    verified_source="Rule-built: MS3107C (20 Aug 1992) classes and shell sizes + MIL-DTL-5015H 6.6 PIN + MIL-STD-1651B arrangement")

# MIL-DTL-26482 series 1 hermetic receptacles and MS3119 adapter
TERM = {"A": ("Stainless Steel", "Passivated", "Solder cup"), "B": ("Stainless Steel", "Passivated", "Eyelet"),
        "C": ("Ferrous Alloy", "Tin", "Solder cup"), "Y": ("Ferrous Alloy", "Tin", "Eyelet")}
HERM = {"3113": ("Solder Mount Receptacle, hermetic", "Panel Solder Mount", "P", "MS3113J (4 Jun 2009)",
                 "Inactive for new design after 10 Jun 1993; not for Air Force use, use MS3443 (MS3113J). Mates with MS3111 and MS3116. "),
        "3114": ("Jam Nut Receptacle, hermetic", "Panel Jam Nut", "PS", "MS3114M w/Amendment 2 (5 Mar 2024)",
                 "Class H inactive for new design; not for Air Force use, use MS3449 (MS3114M). Mates with MS3116. ")}
for a in J("mil-std-1669a-inserts.json")["arrangements"]:
    if a.get("note") and "series 2" in a["note"]: continue
    sz = sizes_of(a["contacts"]); shell, ins = str(a["shell"]), str(a["insert"])
    for ms, (style, mount, cts, rev, note) in HERM.items():
        for t, (mat, plat, term) in TERM.items():
            for ct in cts:
                for pos in [""] + a.get("alternates", []):
                    add(part_number=f"MS{ms}H{shell}{t}{ins}{ct}{pos}", spec="MIL-DTL-26482", series="Series I", prefix=f"MS{ms}",
                        connector_type="Receptacle", shell_style=style, mounting_type=mount, insert_arrangement=ins,
                        contact_size=sz, contact_type=ct, contact_count=a["total"], shell_size_letter=None, shell_size_numeric=shell,
                        keying=pos or "N", **{"class": "H"}, shell_material=mat, shell_plating=plat, termination_type=f"Hermetic, {term.lower()}",
                        environment_type="Hermetic", shielding=None, mating_connectors=None, compatible_contact_sizes=sz,
                        notes=f"Termination/material letter {t}: {term.lower()}, {mat.lower()} shell (MIL-DTL-26482J 1.2.3). " + note
                              + ("Insert arrangement inactive for new design (MIL-STD-1669A). " if a["inactive"] else "") + "Rule-built part number.",
                        verified_source=f"Rule-built: {rev} PIN + MIL-DTL-26482J 1.2.3 termination types + MIL-STD-1669A arrangement")
    for pos in [""] + a.get("alternates", []):
        add(part_number=f"MS3119E{shell}-{ins}{pos}", spec="MIL-DTL-26482", series="Series I", prefix="MS3119",
            connector_type="Adapter", shell_style="Thru-Bulkhead Receptacle Adapter, flange", mounting_type="Panel Thru-Bulkhead",
            insert_arrangement=ins, contact_size=sz, contact_type="Pin/Socket", contact_count=a["total"], shell_size_letter=None,
            shell_size_numeric=shell, keying=pos or "N", **{"class": "E"}, shell_material="Aluminum", shell_plating="Olive Drab Cadmium (finish W, default)",
            termination_type="Feedthrough", environment_type="Environment resistant", shielding=None, mating_connectors=None, compatible_contact_sizes=sz,
            notes="Inactive for new design after 15 Dec 1998 (MS3119E). Mates with MS3116 and MS3126. Other finishes add a letter (MIL-DTL-26482). "
                  + ("Insert arrangement inactive for new design (MIL-STD-1669A). " if a["inactive"] else "") + "Rule-built part number.",
            verified_source="Rule-built: MS3119E w/Amendment 2 (3 Apr 2009) PIN + MIL-STD-1669A arrangement")

# D38999/49 series IV in-line receptacle
LET = {11: "B", 13: "C", 15: "D", 17: "E", 19: "F", 21: "G", 23: "H", 25: "J"}
C49 = {"C": ("Aluminum Alloy", "Anodic (nonconductive)"), "F": ("Aluminum Alloy", "Electroless Nickel"),
       "R": ("Aluminum Alloy", "Electroless Nickel (higher corrosion)"), "T": ("Aluminum Alloy", "Nickel Fluorocarbon Polymer"),
       "W": ("Aluminum Alloy", "Olive Drab Cadmium"), "Z": ("Aluminum Alloy", "Zinc-Nickel")}
for a in J("mil-std-1560c-inserts.json")["arrangements"]:
    if a["series"] != "I/III/IV" or a["shell"] not in LET: continue
    L = LET[a["shell"]]; sz = sizes_of(a["contacts"])
    for cls, (mat, plat) in C49.items():
        for ct in "PS":
            for key in "NABCDKLMR":
                opp = "S" if ct == "P" else "P"
                add(part_number=f"D38999/49{cls}{L}{a['insert']}{ct}{key}", spec="MIL-DTL-38999", series="Series IV", prefix="D38999/49",
                    connector_type="Receptacle", shell_style="In-Line Cable Receptacle, breech coupling", mounting_type="Cable",
                    insert_arrangement=str(a["insert"]), contact_size=sz, contact_type=ct, contact_count=a["total"], shell_size_letter=L,
                    shell_size_numeric=str(a["shell"]), keying=key, **{"class": cls}, shell_material=mat, shell_plating=plat,
                    termination_type="Crimp", environment_type="Environment Resisting", shielding="Yes",
                    mating_connectors="; ".join(f"D38999/{m}{cls}{L}{a['insert']}{opp}{key}" for m in ("46", "47")), compatible_contact_sizes=sz,
                    notes=("Class F is not for Navy use and is inactive for Air Force new design (D38999/49B). " if cls == "F" else "")
                          + ("Insert arrangement inactive for new design (MIL-STD-1560C). " if a["inactive"] else "") + "Rule-built part number.",
                    verified_source="Rule-built: MIL-DTL-38999/49B w/Amendment 1 (2 Jul 2024) classes, shells and PIN + MIL-DTL-38999N figure 7 positions + MIL-STD-1560C arrangement")

con = sqlite3.connect(os.path.join(HERE, "..", "Data", "connectors.db")); cur = con.cursor()
have = {r[0] for r in cur.execute("select part_number from connectors")}
new = [r for r in rows if r["part_number"] not in have]
print("rule set", len(rows), "new", len(new), Counter(r["prefix"] for r in new))
N = lambda s: re.sub(r"[^A-Z0-9/]", "", str(s).upper())
built = {N(r["part_number"]) for r in rows}
for pre in ("MS3107", "MS3113", "MS3114H", "MS3119", "D38999/49"):
    fl = [N(p) for (p,) in cur.execute("select distinct pn from flis_pn_nsn where pn like ?", (pre + "%",))]
    miss = [p for p in fl if p not in built and N(p) not in {N(h) for h in []}]
    print(pre, "FLIS", len(fl), "matched", len(fl) - len(miss), "unmatched sample", miss[:14])
if APPLY:
    cols = list(rows[0].keys()); q = ",".join("?" * len(cols))
    cur.executemany(f"insert or ignore into connectors ({','.join(chr(34)+c+chr(34) for c in cols)}) values ({q})", [tuple(r[c] for c in cols) for r in new])
    cur.executemany("delete from connectors_unverified where part_number=?", [(r["part_number"],) for r in new])
    con.commit(); print("COMMITTED", len(new))
