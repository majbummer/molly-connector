"""M83723 Series III: shell 8 was written as one digit (M83723/71A8026). The DLA QPL-83723 part-number example
(M83723/72W0808N) uses two digits, so rename to M83723/71A0802N, in part_number and mating_connectors."""
import sqlite3, re
d = sqlite3.connect('Data/connectors.db')
P = re.compile(r'\b(M83723/\d\d[A-Z])8(\d\d[A-Z0-9])\b')
rows = d.execute("select rowid, part_number, mating_connectors, notes from connectors where part_number glob 'M83723/[0-9][0-9][A-Z]8[0-9][0-9][A-Z0-9]'").fetchall()
for rid, pn, mates, notes in rows:
    new = P.sub(r'\g<1>08\g<2>', pn)
    m2 = P.sub(r'\g<1>08\g<2>', mates or '') or mates
    n2 = (notes or '') + (' ' if notes else '') + 'Shell 8 written as 08 per the DLA QPL-83723 part number example (M83723/72W0808N).'
    d.execute("update connectors set part_number=?, mating_connectors=?, notes=? where rowid=?", (new, m2, n2, rid))
d.commit()
print('renamed', len(rows))
print(d.execute("select part_number, mating_connectors, shell_size_numeric from connectors where part_number='M83723/71A0802N'").fetchone())
print('left in old form:', d.execute("select count(*) from connectors where part_number glob 'M83723/[0-9][0-9][A-Z]8[0-9][0-9][A-Z0-9]' or mating_connectors glob '*M83723/[0-9][0-9][A-Z]8[0-9][0-9]*'").fetchone()[0])
print('shell_size_numeric used elsewhere:', d.execute("select shell_size_numeric, count(*) from connectors where part_number like 'M83723/7%' group by 1").fetchall())
