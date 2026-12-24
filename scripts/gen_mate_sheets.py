"""Add the MS sheets that other MS sheets name as mates but the database did not have (Dec 2026).
Combinations come from the QPL listings on file (QPL-38999 and QPL-26482 supplemental information sheets): every
class / finish or termination type / contact style / shell / insert a listed supplier is qualified for. Contact size and
count come from an existing row with the same shell and arrangement (MS27466 for series I, MS27472 for series II,
MS3470 for 26482 series 2); positions are the ones the template sheet carries.
Sheets: MS27469, MS27470, MS27471 (series I hermetic, class Y/H), MS27475-MS27478 (series II hermetic),
MS27479 (series II crimp wall mount), MS27652, MS27653, MS27654, MS27661, MS27662 (series I),
MS3440, MS3442, MS3443, MS3449 (26482 series 2 class H), MS3477, MS3479 (26482 series 2 class N).
python gen_mate_sheets.py [--apply]"""
import sqlite3, os, sys, re, json
from collections import defaultdict
here = os.path.dirname(os.path.abspath(__file__)); APPLY = "--apply" in sys.argv
db = sqlite3.connect(os.path.join(here, "..", "Data", "connectors.db")); db.row_factory = sqlite3.Row
Tok = lambda s: [t.strip() for t in re.split(r'[,;]', s or '') if t.strip()]
Bare = lambda t: re.sub(r'[\*#].*$', '', t).strip()
INFO = {  # sheet: (series, style, mounting, kind, revision/notes)
 "MS27469": ("Series I", "Wall Mount Receptacle, Hermetic", "Panel Wall", "herm", "MS27469H w/Amd 1"),
 "MS27470": ("Series I", "Jam Nut Receptacle, Hermetic", "Jam Nut", "herm", "MS27470H w/Amd 2"),
 "MS27471": ("Series I", "Solder Mount Receptacle, Hermetic", "Solder Mount", "herm", "MS27471G w/Amd 1"),
 "MS27475": ("Series II", "Wall Mount Receptacle, Hermetic", "Panel Wall", "herm", "MS27475G"),
 "MS27476": ("Series II", "Box Mount Receptacle, Hermetic", "Panel Box", "herm", "MS27476G w/Amd 1"),
 "MS27477": ("Series II", "Jam Nut Receptacle, Hermetic", "Jam Nut", "herm", "MS27477J w/Amd 1"),
 "MS27478": ("Series II", "Solder Mount Receptacle, Hermetic", "Solder Mount", "herm", "MS27478G w/Amd 1"),
 "MS27479": ("Series II", "Wall Mount Receptacle", "Panel Wall", "crimp", "MS27479G w/Amd 1 - inactive for new design after 27 Jun 2012, use MS27472"),
 "MS27652": ("Series I", "Wall Mount Receptacle", "Panel Wall", "crimp", "MS27652B w/Amd 2 - inactive for new design after 13 Aug 1974, use MS27466"),
 "MS27653": ("Series I", "Straight Plug", "Cable", "crimp", "MS27653B w/Amd 2 - inactive for new design after 13 Aug 1974, use MS27467"),
 "MS27654": ("Series I", "Wall Mount Receptacle, Back Panel Mount", "Panel Wall", "crimp", "MS27654D w/Amd 2 - inactive for new design after 20 Feb 1978, use MS27656"),
 "MS27661": ("Series I", "Lanyard Release Plug (fail-safe)", "Cable", "crimp", "MS27661F w/Amd 1 - class E inactive for new design"),
 "MS27662": ("Series I", "Thru-Bulkhead Receptacle", "Thru-Bulkhead", "feed", "MS27662E w/Amd 2"),
 "MS3440": ("Series 2", "Narrow Flange Receptacle, Hermetic (solder pin)", "Panel Wall", "h26", "MS3440D w/Amd 1 - inactive for new design after 15 Dec 1998"),
 "MS3442": ("Series 2", "Wide Flange Receptacle, Hermetic (solder pin)", "Panel Wall", "h26", "MS3442C w/Amd 1 - inactive for new design after 15 Dec 1998"),
 "MS3443": ("Series 2", "Solder or Welded Flange Receptacle, Hermetic (solder pin)", "Solder Mount", "h26", "MS3443C w/Amd 1 - inactive for new design after 15 Dec 1998; termination C supersedes A and B"),
 "MS3449": ("Series 2", "Single Hole Mount Receptacle, Hermetic (solder pin)", "Jam Nut", "h26", "MS3449E w/Amd 1 - inactive for new design after 15 Dec 1998"),
 "MS3477": ("Series 2", "Box Mount Receptacle, Hermetic, Solderless (crimp)", "Panel Box", "h26", "MS3477B w/Amd 1"),
 "MS3479": ("Series 2", "Jam Nut Receptacle, Hermetic, Solderless (crimp)", "Jam Nut", "h26", "MS3479C w/Amd 1"),
}
FIN = {"B": ("Aluminum", "Cadmium, olive drab"), "C": ("Aluminum", "Anodic (nonconductive)"), "D": ("Steel", "Fused tin"),
       "E": ("Stainless Steel", "Passivated"), "F": ("Aluminum", "Electroless nickel"), "N": ("Stainless Steel", "Nickel (electrodeposited)")}
TERM26 = {"A": ("Stainless Steel", "Solder cup"), "B": ("Stainless Steel", "Eyelet"), "C": ("Ferrous Alloy", "Solder cup"), "D": ("Ferrous Alloy", "Crimp")}
STY = {"P": ("P", "pin"), "S": ("S", "socket"), "X": ("P", "pin, eyelet"), "Z": ("S", "socket, eyelet"), "C": ("P", "pin, feed-through"),
       "D": ("S", "socket, feed-through"), "H": ("P", "pin, 1500-cycle"), "J": ("S", "socket, 1500-cycle")}
# templates: (shell, arrangement, P/S) -> list of (row, position)
def templates(prefix, rx):
    t = defaultdict(dict)
    for r in db.execute("SELECT * FROM connectors WHERE prefix=?", (prefix,)):
        m = rx.match(r["part_number"][len(prefix):])
        if not m: continue
        sh, ar, ct, pos = m.group("sh"), m.group("ar"), m.group("ct"), m.group("pos") or ""
        if ct not in "PS": continue
        t[(sh.lstrip('0'), ar.lstrip('0'), ct)].setdefault(pos, dict(r))
    return t
r38 = re.compile(r'^[A-Z](?P<sh>\d{1,2})[A-Z](?P<ar>\d{1,3})(?P<ct>[A-Z])(?P<pos>[A-D])?$')
r26 = re.compile(r'^[A-Z]{1,2}(?P<sh>\d{1,2})-(?P<ar>\d{1,3})(?P<ct>[PS])(?P<pos>[WXYZ])?$')
T = {"I": templates("MS27466", r38), "II": templates("MS27472", r38), "2": templates("MS3470", r26)}
rows = []; skipped = defaultdict(int); built_from_std = defaultdict(int)
here_ = os.path.dirname(os.path.abspath(__file__))
A1560 = {(str(a["shell"]), str(a["insert"]), a["series"]): a for a in json.load(open(os.path.join(here_, "mil-std-1560c-inserts.json")))["arrangements"]}
A1669 = {(str(a["shell"]), str(a["insert"])): a for a in json.load(open(os.path.join(here_, "mil-std-1669a-inserts.json")))["arrangements"]}
# MIL-STD-1560C arrangements marked "Applicable to MIL-DTL-27599 only" (left out of the 1560C file) that QPL-38999 lists on these
# shared 27599/38999 MS sheets: contacts as printed in 1560C figures 1, 10 and 14
ONLY27599 = {("8", "3", "II"): (3, "20"), ("8", "44", "II"): (4, "22"), ("16", "42", "II"): (42, "22"), ("9", "3", "I/III/IV"): (3, "20")}
for (sh_, in_, se_), (n_, sz_) in ONLY27599.items():
    A1560.setdefault((sh_, in_, se_), {"shell": int(sh_), "insert": int(in_), "series": se_, "inactive": False, "only27599": True,
                                        "contacts": [{"count": n_, "size": sz_}], "total": n_})
for sheet, (ser, style, mount, kind, rev) in INFO.items():
    combos = set()
    if kind == "h26":
        for cl, st, sh in db.execute("SELECT classes, styles, shells_json FROM qpl_sis WHERE gov_sheet=?", (sheet,)):
            cls = cl.split()[0]; terms = [x.strip() for x in cl.split(':')[1].split(',')]
            for k, lst in json.loads(sh).items():
                shell = re.match(r'\d+', k).group(); kt = k[len(shell):]
                for term in ([kt] if kt else terms):
                    for ins in lst:
                        for s in Tok(st): combos.add((cls, term, s, shell, Bare(ins)))
    else:
        for cl, fi, st, ins in db.execute("SELECT classes, finishes, styles, inserts_json FROM qpl_listings WHERE gov_sheet=?", (sheet,)):
            for k, lst in json.loads(ins).items():
                for i in lst:
                    for c in Tok(cl):
                        for f in Tok(fi):
                            for s in Tok(st):
                                if Bare(s) in STY: combos.add((Bare(c), Bare(f), Bare(s), k, Bare(i)))
    tmpl = T["2"] if kind == "h26" else T["I" if ser == "Series I" else "II"]
    for cls, fz, s, shell, ins in sorted(combos):
        ct, sdesc = STY.get(s, (s, s))
        key = (shell, ins, ct)
        if key in tmpl: entries = tmpl[key]; arrsrc = None
        else:
            # arrangement not on the template sheet: take contacts from MIL-STD-1560C / 1669A and shell-level fields from any template row of that shell
            if kind == "h26": a = A1669.get((shell, ins)); poss = [""] + (a or {}).get("alternates", []) if a else []
            else:
                a = A1560.get((shell, ins, "II" if ser == "Series II" else "I/III/IV"))
                poss = ["", "A", "D"] if shell in ("8", "9") else ["", "A", "B", "C", "D"]
            base = next((v for k, v in tmpl.items() if k[0] == shell and k[2] == ct), None)
            if not a or not base: skipped[sheet] += 1; continue
            t0 = dict(next(iter(base.values())))
            sizes = [c["size"] for c in a["contacts"]]
            t0["insert_arrangement"] = ins; t0["contact_size"] = "; ".join(dict.fromkeys(sizes)); t0["compatible_contact_sizes"] = t0["contact_size"]
            t0["contact_count"] = a["total"]
            entries = {}
            for p_ in poss:
                e = dict(t0); e["keying"] = p_ or ("N" if kind != "h26" else None); entries[p_] = e
            arrsrc = "MIL-STD-1669A" if kind == "h26" else "MIL-STD-1560C"
            built_from_std[sheet] += 1
        for pos, t in entries.items():
            r = dict(t)
            if kind == "h26":
                r["part_number"] = f"{sheet}{cls}{shell}{fz}{ins}{s}{pos}"
                mat, term = TERM26[fz]
                r["shell_material"], r["shell_plating"] = mat, None
                r["termination_type"] = term; r["environment_type"] = "Hermetic"
                r["notes"] = f"Series 2, class {cls} ({'hermetic seal' if cls == 'H' else 'hermetic seal, crimp termination'}); termination type {fz}: {term.lower()}, {mat.lower()} shell (MIL-DTL-26482J 1.2.3). {rev}."
            else:
                pos38 = pos
                r["part_number"] = f"{sheet}{cls}{shell}{fz}{ins}{s}{pos38}"
                mat, plat = FIN.get(fz, (r["shell_material"], r["shell_plating"]))
                r["shell_material"], r["shell_plating"] = mat, plat
                r["termination_type"] = "Solder cup" if kind == "herm" and s in "PS" else "Eyelet" if s in "XZ" else "Feed-through" if s in "CD" else "Crimp"
                r["environment_type"] = "Hermetic" if kind == "herm" else r["environment_type"]
                r["notes"] = f"{ser}, class {cls}; finish {fz} ({plat.lower()}); contact style {s} ({sdesc}). {rev}."
                if arrsrc and a.get("only27599"): r["notes"] += f" Insert arrangement {shell}-{ins} is marked 'Applicable to MIL-DTL-27599 only' in MIL-STD-1560C, but QPL-38999 lists it for {sheet}."
            r["prefix"] = sheet; r["class"] = cls; r["series"] = ser; r["shell_style"] = style; r["mounting_type"] = mount
            r["connector_type"] = "Plug" if "Plug" in style else "Receptacle"  # template rows can be either gender
            r["contact_type"] = ct; r["mating_connectors"] = None; r["qpl_status"] = "qualified"
            r["verified_source"] = f"QPL-built: {rev} PIN + {'QPL-26482' if kind == 'h26' else 'QPL-38999'} supplemental information sheet listing (class, {'termination' if kind == 'h26' else 'finish'}, contact style, shell and insert) + {'MIL-STD-1669A' if kind == 'h26' else 'MIL-STD-1560C'} arrangement"
            rows.append(r)
from collections import Counter
print(Counter(r["prefix"] for r in rows)); print("combos built from the arrangement standard:", dict(built_from_std)); print("skipped (arrangement not in the standard file):", dict(skipped))
print(rows[0]["part_number"], rows[-1]["part_number"])
if APPLY and rows:
    cols = list(rows[0].keys())
    db.execute("DELETE FROM connectors WHERE prefix IN (%s)" % ",".join("?" * len(INFO)), list(INFO))
    db.executemany(f"INSERT OR REPLACE INTO connectors ({','.join(cols)}) VALUES ({','.join('?'*len(cols))})", [[r[c] for c in cols] for r in rows])
    db.commit(); print("COMMITTED")
