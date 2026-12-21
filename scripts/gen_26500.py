"""Build MIL-DTL-26500 MS part numbers (MS24264 flange receptacle, MS24265 single-hole receptacle, MS24266 plug).

PIN (MIL-DTL-26500F 1.3): MS2426<sheet> <class> <shell> <coupling B|T> <insert> <contact> <polarization, N written>
    e.g. MS24264R18B31P6 (the spec's own example prints "M26264/R18B31P6" - a typo for MS24264).
Built here: class R (environment resisting, aluminum, anodic coating) - the class Conesys lists for MIL callouts;
crimp contacts P / S; polarization N, 6, 7, 8, 9, Y (MIL-STD-1554A figure 1; Y not in shell 8; insert positions 1-5 are
inactive for new design and are not built). Shell 8: threaded only (MIL-STD-1554A figure 1 note 3).
Arrangements: the 21 MIL-STD-1554 layouts in the Conesys AE101A 26500 table (24-30 is a Conesys-only layout, skipped);
contact counts from that table, 19 of 21 also checked against the MIL-DTL-83723 rows (same MIL-STD-1554 inserts).
"""
import sqlite3, sys, os
HERE = os.path.dirname(os.path.abspath(__file__))
DB = os.path.join(HERE, "..", "Data", "connectors.db")
APPLY = "--apply" in sys.argv
SRC = "Rule-built: MIL-DTL-26500F PIN + MIL-STD-1554A arrangements and polarization + Conesys AE101A 26500 insert table - confirm on MS sheet or QPL"
ARR = {  # "shell-insert": [(count, size)]
 "8-3": [(3, "20")], "10-5": [(5, "20")], "12-3": [(3, "16")], "12-12": [(12, "20")], "14-7": [(7, "16")],
 "14-12": [(9, "20"), (3, "16")], "14-15": [(15, "20")], "16-10": [(10, "16")], "16-24": [(24, "20")], "18-8": [(8, "12")],
 "18-11": [(10, "16"), (1, "8 shielded")], "18-14": [(14, "16")], "18-31": [(31, "20")], "20-16": [(16, "16")],
 "20-25": [(19, "20"), (6, "12")], "20-39": [(37, "20"), (2, "16")], "20-41": [(41, "20")], "22-19": [(19, "16")],
 "22-55": [(55, "20")], "24-43": [(23, "20"), (20, "16")], "24-57": [(55, "20"), (2, "12")],
}
SHEETS = {"24264": ("Receptacle", "Receptacle, Flange Mount", "Panel Wall"),
          "24265": ("Receptacle", "Receptacle, Single Hole (Jam Nut) Mount", "Panel Jam Nut"),
          "24266": ("Plug", "Plug, Straight", "Cable")}
rows = []
for arr, cts in ARR.items():
    shell, ins = (int(x) for x in arr.split("-"))
    total = sum(c for c, _ in cts); sizes = "; ".join(s.split(" ")[0] for _, s in cts)
    keys = ["N", "6", "7", "8", "9"] + ([] if shell == 8 else ["Y"])
    for coup in (["T"] if shell == 8 else ["B", "T"]):
        for sheet, (ctype, style, mount) in SHEETS.items():
            for ct, opp in (("P", "S"), ("S", "P")):
                for key in keys:
                    pn = f"MS{sheet}R{shell}{coup}{ins}{ct}{key}"
                    mates = ([f"MS{r}R{shell}{coup}{ins}{opp}{key}" for r in ("24264", "24265")] if sheet == "24266"
                             else [f"MS24266R{shell}{coup}{ins}{opp}{key}"])
                    notes = ["Class R: environment resisting, aluminum shell with anodic coating (MIL-DTL-26500F 3.3.1).",
                             f"{'Bayonet' if coup == 'B' else 'Threaded'} coupling.", f"Contacts: {'pin' if ct == 'P' else 'socket'}, crimp (AS39029/31 pins, /32 sockets).",
                             "Polarization " + ("N (normal, written)" if key == "N" else key) + ".",
                             "Layout: " + ", ".join(f"{c} x size {s}" for c, s in cts) + " (MIL-STD-1554A).", "Rule-built part number."]
                    rows.append(dict(part_number=pn, spec="MIL-DTL-26500", series="Bayonet" if coup == "B" else "Threaded", prefix=f"MS{sheet}",
                        connector_type=ctype, shell_style=style, mounting_type=mount, insert_arrangement=str(ins), contact_size=sizes,
                        contact_type=ct, contact_count=total, shell_size_letter=None, shell_size_numeric=str(shell), keying=key,
                        **{"class": "R"}, shell_material="Aluminum", shell_plating="Anodic coating (dark gray to black)", termination_type="Crimp",
                        environment_type="Environment Resisting", shielding=None, mating_connectors="; ".join(mates),
                        compatible_contact_sizes=sizes, notes=" ".join(notes), verified_source=SRC))
con = sqlite3.connect(DB); cur = con.cursor()
have = {r[0] for r in cur.execute("select part_number from connectors where part_number like 'MS2426%'")}
new = [r for r in rows if r["part_number"] not in have]
print(f"{'APPLY' if APPLY else 'DRY RUN'}: rule set {len(rows)}, new {len(new)}; MS24264R18B31P6 built: {any(r['part_number']=='MS24264R18B31P6' for r in rows)}")
if APPLY:
    k = list(rows[0]); q = ",".join("?" * len(k))
    cur.executemany(f"insert or ignore into connectors ({','.join(chr(34)+c+chr(34) for c in k)}) values ({q})", [tuple(r[c] for c in k) for r in new])
    cur.executemany("delete from connectors_unverified where part_number=?", [(r["part_number"],) for r in new])
    con.commit(); print("live MS2426x:", cur.execute("select count(*) from connectors where part_number like 'MS2426%'").fetchone()[0])
