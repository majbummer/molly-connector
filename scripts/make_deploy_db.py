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
drop = [n for (n,) in d.execute("select name from sqlite_master where type='table'") if n.endswith("_unverified") or "_bak" in n]
for n in drop: d.execute(f'drop table "{n}"')
d.commit(); d.execute("vacuum"); d.close()
with open(tmp, "rb") as f, gzip.open(gz, "wb", compresslevel=6) as g: shutil.copyfileobj(f, g, 16 << 20)
print("dropped:", ", ".join(drop))
print(f"master {os.path.getsize(src)/1e6:.0f} MB -> deploy db {os.path.getsize(tmp)/1e6:.0f} MB -> gz {os.path.getsize(gz)/1e6:.0f} MB in {time.time()-t:.0f}s")
os.remove(tmp)
