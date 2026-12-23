"""
Build MIL-C-83723 Series I bayonet-coupling connectors (all sheets CANCELLED 26 Apr 1989) from the last full revisions
on ASSIST (scanned 1971-1976 sheets, read page by page):
  /1B  receptacle, narrow flange mount, crimp socket   A,G,R  shells 8-24   superseded by MS3470 (MIL-C-26482)
  /2B  receptacle, narrow flange mount, crimp pin      A,G,R  shells 8-24   MS3470
  /3B  receptacle, wide flange mount, crimp socket     A,G,R  shells 10-24  MS3472
  /4B  receptacle, wide flange mount, crimp pin        A,G,R  shells 10-24  MS3472
  /5C  receptacle, single hole mount, crimp socket     A,G,R  shells 8-24   MS3474
  /6C  receptacle, single hole mount, crimp pin        A,G,R  shells 8-24   MS3474
  /7B  receptacle, cable connecting, crimp socket      A,G,R  shells 8-24   MS3471
  /8B  receptacle, cable connecting, crimp pin         A,G,R  shells 8-24   MS3471
  /9B  receptacle, narrow flange mount, solder pin     H      shells 10-24  MS3440
  /10B receptacle, wide flange mount, solder pin       H      shells 10-24  MS3442
  /11B receptacle, solder flange mount, solder pin     H      shells 10-24  MS3443
  /12B receptacle, single hole mount, solder pin       H      shells 10-24  MS3449
  /13B plug, crimp socket                              A,G,R  shells 8-24   MS3476
  /14B plug, crimp pin                                 A,G,R  shells 8-24   MS3476
  /42A plug, RFI grounding, crimp pin                  G,R    shells 8-24   MS3475
  /43A plug, RFI grounding, crimp socket               G,R    shells 8-24   MS3475
Every sheet: "For insert arrangements see MIL-STD-1669" -> scripts/mil-std-1669a-inserts.json (MIL-STD-1669A w/Change 2).
PIN: M83723/<2-digit sheet><class><shell 2 digits><insert 2 digits><position>, e.g. M83723/13R2255N.
  python gen_83723_series1.py [--apply]
"""
import sqlite3, os, sys, json, re, collections
here = os.path.dirname(os.path.abspath(__file__))
APPLY = "--apply" in sys.argv
J = json.load(open(os.path.join(here, "mil-std-1669a-inserts.json")))
ARR = J["arrangements"]
print("1669 table keys:", sorted({k for a in ARR for k in a}), "| flags:", collections.Counter((a.get("inactive"), a.get("cancelled"), a.get("status")) for a in ARR))
S8, S10 = [8, 10, 12, 14, 16, 18, 20, 22, 24], [10, 12, 14, 16, 18, 20, 22, 24]
PL = [2, 4, 6, 8, 9, 10, 11, 12]; SK = [1, 3, 5, 7]
def D(rev, ctype, style, mount, g, cls, shells, mates, ms, extra="", cancel=None):
    return dict(rev=rev, ctype=ctype, style=style, mount=mount, gender=g, classes=cls, shells=shells, mates=mates, ms=ms, extra=extra, cancel=cancel)
PW = "Prewired: contacts and leads furnished assembled. Rear hardware per MIL-C-83723/15 or /16. Shell size 8 with inserts 8-2, 8-3 and 8-4 only. "
PW47 = "Prewired: contacts and leads furnished assembled; RFI spring strip with at least six fingers per inch. Rear hardware per MIL-C-83723/47. Shell size 8 with inserts 8-2, 8-3 and 8-4 only. "
RH = "Rear hardware per MIL-C-83723/15, /16 or Air Force drawing 7045704 must be used; the assembly must include a backshell for moisture sealing. "
SHEETS = {
    1: D("/1B (1 Oct 1975)", "Receptacle", "Narrow flange mount receptacle", "Flange", "S", "AGR", S8, [14, 42], "MS3470", RH),
    2: D("/2B (1 Oct 1975)", "Receptacle", "Narrow flange mount receptacle", "Flange", "P", "AGR", S8, [13, 43], "MS3470", RH),
    3: D("/3B (19 Apr 1971)", "Receptacle", "Wide flange mount receptacle", "Flange", "S", "AGR", S10, [14, 42], "MS3472", RH),
    4: D("/4B (1 Oct 1975)", "Receptacle", "Wide flange mount receptacle", "Flange", "P", "AGR", S10, [13, 43], "MS3472", RH),
    5: D("/5C (27 Sep 1976)", "Receptacle", "Single hole mount receptacle", "Jam nut", "S", "AGR", S8, [14, 42], "MS3474", RH),
    6: D("/6C (27 Sep 1976)", "Receptacle", "Single hole mount receptacle", "Jam nut", "P", "AGR", S8, [13, 43], "MS3474", RH),
    7: D("/7B (1 Oct 1975)", "Receptacle", "Cable connecting receptacle", "Cable", "S", "AGR", S8, [14, 42], "MS3471", RH),
    8: D("/8B (1 Oct 1975)", "Receptacle", "Cable connecting receptacle", "Cable", "P", "AGR", S8, [13, 43], "MS3471", RH),
    9: D("/9B (1 Oct 1975)", "Receptacle", "Narrow flange mount receptacle, solder", "Flange", "P", "H", S10, [], "MS3440"),
    10: D("/10B (1 Oct 1975)", "Receptacle", "Wide flange mount receptacle, solder", "Flange", "P", "H", S10, [], "MS3442"),
    11: D("/11B (1 Oct 1975)", "Receptacle", "Solder flange mount receptacle", "Solder flange", "P", "H", S10, [], "MS3443"),
    12: D("/12B (1 Oct 1975)", "Receptacle", "Single hole mount receptacle, solder", "Jam nut", "P", "H", S10, [], "MS3449", "O-ring furnished with the connector. "),
    13: D("/13B (1 Oct 1975)", "Plug", "Straight plug", "Cable", "S", "AGR", S8, [2, 4, 6, 8], "MS3476", RH + "Also mates with the class H solder receptacles MIL-C-83723/9 to /12. "),
    14: D("/14B (1 Oct 1975)", "Plug", "Straight plug", "Cable", "P", "AGR", S8, [1, 3, 5, 7], "MS3476", RH),
    36: D("/36A (1 Oct 1975)", "Plug", "Straight plug, prewired", "Cable", "P", "AGR", [8], [39, 41], "", PW, cancel="CANCELLED 26 April 1989 without replacement."),
    37: D("/37B w/Amendment 1 (1 Feb 2024)", "Plug", "Straight plug, prewired", "Cable", "S", "AGR", [8], [38, 40], "",
          "Contacts and leads furnished assembled; contacts nonremovable. Rear hardware per MIL-DTL-83723/16, /23 and SAE-AS85049/31, /51, /52, /60 (as printed). ",
          cancel="Inactive for new design as of 25 May 1993 (not cancelled)."),
    38: D("/38A (1 Oct 1975)", "Receptacle", "Narrow flange mount receptacle, prewired", "Flange", "P", "AGR", [8], [37, 49], "", PW, cancel="CANCELLED 26 April 1989 without replacement."),
    39: D("/39A (1 Oct 1975)", "Receptacle", "Narrow flange mount receptacle, prewired", "Flange", "S", "AGR", [8], [36, 48], "", PW, cancel="CANCELLED 26 April 1989 without replacement."),
    40: D("/40A (1 Oct 1975)", "Receptacle", "Wide flange mount receptacle, prewired", "Flange", "P", "AGR", [8], [37, 49], "", PW, cancel="CANCELLED 26 April 1989 without replacement."),
    41: D("/41A (1 Oct 1975)", "Receptacle", "Wide flange mount receptacle, prewired", "Flange", "S", "AGR", [8], [36, 48], "", PW, cancel="CANCELLED 26 April 1989 without replacement."),
    48: D("/48A (1 Oct 1975)", "Plug", "Straight plug, RFI grounding, prewired", "Cable", "P", "AGR", [8], [39, 41], "", PW47, cancel="CANCELLED 26 April 1989 without replacement."),
    49: D("/49A (1 Oct 1975)", "Plug", "Straight plug, RFI grounding, prewired", "Cable", "S", "AGR", [8], [38, 40], "", PW47, cancel="CANCELLED 26 April 1989 without replacement."),
    42: D("/42A (1 Oct 1975)", "Plug", "Straight plug, RFI grounding", "Cable", "P", "GR", S8, [1, 3, 5, 7], "MS3475",
          "Rear hardware per MIL-C-83723/47 must be used; RFI spring strip with at least six fingers per inch. "),
    43: D("/43A (1 Oct 1975)", "Plug", "Straight plug, RFI grounding", "Cable", "S", "GR", S8, [2, 4, 6, 8], "MS3475",
          "Rear hardware per MIL-C-83723/47 must be used; RFI spring strip with at least six fingers per inch. "),
}
CLS = {"A": ("Aluminum", None), "R": ("Aluminum", None), "G": ("Stainless Steel", None), "H": ("Cold rolled steel", None)}
CLSDESC = {"A": "Class A (aluminum alloy QQ-A-367)", "R": "Class R (aluminum alloy QQ-A-367)", "G": "Class G (corrosion resistant steel QQ-S-763)",
           "H": "Class H (cold rolled steel QQ-S-637, solder contacts)"}
def cancelled(a): return bool(a.get("cancelled")) or str(a.get("status", "")).lower().startswith("cancel")
rows = []; SKIP = collections.Counter()
for sh, S in SHEETS.items():
    for a in ARR:
        if a["shell"] not in S["shells"]: continue
        if S["shells"] == [8] and a["arrangement"] not in ("8-2", "8-3", "8-4"): continue
        if cancelled(a): SKIP["cancelled"] += 1; continue
        if not a.get("contacts"): SKIP["no contacts"] += 1; continue
        sizes = [c["size"] for c in a["contacts"]]
        bd = ", ".join(f'{c["count"]} x #{c["size"]}' for c in a["contacts"])
        for cls in S["classes"]:
            mat = CLS[cls][0]
            if sh == 42 or sh == 43: mat = "Aluminum"   # sheet: "Shell shall be aluminum alloy" even for class G
            for pos in ["N"] + list(a.get("alternates") or []):
                pn = f"M83723/{sh:02d}{cls}{a['shell']:02d}{a['insert']:02d}{pos}"
                rows.append(dict(part_number=pn, spec="MIL-DTL-83723", series="Series I", prefix=f"M83723/{sh:02d}", connector_type=S["ctype"],
                    shell_style=S["style"], mounting_type=S["mount"], insert_arrangement=a["arrangement"], contact_size=", ".join(dict.fromkeys(sizes)),
                    contact_type=S["gender"], contact_count=a["total"], shell_size_letter=str(a["shell"]), shell_size_numeric=f"{a['shell']:02d}", keying=pos,
                    **{"class": cls}, shell_material=mat, shell_plating=None, termination_type="Solder" if cls == "H" else ("Prewired leads" if "prewired" in S["style"] else "Crimp"),
                    environment_type="Environment Resisting", shielding="RFI grounding spring" if sh in (42, 43) else None, mating_connectors=None,
                    compatible_contact_sizes=", ".join(dict.fromkeys(sizes)),
                    notes=(f"Series I, bayonet coupling (MIL-C-26482 style). {CLSDESC[cls]}. Arrangement {a['arrangement']}: {bd} (MIL-STD-1669A)"
                           + (", inactive for new design" if a.get("inactive") else "") + f". Insert position {pos}{' (normal)' if pos == 'N' else ''}. " + S["extra"]
                           + (S["cancel"] if S.get("cancel") else f"CANCELLED 26 April 1989 (MIL-C-83723{S['rev'].split(' ')[0]} Notice 2): future procurement under {S['ms']} of MIL-C-26482.")),
                    verified_source=f"MIL-{'DTL' if sh == 37 else 'C'}-83723{S['rev']} ({'ASSIST' if sh == 37 else 'ASSIST scan'}) + MIL-STD-1669A w/Change 2 arrangements",
                    _sh=sh, _key=(cls, a["shell"], a["insert"], pos)))
assert len({r["part_number"] for r in rows}) == len(rows)
idx = {(r["_sh"], r["_key"]): r["part_number"] for r in rows}
for r in rows:
    m = [idx.get((t, r["_key"])) for t in SHEETS[r["_sh"]]["mates"]]
    r["mating_connectors"] = "; ".join(x for x in m if x) or None
print("skipped:", dict(SKIP))
print(f"{'APPLY' if APPLY else 'DRY RUN'}: built {len(rows)}:", dict(collections.Counter(r["_sh"] for r in rows)))
db = sqlite3.connect(os.path.join(here, "..", "Data", "connectors.db"))
built = {r["part_number"] for r in rows}
key = lambda s: re.sub(r"[^A-Z0-9/]", "", s.upper())
fl = {key(p) for (p,) in db.execute("select distinct pn from flis_pn_nsn where pn like 'M83723/0%' or pn like 'M83723/1%' or pn like 'M83723/3%' or pn like 'M83723/4%'")}
good = {p for p in fl if re.fullmatch(r"M83723/(0[1-9]|1[0-4]|3[6-9]|4[0-389])[A-Z]\d{4}[A-Z]", p)}
print(f"DLA FLIS well-formed /01-/14,/42,/43: {len(good)}; built: {len(good & built)}")
miss = sorted(good - built); print("  not built:", len(miss), collections.Counter(p[7:10] for p in miss).most_common(20)); print("  ", miss[:60])
for pn in ("M83723/13R2255N", "M83723/02R2255N", "M83723/09H1098N", "M83723/42R1626N"):
    r = next((x for x in rows if x["part_number"] == pn), None)
    print(" ", pn, "->", "NOT BUILT" if not r else f"{r['insert_arrangement']} {r['contact_count']}x{r['contact_size']} | mates {r['mating_connectors']}")
if APPLY:
    db.execute("delete from connectors where prefix in (%s)" % ",".join(f"'M83723/{t:02d}'" for t in SHEETS))
    keys = [k for k in rows[0] if not k.startswith("_")]
    db.executemany(f"insert into connectors ({','.join(chr(34)+k+chr(34) for k in keys)}) values ({','.join('?'*len(keys))})", [tuple(r[k] for k in keys) for r in rows])
    db.commit(); print("COMMITTED")
