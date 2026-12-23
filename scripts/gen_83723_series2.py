"""
Build MIL-DTL-83723 Series II threaded-coupling connectors from the slash sheets on file (all ASSIST, 26 Jan 2024):
  /17B w/Amd 4  receptacle, cable connecting, crimp socket contacts, classes A, G, R
  /18B w/Amd 4  receptacle, cable connecting, crimp pin contacts, classes A, G, R
  /19C w/Amd 4  receptacle, wall mount, crimp socket contacts, classes A, G, K, R
                (figure 1 table skips shells 16 and 18; the Detail B table lists them, so they are built)
  /20C w/Amd 4  receptacle, wall mount, crimp pin contacts, classes A, G, K, R
                (figure 1 table skips shell 20, Detail B skips 28 and 32; every shell is in one of the two, so all are built)
  /21B w/Amd 4  receptacle, box mount, crimp socket contacts, classes A, G, R (no shell 22 in any table - not built)
  /22B w/Amd 4  receptacle, box mount, crimp pin contacts, classes A, G, R
  /52B (1978)   plug, threaded self-locking, crimp pin, class K   - CANCELLED 26 Apr 1989, procure MS3459 of MIL-C-5015
  /53B (2 May 1978) plug, threaded self-locking, crimp socket, class K - CANCELLED 7 Sep 2001, replaced by MS3459 of MIL-DTL-5015
  /23D w/Amd 3 (26 Jan 2024)  plug, crimp socket contacts, classes A, G, K, R
  /24C w/Amd 4 (26 Jan 2024)  plug, crimp pin contacts, classes A, G, K, R
All: "Inactive for new design after 13 July 1976". Insert arrangements per MIL-STD-1651 (sheet requirement),
taken from scripts/mil-std-1651b-arrangements.json (MIL-STD-1651B w/Change 2) - the same verified table the MIL-DTL-5015
rows use. PIN: M83723/<sheet><class><shell code><insert 2 digits><polarizing position>, e.g. M83723/21R0801N.
Shell codes per figure 1: 08=8S 10=10S 11=10SL 12=12 13=12S 14=14 15=14S 16=16 17=16S 18..40 = same.

  python gen_83723_series2.py           -> dry run (with a check against DLA FLIS part numbers)
  python gen_83723_series2.py --apply   -> insert
"""
import sqlite3, os, sys, json, re, collections
here = os.path.dirname(os.path.abspath(__file__))
APPLY = "--apply" in sys.argv
A = json.load(open(os.path.join(here, "mil-std-1651b-arrangements.json")))
ACTIVE, DET = A["active"], A["details"]
SHELLS = {"08": ("8S", "8S"), "10": ("10S", "10S"), "11": ("10SL", "11"), "12": ("12", "12"), "13": ("12S", "13"), "14": ("14", "14"),
          "15": ("14S", "15"), "16": ("16", "16"), "17": ("16S", "17"), "18": ("18", "18"), "20": ("20", "20"), "22": ("22", "22"),
          "24": ("24", "24"), "28": ("28", "28"), "32": ("32", "32"), "36": ("36", "36"), "40": ("40", "40")}
ALL = list(SHELLS)
SHEETS = {
    17: dict(rev="/17B w/Amendment 4 (26 Jan 2024)", ctype="Receptacle", style="Cable connecting receptacle", mount="Cable", gender="S", classes="AGR",
             shells=ALL, mates=[24, 52], extra="Rear hardware per MIL-DTL-83723/27, /35 or /50 must be used for correct wire sealing. ", newdesign="SAE-AS34511"),
    18: dict(rev="/18B w/Amendment 4 (26 Jan 2024)", ctype="Receptacle", style="Cable connecting receptacle", mount="Cable", gender="P", classes="AGR",
             shells=ALL, mates=[23, 53], extra="Rear hardware per MIL-DTL-83723/27, /35 or /50 must be used for correct wire sealing. ", newdesign="SAE-AS34511"),
    19: dict(rev="/19C w/Amendment 4 (26 Jan 2024)", ctype="Receptacle", style="Wall mount receptacle", mount="Wall mount", gender="S", classes="AGKR",
             shells=ALL, mates=[24, 52], extra="Rear hardware per MIL-DTL-83723/27, /35 or /50 must be used for correct wire sealing. ", newdesign="SAE-AS34501"),
    20: dict(rev="/20C w/Amendment 4 (26 Jan 2024)", ctype="Receptacle", style="Wall mount receptacle", mount="Wall mount", gender="P", classes="AGKR",
             shells=ALL, mates=[23, 53], extra="Rear hardware per MIL-DTL-83723/27, /35 or /50 must be used for correct wire sealing. ", newdesign="SAE-AS34501"),
    21: dict(rev="/21B w/Amendment 4 (26 Jan 2024)", ctype="Receptacle", style="Receptacle, box mount", mount="Box mount", gender="S", classes="AGR",
             shells=[s for s in ALL if s != "22"], mates=[24, 52], extra="", newdesign="SAE-AS34521"),
    22: dict(rev="/22B w/Amendment 4 (26 Jan 2024)", ctype="Receptacle", style="Receptacle, box mount", mount="Box mount", gender="P", classes="AGR",
             shells=ALL, mates=[23, 53], extra="", newdesign="SAE-AS34521"),
    23: dict(rev="/23D w/Amendment 3 (26 Jan 2024)", ctype="Plug", style="Straight plug", mount="Cable", gender="S", classes="AGKR", shells=ALL, mates=[18, 20, 22],
             newdesign="SAE-AS34561", extra="Also mates with SAE-AS31421. Rear hardware per MIL-DTL-83723/27, /35 or /50 must be used for correct wire sealing. "),
    52: dict(rev="/52B (1978)", ctype="Plug", style="Straight plug, self-locking", mount="Cable", gender="P", classes="K", shells=ALL, mates=[17, 19, 21],
             newdesign="", cancel="CANCELLED 26 April 1989 (Notice 1): future procurement under MS3459 of MIL-C-5015. ",
             extra="Threaded coupling, self-locking. Rear hardware per MIL-C-83723/27, /35 or /50 must be used for correct wire sealing. "),
    53: dict(rev="/53B (2 May 1978)", ctype="Plug", style="Straight plug, self-locking", mount="Cable", gender="S", classes="K", shells=ALL, mates=[18, 20, 22],
             newdesign="", cancel="CANCELLED 7 September 2001 (Notice 2): replaced by MS3459 of MIL-DTL-5015. ",
             extra="Threaded coupling, self-locking. Also mates with MIL-C-83723/25 and /26 (per the sheet). Rear hardware per MIL-C-83723/27, /35 or /50 must be used for correct wire sealing. "),
    24: dict(rev="/24C w/Amendment 4 (26 Jan 2024)", ctype="Plug", style="Straight plug", mount="Cable", gender="P", classes="AGKR", shells=ALL, mates=[17, 19, 21],
             newdesign="SAE-AS34561", extra="Rear hardware per MIL-DTL-83723/27, /35 or /50 must be used for correct wire sealing. "),
}
CLS = {"A": ("Aluminum", "Anodize (nonconductive)"), "G": ("Stainless Steel", "Passivated"),
       "K": ("Stainless Steel (firewall)", "Passivated"), "R": ("Aluminum", "Electroless nickel")}
def arr_key(code, n):
    for k in (f"{SHELLS[code][1]}-{n}", f"{SHELLS[code][0]}-{n}"):
        if k in DET: return k
    return None
rows = []
SKIPPED = set(); FALLBACK = set()
for sh, S in SHEETS.items():
    for code in S["shells"]:
        nums = sorted({int(k.split("-")[1]) for k in DET if k.split("-")[0] in (SHELLS[code][0], SHELLS[code][1])})
        for n in nums:
            k = arr_key(code, n)
            if k is None or n > 99: continue
            det = DET[k]; status = ACTIVE.get(k)
            if status is None: continue          # cancelled / not to be used arrangements are not built
            if not det.get("contacts"):
                # MIL-STD-1651B draws 10SL/11, 12S/13, 14S/15 and 16S/17 in the same figure; our transcription kept one of the pair
                alt = {"11": "10SL", "13": "12S", "15": "14S", "17": "16S"}.get(code)
                alt_det = DET.get(f"{alt}-{n}") if alt else None
                if alt_det and alt_det.get("contacts"):
                    det = dict(alt_det); FALLBACK.add(f"{k} <- {alt}-{n}")
                else:
                    SKIPPED.add(k); continue      # no contact data transcribed for this arrangement
            sizes = [c["size"] for c in det["contacts"]]
            breakdown = ", ".join(f'{c["count"]} x #{c["size"]}' for c in det["contacts"])
            for cls in S["classes"]:
                mat, plat = CLS[cls]
                for pos in ["N"] + det["alternates"]:
                    pn = f"M83723/{sh}{cls}{code}{n:02d}{pos}"
                    rows.append(dict(part_number=pn, spec="MIL-DTL-83723", series="Series II", prefix=f"M83723/{sh}", connector_type=S["ctype"],
                        shell_style=S["style"], mounting_type=S["mount"], insert_arrangement=k,
                        contact_size=", ".join(dict.fromkeys(sizes)), contact_type=S["gender"], contact_count=det["total"],
                        shell_size_letter=SHELLS[code][0], shell_size_numeric=code, keying=pos, **{"class": cls},
                        shell_material=mat, shell_plating=plat, termination_type="Crimp", environment_type="Environment Resisting",
                        shielding=None, mating_connectors=None, compatible_contact_sizes=", ".join(dict.fromkeys(sizes)),
                        notes=(f"Series II, threaded coupling. Shell code {code} = SAE-AS50151 shell {SHELLS[code][0]}. Arrangement {k}: {breakdown} (MIL-STD-1651B)"
                               + (f", {status}" if status != "active" else "") + f". Polarizing position {pos}{' (normal)' if pos == 'N' else ''}. "
                               + S["extra"] + (S["cancel"] if S.get("cancel") else f"Inactive for new design after 13 July 1976 (use {S['newdesign']} and SAE-AS50151). ")
                               + ("" if S.get("cancel") else "Qualification not required; first article inspection when specified in the contract.")),
                        verified_source=f"MIL-{'C' if S.get('cancel') else 'DTL'}-83723{S['rev']} + MIL-STD-1651B w/Change 2 arrangements",
                        _sh=sh, _key=(cls, code, n, pos)))
assert len({r["part_number"] for r in rows}) == len(rows)
idx = {(r["_sh"], r["_key"]): r["part_number"] for r in rows}
for r in rows:
    m = [idx.get((t, r["_key"])) for t in SHEETS[r["_sh"]]["mates"]]
    r["mating_connectors"] = "; ".join(x for x in m if x) or None
print("arrangements skipped (no contact data in the 1651 table):", sorted(SKIPPED))
print("contact data taken from the paired figure:", sorted(FALLBACK))
print(f"{'APPLY' if APPLY else 'DRY RUN'}: built {len(rows)} part numbers:", dict(collections.Counter(r["_sh"] for r in rows)))
db = sqlite3.connect(os.path.join(here, "..", "Data", "connectors.db"))
built = {r["part_number"] for r in rows}
try:
    key = lambda s: re.sub(r"[^A-Z0-9/]", "", s.upper())
    fl = {key(p) for (p,) in db.execute("select distinct pn from flis_pn_nsn where family='m83723' and (pn like 'M83723/1%' or pn like 'M83723/2%' or pn like 'M83723/5%')")}
    good = {p for p in fl if re.fullmatch(r"M83723/(1[789]|2[0-4]|5[23])[A-Z]\d{4}[A-Z0-9]", p)}
    print(f"DLA FLIS part numbers on /17-/24: {len(fl)} (well-formed {len(good)}); built here: {len(good & built)}")
    miss = sorted(good - built)
    print("  well-formed FLIS numbers NOT built:", len(miss), miss[:40])
except sqlite3.OperationalError as e: print(e)
for pn in ("M83723/17R1610N", "M83723/20K1805N", "M83723/22A2228N", "M83723/21R0801N", "M83723/24R1502N", "M83723/23K2827Z", "M83723/21G3610N"):
    r = next((x for x in rows if x["part_number"] == pn), None)
    print(" ", pn, "->", "NOT BUILT" if not r else f"{r['insert_arrangement']} {r['contact_count']}x{r['contact_size']} | mates {r['mating_connectors']}")
if APPLY:
    db.execute("delete from connectors where prefix in (%s)" % ",".join(f"'M83723/{t}'" for t in SHEETS))
    keys = [k for k in rows[0] if not k.startswith("_")]
    db.executemany(f"insert into connectors ({','.join(chr(34)+k+chr(34) for k in keys)}) values ({','.join('?'*len(keys))})", [tuple(r[k] for k in keys) for r in rows])
    db.commit(); print("COMMITTED")
