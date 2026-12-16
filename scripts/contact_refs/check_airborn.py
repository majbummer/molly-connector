"""Compare the 'Molex / Military Cross Reference' and 'Molex / Airborn Cross Reference' rows against the Airborn (Molex)
military cross reference charts 987652-9201 (M32139), -9202 (M55302), -9203 (M83513). Pairs are in airborn_pairs.json.
--apply: stamp verified_source on rows that match a chart pair; report the rest (nothing is changed for them)."""
import sqlite3, os, json, sys, collections
here = os.path.dirname(os.path.abspath(__file__))
pairs = json.load(open(os.path.join(here, "airborn_pairs.json")))
SRC = {"M32139": "Airborn (Molex) M32139 Military Cross Reference Chart 987652-9201",
       "M55302": "Airborn (Molex) M55302 Military Cross Reference Chart 987652-9202",
       "M83513": "Airborn (Molex) M83513 Military Cross Reference Chart 987652-9203"}
chart = {(m.replace("(S)", ""), a) for m, a, _ in pairs}
fam = {(m.replace("(S)", ""), a): f for m, a, f in pairs}
db = sqlite3.connect(os.path.join(here, "..", "..", "Data", "connectors.db"))
rows = db.execute("select part_number, spec, mating_connectors from connectors where spec in ('Molex / Military Cross Reference', 'Molex / Airborn Cross Reference')").fetchall()
match, nomatch = [], []
for pn, spec, mate in rows:
    key = (pn, mate) if spec.endswith("Military Cross Reference") else (mate, pn)
    key = (key[0].replace("(S)", ""), key[1])   # "(S)" = space class designator printed after the military number
    if key not in chart and (key[0], key[1].split("/")[0]) in chart:   # chart prints e.g. WB20SD9/12; the pair list kept WB20SD9
        key = (key[0], key[1].split("/")[0])
    (match if key in chart else nomatch).append((pn, spec, mate, key))
seen = {r[3] for r in match}
missing = [k for k in chart if k not in seen]
print("db rows", len(rows), "| match chart", len(match), "| not in chart", len(nomatch))
print("chart pairs", len(chart), "| chart pairs with no db row (either direction)", len(missing))
print("examples not in chart:", [r[:3] for r in nomatch[:8]])
print("examples missing from db:", missing[:8])
print(collections.Counter(fam[k] for k in missing))
if "--apply" in sys.argv:
    for pn, spec, mate, key in match:
        db.execute("update connectors set verified_source = ? where part_number = ? and spec = ?", (SRC[fam[key]], pn, spec))
    db.commit(); print("stamped", len(match))
