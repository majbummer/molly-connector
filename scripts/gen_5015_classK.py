"""
MIL-C-5015 series I (solder) class K - firewall - on the sheets whose last MIL revision has a class K figure:
  MS3100F (wall mount receptacle, shells 8S-40), MS3102E (box mount receptacle, 8S-48), MS3106D (straight plug, 8S-36),
  MS3108D (90 degree plug, 8S-40; class K plugs inactive for new design after 1 Jan 1991 - use MS3408 for shipboard
  jacketed cable). All four sheets dated 20 Aug 1992, inactivated 19 Jun 1999, cancelled 23 Dec 2009 (S/S SAE-AS31001,
  AS31021, AS31061, AS31081). MS3101D has no class K. Shell and coupling ring: ferrous alloy, olive drab cadmium
  (MIL-DTL-5015H 3.3.6.1d; no material letter for series I class K, 6.6.2.1).   python gen_5015_classK.py [--apply]
"""
import sqlite3, sys, os, json, re
from collections import Counter
HERE = os.path.dirname(os.path.abspath(__file__)); APPLY = "--apply" in sys.argv
ORDER = ["8S", "10S", "10SL", "12S", "12", "14S", "14", "16S", "16", "18", "20", "22", "24", "28", "32", "36", "40", "44", "48"]
SHEETS = {"3100": ("Receptacle", "Wall Mount Receptacle", "Panel Wall", "40", "MS3100F", "SAE-AS31001", ""),
          "3102": ("Receptacle", "Box Mount Receptacle", "Panel Box", "48", "MS3102E", "SAE-AS31021", ""),
          "3106": ("Plug", "Straight Plug", "Cable", "36", "MS3106D", "SAE-AS31061", ""),
          "3108": ("Plug", "90° Angle Plug", "Cable", "40", "MS3108D", "SAE-AS31081",
                   "Class K plugs inactive for new design after 1 Jan 1991; for shipboard jacketed cable use MS3408 (MS3108D note a). ")}
J1651 = json.load(open(os.path.join(HERE, "mil-std-1651b-arrangements.json")))
def sizes_of(c): return "; ".join(dict.fromkeys(x["size"].split(" ")[0] for x in c)) or None
rows = []
for key, status in J1651["active"].items():
    shell, ins = key.rsplit("-", 1)
    if shell not in ORDER: continue
    det = J1651["details"].get(key) or {}; csz = sizes_of(det["contacts"]) if det.get("contacts") else None
    for ms, (ctype, style, mount, maxs, rev, sae, note) in SHEETS.items():
        if ORDER.index(shell) > ORDER.index(maxs): continue
        mates = [m for m in (["3106", "3108"] if ctype == "Receptacle" else ["3100", "3102"]) if ORDER.index(shell) <= ORDER.index(SHEETS[m][3])]
        for ct in "PS":
            for pos in [""] + (det.get("alternates") or []):
                opp = "S" if ct == "P" else "P"
                rows.append(dict(part_number=f"MS{ms}K{shell}-{ins}{ct}{pos}", spec="MIL-DTL-5015", series="Solder", prefix=f"MS{ms}",
                    connector_type=ctype, shell_style=style + ", firewall", mounting_type=mount, insert_arrangement=ins, contact_size=csz,
                    contact_type=ct, contact_count=det.get("total"), shell_size_letter=None, shell_size_numeric=shell, keying=pos or "N",
                    **{"class": "K"}, shell_material="Ferrous Alloy (firewall)", shell_plating="Olive Drab Cadmium", termination_type="Solder",
                    environment_type="Firewall", shielding=None,
                    mating_connectors="; ".join(f"MS{m}K{shell}-{ins}{opp}{pos}" for m in mates), compatible_contact_sizes=csz,
                    notes=note + f"MS{ms} inactive for new design 19 Jun 1999 and cancelled 23 Dec 2009, superseded by {sae}. "
                          + ("Insert arrangement inactive for new design (MIL-STD-1651B). " if status != "active" else "") + "Rule-built part number.",
                    verified_source=f"Rule-built: {rev} (20 Aug 1992) class K figure and shell sizes + MIL-DTL-5015H 6.6 PIN + MIL-STD-1651B arrangement"))
con = sqlite3.connect(os.path.join(HERE, "..", "Data", "connectors.db")); cur = con.cursor()
have = {r[0] for r in cur.execute("select part_number from connectors")}
new = [r for r in rows if r["part_number"] not in have]
print("rule set", len(rows), "new", len(new), Counter(r["prefix"] for r in new))
N = lambda s: re.sub(r"[^A-Z0-9/]", "", str(s).upper()); built = {N(r["part_number"]) for r in rows}
fl = [N(p) for (p,) in cur.execute("select distinct pn from flis_pn_nsn where pn like 'MS310_K%'")]
miss = [p for p in fl if p not in built]; miss2 = [p for p in miss if not (p.endswith("C") and p[:-1] in built)]
print("FLIS", len(fl), "matched", len(fl) - len(miss), "more with trailing C", len(miss) - len(miss2), "still unmatched", miss2[:30])
if APPLY:
    cols = list(rows[0].keys()); q = ",".join("?" * len(cols))
    cur.executemany(f"insert or ignore into connectors ({','.join(chr(34)+c+chr(34) for c in cols)}) values ({q})", [tuple(r[c] for c in cols) for r in new])
    cur.executemany("delete from connectors_unverified where part_number=?", [(r["part_number"],) for r in new])
    con.commit(); print("COMMITTED", len(new))
