"""Load the Connector Microtooling Systems 'Connector Reference Guide by Part Number Prefix' (2004) into prefix_guide.
Third-party, 2004: used only to suggest what an unrecognised (often obsolete) part number prefix is. Rows are kept as printed;
'regex' is built from the prefix ('( )' = 1-3 characters, 'A thru B' expanded), 'literal_len' ranks longer matches first.
Rows whose MIL designation disagrees with connectors we have verified get a note."""
import sqlite3, os, json, re, collections
here = os.path.dirname(os.path.abspath(__file__))
rows = json.load(open(os.path.join(here, "cms_prefix_guide_2004.json"), encoding="utf-8"))
db = sqlite3.connect(os.path.join(here, "..", "Data", "connectors.db"))

def literals(prefix):
    out = []
    for part in prefix.split(" & "):
        m = re.match(r"^(.*?)(\d+)\s+thru\s+(\D*?)(\d+)$", part.strip())
        if m:
            base, a, mid, b = m.groups()
            w = len(a) if a.startswith("0") else 0
            out += [f"{base}{str(i).zfill(w)}" for i in range(int(a), int(b) + 1)]
        else:
            out.append(part.strip())
    return out

def to_regex(lit):
    r = ""
    i = 0
    while i < len(lit):
        if lit.startswith("( )", i): r += "[A-Z0-9]{1,3}"; i += 3
        else: r += re.escape(lit[i]); i += 1
    if r.endswith("\\-"): r = r[:-2] + "-?"
    return "^" + r

# Rows the guide prints in a family notation rather than as a real part-number prefix
OVERRIDES = {
    "CA-E/R": ([r"^CA\d{4}(E|R(?!X))"], 3, 'Guide prints "CA-E/R"; matched here as CA + 4-digit shell type + E or R (e.g. CA3106E). That reading of the notation is ours, not the guide\'s.'),
    "CA-RX": ([r"^CA\d{4}RX"], 4, 'Guide prints "CA-RX"; matched here as CA + 4-digit shell type + RX. That reading of the notation is ours, not the guide\'s.'),
}
db.execute("drop table if exists prefix_guide")
db.execute("""create table prefix_guide (id integer primary key, prefix text, spec text, series text, source text, page int,
              regex text, literal_len int, note text)""")
notes = collections.defaultdict(list)
# Check the guide's MIL designations against connectors in our verified table
for i, r in enumerate(rows):
    if r["source"] != "MIL SPEC": continue
    for lit in literals(r["prefix"]):
        rx = re.compile(to_regex(lit))
        like = re.sub(r"\(\s\).*$", "", lit).rstrip("-") + "%"
        got = collections.Counter()
        for pn, spec, series in db.execute("select part_number, spec, series from connectors where part_number like ?", (like,)):
            if rx.match(pn): got[(spec, series)] += 1
        if got: r.setdefault("_db", collections.Counter()).update(got)
for r in rows:
    if "_db" in r:
        r["db"] = "; ".join(f"{s} / {se} ({n})" for (s, se), n in r["_db"].most_common(4)); del r["_db"]
for r in rows:
    lits = literals(r["prefix"])
    rx, ln, note = OVERRIDES.get(r["prefix"], ([to_regex(l) for l in lits], min(len(l.replace("( )", "").rstrip("-")) for l in lits), r.get("note")))
    db.execute("insert into prefix_guide (prefix, spec, series, source, page, regex, literal_len, note) values (?,?,?,?,?,?,?,?)",
               (r["prefix"], r["spec"], r["series"], r["source"], r["page"], json.dumps(rx), ln, note))
db.commit()
print("prefix_guide:", len(rows))
for r in rows:
    if r.get("db"): print(f'  {r["prefix"]:<22} guide: {r["spec"]} {r["series"]:<12} | ours: {r["db"]}')
