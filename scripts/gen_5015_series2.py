"""
MIL-DTL-5015 series II (front release crimp) sheets MS3400, MS3401, MS3402, MS3404, MS3406, MS3408, MS3409 and their
class DJ (high-impact, with backshell) assemblies. All seven sheets were cancelled 23 Dec 2009 and superseded by the
SAE-AS34001..AS34091 sheets; the last MIL revisions are on ASSIST:
  MS3400G (1976, rev G page dates to 1976), MS3401G (1979), MS3402G (15 Feb 1993), MS3404G (1976), MS3406H (1979),
  MS3408D (1979), MS3409B (1979).
Classes per sheet are the ones each sheet lists; material designator S (stainless) per each sheet, T (ferrous, cadmium)
for class K only (MS3400, MS3406; MIL-DTL-5015H 6.6.2.1). Insert arrangements MIL-STD-1651B on 5015 shells, P / S,
normal + the alternate positions each arrangement allows.
Class DJ: shell 10S/10SL/12S/14S/16S become 10/11/13/15/17 (MIL-DTL-5015H 6.6.3); the sealing-range letter after the
shell size is taken from each sheet's assembly table (MS3437 backshell for MS3400/3401/3406, MS3188 for MS3408,
MS3189 for MS3409 - those two have no 24B). PIN: MS3400DJ18A11PY.
   python gen_5015_series2.py [--apply]
"""
import sqlite3, sys, os, json
from collections import Counter
HERE = os.path.dirname(os.path.abspath(__file__)); APPLY = "--apply" in sys.argv
J = lambda f: json.load(open(os.path.join(HERE, f)))
SHEETS = {  # sheet: (connector type, style, mounting, classes, rev, SAE successor)
 "3400": ("Receptacle", "Wall Mount Receptacle", "Panel Wall", "D K L U W", "MS3400G", "SAE-AS34001"),
 "3401": ("Receptacle", "Cable Connecting Receptacle", "Cable", "D L U W", "MS3401G", "SAE-AS34011"),
 "3402": ("Receptacle", "Box Mount Receptacle", "Panel Box", "D L U W", "MS3402G", "SAE-AS34021"),
 "3404": ("Receptacle", "Jam Nut Receptacle", "Panel Jam Nut", "D L U", "MS3404G", "SAE-AS34041"),
 "3406": ("Plug", "Straight Plug", "Cable", "D K L U W", "MS3406H", "SAE-AS34061"),
 "3408": ("Plug", "90° Angle Plug Assembly", "Cable", "D L", "MS3408D", "SAE-AS34081"),
 "3409": ("Plug", "45° Angle Plug Assembly", "Cable", "D", "MS3409B", "SAE-AS34091"),
}
DJ_SHEETS = {"3400": "MS3437", "3401": "MS3437", "3406": "MS3437", "3408": "MS3188", "3409": "MS3189"}
DJ_LET = {"10": "ABD", "11": "ABD", "12": "ABDE", "13": "ABDE", "14": "ABDE", "15": "ABDE", "16": "ABDE", "17": "ABDE",
          "18": "ABEF", "20": "ABEFG", "22": "ABDEFGH", "24": "ABDEFG", "28": "ABDE", "32": "ABDE", "36": "ABDEFG",
          "40": "ABDEF", "44": "ABDEF", "48": "ABDE"}
DJ_CODE = {"10S": "10", "10SL": "11", "12S": "13", "14S": "15", "16S": "17"}
CLS = {  # class + material: (shell material, plating)  MIL-DTL-5015H 3.3.6.1 and table XIX
 "D": ("Wrought Aluminum", "Olive Drab Cadmium over Nickel"), "DS": ("Stainless Steel", "Black Cadmium"),
 "K": ("Ferrous Alloy (firewall)", "Electroless Nickel"), "KT": ("Ferrous Alloy (firewall)", "Olive Drab Cadmium"),
 "KS": ("Stainless Steel (firewall)", "Passivated"),
 "L": ("Aluminum", "Electroless Nickel"), "LS": ("Stainless Steel", "Passivated"),
 "U": ("Aluminum", "Electroless Nickel"), "US": ("Stainless Steel", "Passivated"),
 "W": ("Aluminum", "Olive Drab Cadmium over Nickel"), "WS": ("Stainless Steel", "Olive Drab Cadmium"),
 "DJ": ("Wrought Aluminum", "Olive Drab Cadmium over Nickel"), "DJS": ("Stainless Steel", "Black Cadmium"),
}
STATUS = {"K": "Class K with electroless nickel (no material letter) inactive for design after 25 Apr 1974 (MS sheet). ",
          "L": "Class L inactive for new design after 23 Mar 1976 (MS sheet). ", "U": "Class U inactive for new design after 23 Mar 1976 (MS sheet). ",
          "W": "Class W inactive for new design after 23 Mar 1976 (MS sheet). "}
PLUGS, RECS = ["3406", "3408", "3409"], ["3400", "3401", "3402", "3404"]
J1651 = J("mil-std-1651b-arrangements.json"); A1651, D1651 = J1651["active"], J1651["details"]
rows = []
def sizes_of(contacts): return "; ".join(dict.fromkeys(c["size"].split(" ")[0] for c in contacts)) or None
for key, status in A1651.items():
    shell, ins = key.rsplit("-", 1)
    if shell in ("8", "11", "13", "15", "17"): continue          # 83723 series II-only shells
    det = D1651.get(key) or {}; csz = sizes_of(det["contacts"]) if det.get("contacts") else None
    positions = [""] + (det.get("alternates") or [])
    for ms, (ctype, style, mount, classes, rev, sae) in SHEETS.items():
        combos = []
        for c in classes.split():
            combos += [c, c + "S"] + (["KT"] if c == "K" else [])
        dj = []
        if ms in DJ_SHEETS and shell != "8S":
            code = DJ_CODE.get(shell, shell)
            lets = DJ_LET[code] if not (ms in ("3408", "3409") and code == "24") else "ADEFG"
            dj = [(m, code + l) for m in ("DJ", "DJS") for l in lets]
        mates = PLUGS if ms in RECS else RECS
        for cls in combos:
            for ct in "PS":
                for pos in positions:
                    opp = "S" if ct == "P" else "P"
                    rows.append(dict(part_number=f"MS{ms}{cls}{shell}-{ins}{ct}{pos}", spec="MIL-DTL-5015", series="Crimp",
                        prefix=f"MS{ms}", connector_type=ctype, shell_style=style + ", front release", mounting_type=mount,
                        insert_arrangement=ins, contact_size=csz, contact_type=ct, contact_count=det.get("total"),
                        shell_size_letter=None, shell_size_numeric=shell, keying=pos or "N", **{"class": cls},
                        shell_material=CLS[cls][0], shell_plating=CLS[cls][1], termination_type="Crimp",
                        environment_type="Environment resistant", shielding=None,
                        mating_connectors="; ".join(f"MS{m}{cls}{shell}-{ins}{opp}{pos}" for m in mates if cls[0] in SHEETS[m][3].split()),
                        compatible_contact_sizes=csz,
                        notes=f"MS{ms} cancelled 23 Dec 2009, superseded by {sae}. " + STATUS.get(cls[0], "")
                              + ("Insert arrangement inactive for new design (MIL-STD-1651B). " if status != "active" else "")
                              + "Contact designators A, B (less contacts) and D, E (16-22 in lieu of 16-16) also exist (MIL-DTL-5015H 6.6.6). Rule-built part number.",
                        verified_source=f"Rule-built: {rev} (last MIL revision, classes and material designators) + MIL-DTL-5015H 6.6 PIN + MIL-STD-1651B arrangement"))
        for mat, sc in dj:
            for ct in "PS":
                for pos in positions:
                    rows.append(dict(part_number=f"MS{ms}{mat}{sc}{ins}{ct}{pos}", spec="MIL-DTL-5015", series="Crimp",
                        prefix=f"MS{ms}", connector_type=ctype, shell_style=style + f" with {DJ_SHEETS[ms]} backshell (class DJ assembly)",
                        mounting_type=mount, insert_arrangement=ins, contact_size=csz, contact_type=ct, contact_count=det.get("total"),
                        shell_size_letter=sc[-1], shell_size_numeric=shell, keying=pos or "N", **{"class": mat},
                        shell_material=CLS[mat][0], shell_plating=CLS[mat][1], termination_type="Crimp",
                        environment_type="Environment resistant, high-impact shock, jacketed cable", shielding=None,
                        mating_connectors=None, compatible_contact_sizes=csz,
                        notes=f"Class DJ assembly: MS{ms}{'DS' if mat == 'DJS' else 'D'}{shell}-{ins}{ct}{pos} with {DJ_SHEETS[ms]} backshell, sealing range letter {sc[-1]}. "
                              f"The connector itself is marked with the class D number; the unit package with the DJ number. MS{ms} cancelled 23 Dec 2009, superseded by {sae}. "
                              + ("Insert arrangement inactive for new design (MIL-STD-1651B). " if status != "active" else "") + "Rule-built part number.",
                        verified_source=f"Rule-built: {rev} class DJ assembly table (sealing range letters) + MIL-DTL-5015H 6.6.3 DJ shell codes + MIL-STD-1651B arrangement"))
con = sqlite3.connect(os.path.join(HERE, "..", "Data", "connectors.db")); cur = con.cursor()
have = {r[0] for r in cur.execute("select part_number from connectors")}
new = [r for r in rows if r["part_number"] not in have]
print("rule set", len(rows), "new", len(new), Counter(r["prefix"] + " " + r["class"] for r in new).most_common(8))
# compare with DLA FLIS part numbers
import re
N = lambda s: re.sub(r"[^A-Z0-9/]", "", str(s).upper())
built = {N(r["part_number"]) for r in rows}
fl = [N(p) for (p,) in cur.execute("select distinct pn from flis_pn_nsn where pn like 'MS340%'")]
hit = [p for p in fl if p in built]; miss = [p for p in fl if p not in built]
print("FLIS MS340x:", len(fl), "matched", len(hit), "unmatched", len(miss))
print(Counter(re.match(r"MS340\d(DJS|DJ|[A-Z]{1,2})?", p).group(1) for p in miss).most_common(12))
print(miss[:40])
print("DJ P/S misses:", [p for p in miss if re.match(r"MS340\dDJS?\d\d[A-H]\d+[PS][WXYZ]?$", p)][:80])
for pn in ("MS3400D18-5PX", "MS3400DJ18A11PY", "MS3406DJ18A11PY", "MS3409DJ18A11PY", "MS3408D22-5SW", "MS3401D28-11PY", "MS3404L28-21PX"):
    print(" ", pn, "built" if pn in {r['part_number'] for r in rows} else "NOT BUILT")
if APPLY:
    cols = list(rows[0].keys()); q = ",".join("?" * len(cols))
    cur.executemany(f"insert or ignore into connectors ({','.join(chr(34)+c+chr(34) for c in cols)}) values ({q})", [tuple(r[c] for c in cols) for r in new])
    cur.executemany("delete from connectors_unverified where part_number=?", [(r["part_number"],) for r in new])
    con.commit(); print("COMMITTED", len(new))
