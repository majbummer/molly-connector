"""Build the slimmed, gzipped database that the live site downloads.
The master Data/connectors.db is never changed. The deploy copy drops tables the site never reads
(hidden *_unverified rows and *_bak backups stay in the master copy only), is VACUUMed, then gzipped.
Output: Data/deploy/connectors.db.gz"""
import sqlite3, shutil, gzip, os, time, sys
here = os.path.dirname(os.path.abspath(__file__))
src = os.path.join(here, "..", "Data", "connectors.db")
outdir = os.path.join(here, "..", "Data", "deploy"); os.makedirs(outdir, exist_ok=True)
tmp = os.path.join(outdir, "connectors.db"); gz = tmp + ".gz"
t = time.time()
s = sqlite3.connect(src); d = sqlite3.connect(tmp)
s.backup(d); s.close()
# Hidden part numbers: keep only part number, prefix and reason, so the site can say why a part is not listed
d.execute("drop table if exists hidden_reasons"); d.execute("drop table if exists hidden_parts")
d.execute("create table hidden_reasons (id integer primary key, reason text)")
d.execute("insert into hidden_reasons (reason) select distinct hidden_reason from connectors_unverified")
d.execute("create table hidden_parts (part_number text primary key, prefix text, reason_id integer) without rowid")
d.execute("""insert or ignore into hidden_parts select u.part_number, u.prefix, r.id from connectors_unverified u
             join hidden_reasons r on r.reason is u.hidden_reason where u.part_number not in (select part_number from connectors)""")
d.execute("create index idx_hidden_prefix on hidden_parts(prefix)")
# Sheet list for /sheet and sitemap-sheets.xml (a grouped scan of every row is too slow to run on the first request)
d.execute("drop table if exists sheet_index")
d.execute("""create table sheet_index as select prefix, min(spec) spec, min(series) series, min(shell_style) shell_style,
             count(*) parts, coalesce(sum(qpl_status = 'qualified'), 0) qualified from connectors
             where prefix is not null and spec not like 'Molex%' group by prefix having count(*) >= 20""")
d.commit()
drop = [n for (n,) in d.execute("select name from sqlite_master where type='table'") if n.endswith("_unverified") or "_bak" in n]
for n in drop: d.execute(f'drop table "{n}"')
d.commit(); d.execute("vacuum"); d.close()
with open(tmp, "rb") as f, gzip.open(gz, "wb", compresslevel=6) as g: shutil.copyfileobj(f, g, 16 << 20)
print("dropped:", ", ".join(drop))
print(f"master {os.path.getsize(src)/1e6:.0f} MB -> deploy db {os.path.getsize(tmp)/1e6:.0f} MB -> gz {os.path.getsize(gz)/1e6:.0f} MB in {time.time()-t:.0f}s")
os.remove(tmp)
