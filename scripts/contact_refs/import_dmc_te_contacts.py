"""Import two contact references and use them to fill gaps / add missing M39029 contacts.

Sources (data files next to this script, extracted from the PDFs):
  dmc_power_contacts_2026.json  DMC (Daniels) "M39029 Tooling Guide for Power Contacts" wall chart, 2026 (ERGO edition).
                                One row per contact per connector family section (30 sections), as printed:
                                current PN, superseded PN, P/S, mating end, wire barrel, wire range, DMC crimp positioners
                                (AF8, AFM8, MH860, 1716P-1, 39-000, WA23 locator/die) and DMC insertion / removal tools.
  te_deutsch_qrg_2024.json      TE DEUTSCH "QPL Contacts Quick Reference Guide" 1-1773735-3 (06/24):
                                M39029 <-> TE part number, M81969 insertion / withdraw, M22520 crimp tool / positioner.
  dmc_tool_map.json             DMC tool name -> M22520 / M81969 number, taken from pairs already printed in this database's
                                contact notes (Daniels tooling guide TG-BK Rev C.1).
  superseded_aliases.json       Superseded number -> current M39029 (aliases printed 2+ times in the chart, or the only alias).

What it does:
  1. contact_tooling_refs table (per source, per connector family) - shown on the Contacts page.
  2. contact_equivalents: TE DEUTSCH part numbers, superseded MS / old M39029 numbers.
  3. Existing contacts: fills EMPTY fields only (crimp tool, positioner, insertion, extraction, wire range). Never overwrites.
  4. Adds M39029 contacts that the chart lists but the contacts table does not have.
Re-runnable."""
import sqlite3, os, json, re, collections

here = os.path.dirname(os.path.abspath(__file__))
def load(n): return json.load(open(os.path.join(here, n), encoding="utf-8"))
dmc, te, tmap, alias = load("dmc_power_contacts_2026.json"), load("te_deutsch_qrg_2024.json"), load("dmc_tool_map.json"), load("superseded_aliases.json")
SRC_DMC = "DMC M39029 Tooling Guide for Power Contacts (2026 wall chart)"
SRC_TE = "TE DEUTSCH QPL Contacts Quick Reference Guide 1-1773735-3 (06/24)"

db = sqlite3.connect(os.path.join(here, "..", "..", "Data", "connectors.db"))
db.row_factory = sqlite3.Row
db.execute("""create table if not exists contact_tooling_refs (
    mil_pn text not null, source text not null, section integer, connector text, superseded text, maker_pn text,
    mating_end text, wire_barrel text, wire_range text,
    af8 text, afm8 text, mh860 text, p1716 text, p39000 text, wa23_locator text, wa23_die text,
    insertion text, removal text, m22520_crimp text, m22520_positioner text, m81969_insertion text, m81969_withdraw text, note text)""")
db.execute("create index if not exists ix_ctr_mil on contact_tooling_refs(mil_pn)")
db.execute("delete from contact_tooling_refs where source in (?, ?)", (SRC_DMC, SRC_TE))
for r in dmc:
    db.execute("""insert into contact_tooling_refs (mil_pn, source, section, connector, superseded, mating_end, wire_barrel, wire_range,
                  af8, afm8, mh860, p1716, p39000, wa23_locator, wa23_die, insertion, removal) values (?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?)""",
               (r["cur"], SRC_DMC, r["section"], r["connector"], r["sup"], r["mate"], r["barrel"], r["range"], r["af8"], r["afm8"],
                r["mh860"], r["p1716"], r["p39000"], r["wa23loc"], r["wa23die"], r["ins"], r["rem"]))
def mlist(s, pre):
    out = []
    for x in re.split(r",", s or ""):
        x = x.strip().replace("BLUE", " (blue)")
        if not re.search(r"\d", x): continue
        if re.match(r"^M\d+/", x): out.append(x)
        else: out.append(pre + x.lstrip("/"))
    return ", ".join(out) or None
for t in te:
    ins, wd, cr, pos = (t["cols"] + ["", "", "", ""])[:4]
    db.execute("""insert into contact_tooling_refs (mil_pn, source, connector, maker_pn, wire_barrel, m81969_insertion, m81969_withdraw,
                  m22520_crimp, m22520_positioner, note) values (?,?,?,?,?,?,?,?,?,?)""",
               (t["mil"], SRC_TE, t["family"], t["pn"], t["size"], mlist(ins, "M81969/"), mlist(wd, "M81969/"),
                mlist(cr, "M22520/"), mlist(pos, "M22520/"), t["note"]))

# 2. equivalents
db.execute("""create table if not exists contact_equivalents (mil_pn text not null, maker text not null, maker_pn text not null,
              source text, primary key (maker, maker_pn))""")
db.execute("delete from contact_equivalents where maker in ('TE DEUTSCH', 'Superseded number')")
for t in te:
    db.execute("insert or replace into contact_equivalents values (?,?,?,?)", (t["mil"], "TE DEUTSCH", t["pn"], SRC_TE))
for a, c in alias.items():
    db.execute("insert or replace into contact_equivalents values (?,?,?,?)", (c, "Superseded number", a, SRC_DMC))

# helpers
def m22520(name):
    v = tmap.get(name)
    return v[0].split(" (")[0] if v else None
FAMILY = {"af8": ("AF8", "M22520/1-01"), "afm8": ("AFM8", "M22520/2-01"), "mh860": ("MH860", "M22520/7-01"),
          "p1716": ("1716P-1", "M22520/45-01 (QPL pending per DMC)"), "p39000": ("39-000", "M22520/34-01"),
          "wa23loc": ("WA23", "M22520/23-01")}
def tools_from_dmc(rows):
    """first crimp family listed (AF8, AFM8, MH860 ...) that has a positioner, consistent across sections"""
    for f, (fam, tool) in FAMILY.items():
        vals = {r[f] for r in rows if r[f] and r[f] not in ("AFFIXED TO HEAD",)}
        if len(vals) == 1:
            loc = vals.pop().split()[0]
            return fam, tool, m22520(loc) or f"Daniels {loc}", loc
    return None, None, None, None
def ins_map(s):
    if not s or s in ("BY HAND",): return s
    parts = [p.strip() for p in s.split(" or ")]
    return " or ".join(f"{m22520(p) or p}" + (f" (Daniels {p})" if m22520(p) else "") for p in parts)
def rng(s):
    m = re.match(r"^(\d+)(?:-(\d+))?$", s or "")
    if not m: return None, None
    return int(m.group(1)), int(m.group(2) or m.group(1))

by = collections.defaultdict(list)
for r in dmc: by[r["cur"]].append(r)
teby = {t["mil"]: t for t in te}
have = {r["part_number"]: dict(r) for r in db.execute("select * from contacts")}

# 3. fill empty fields on existing contacts
filled = collections.Counter()
for pn, row in have.items():
    if not pn.startswith("M39029/"): continue
    upd, why = {}, []
    t = teby.get(pn)
    if t:
        ins, wd, cr, pos = (t["cols"] + ["", "", "", ""])[:4]
        if not row["crimper_tool"] and mlist(cr, "M22520/"):
            upd["crimper_tool"] = mlist(cr, "M22520/").split(", ")[0]
            if not row["positioner"] and mlist(pos, "M22520/"): upd["positioner"] = mlist(pos, "M22520/").split(", ")[0]
        if not row["inserter_tool"] and mlist(ins, "M81969/"): upd["inserter_tool"] = mlist(ins, "M81969/").replace(", ", " or ")
        if not row["extractor_tool"] and mlist(wd, "M81969/"): upd["extractor_tool"] = mlist(wd, "M81969/").replace(", ", " or ")
        if upd: why.append("TE DEUTSCH QRG (06/24)")
    rows = by.get(pn, [])
    ranges = {r["range"] for r in rows if r["range"]}
    if not row["wire_gauge_range"] and len(ranges) == 1:
        lo, hi = rng(next(iter(ranges)))
        upd.update(wire_gauge_range=next(iter(ranges)), wire_gauge_min=lo, wire_gauge_max=hi); why.append("DMC 2026 chart (wire range)")
    if not row["crimper_tool"] and "crimper_tool" not in upd and rows:
        fam, tool, posn, loc = tools_from_dmc(rows)
        if tool:
            upd.update(crimper_tool=tool.split(" (")[0], positioner=posn, locator=loc, tool_family=fam); why.append("DMC 2026 chart (crimp)")
    if upd:
        for k in upd: filled[k] += 1
        upd["notes"] = (row["notes"] or "") + f" Empty fields filled from: {', '.join(why)}."
        db.execute(f"update contacts set {', '.join(k + ' = ?' for k in upd)} where part_number = ?", (*upd.values(), pn))

# 4. add contacts the chart lists that are missing
added = []
for pn, rows in by.items():
    if pn in have: continue
    r0 = rows[0]
    sizes = {(r["mate"], r["barrel"]) for r in rows}
    ranges = {r["range"] for r in rows if r["range"]}
    mate, barrel = r0["mate"], r0["barrel"]
    size = barrel if barrel in ("22D", "22M") else mate
    gender = "Pin" if r0["ps"] == "P" else "Socket"
    lo, hi = rng(next(iter(ranges))) if len(ranges) == 1 else (None, None)
    fam, tool, posn, loc = tools_from_dmc(rows)
    t = teby.get(pn)
    ins = {r["ins"] for r in rows if r["ins"]}; rem = {r["rem"] for r in rows if r["rem"]}
    inserter = ins_map(next(iter(ins))) if len(ins) == 1 else None
    extractor = ins_map(next(iter(rem))) if len(rem) == 1 else None
    if t:
        i2, w2, c2, p2 = (t["cols"] + ["", "", "", ""])[:4]
        tool = tool or (mlist(c2, "M22520/") or "").split(", ")[0] or None
        posn = posn or (mlist(p2, "M22520/") or "").split(", ")[0] or None
        inserter = inserter or (mlist(i2, "M81969/") or "").replace(", ", " or ") or None
        extractor = extractor or (mlist(w2, "M81969/") or "").replace(", ", " or ") or None
    specs = "; ".join(sorted({r["connector"] for r in rows}))
    notes = (f"Size {size} {gender.lower()}. DMC 2026 chart: mating end {mate}, wire barrel {barrel}, wire range "
             f"{', '.join(sorted(ranges)) or 'not listed'}; listed under {specs}. "
             + (f"Superseded number(s): {', '.join(sorted({r['sup'] for r in rows if r['sup']}))}. " if any(r["sup"] for r in rows) else "")
             + (f"Insertion / removal (DMC): {', '.join(sorted(ins))} / {', '.join(sorted(rem))}. " if ins else "")
             + (f"TE DEUTSCH {t['pn']}. " if t else "")
             + ("Mating / barrel differ between chart sections - check the connector family. " if len(sizes) > 1 else "")
             + "Strip length not in the sources on file - use the approved work instruction. "
             + f"Source: {SRC_DMC}" + (f"; {SRC_TE}" if t else "") + ".")
    db.execute("""insert into contacts (part_number, slash_sheet, contact_size, contact_type, gender, wire_gauge_min, wire_gauge_max,
                  wire_gauge_range, termination, compatible_specs, crimper_tool, positioner, locator, inserter_tool, extractor_tool,
                  tool_family, notes) values (?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?)""",
               (pn, "/" + pn.split("/")[1].split("-")[0], size, r0["ps"], gender, lo, hi,
                next(iter(ranges)) if len(ranges) == 1 else (", ".join(sorted(ranges)) or None), "Crimp", specs,
                tool.split(" (")[0] if tool else None, posn, loc, inserter, extractor, fam, notes))
    added.append(pn)
db.commit()
print("tooling refs:", db.execute("select count(*) from contact_tooling_refs").fetchone()[0])
print("equivalents:", dict(db.execute("select maker, count(*) from contact_equivalents group by maker").fetchall()))
print("filled on existing contacts:", dict(filled))
print("added contacts:", len(added), added)
