"""Cross-check every connector row against the QPL data on file and store the result in connectors.qpl_status:
  'qualified'      - at least one QPL supplier is listed for this sheet / class / (finish) / shell / insert / contact style
  'not qualified'  - the sheet is on the QPL, but no supplier is listed for this combination
  'sheet not on QPL' - the QPL on file lists no supplier for this sheet at all
  NULL             - no QPL on file for this family (or the part number form is not one the QPL lists)
Matching mirrors ConnectorService.GetQualifiedSources (QPL-38999, QPL-26482, QPL-83723 SIS, QPL-50151).
python qpl_status.py [--apply]"""
import sqlite3, os, sys, re, json
from collections import Counter, defaultdict
here = os.path.dirname(os.path.abspath(__file__)); APPLY = "--apply" in sys.argv
db = sqlite3.connect(os.path.join(here, "..", "Data", "connectors.db"))
Tok = lambda s: [t.strip() for t in re.split(r'[,;]', s or '') if t.strip()]
Bare = lambda t: re.sub(r'[\*#].*$', '', t).strip()
L = defaultdict(list)
for sheet, cl, fi, st, ins in db.execute("SELECT gov_sheet, classes, finishes, styles, inserts_json FROM qpl_listings"):
    L[sheet].append(({Bare(x) for x in Tok(cl)}, {Bare(x) for x in Tok(fi)}, {Bare(x) for x in Tok(st)},
                     {k: {Bare(x).split(' ')[0] for x in v} for k, v in json.loads(ins or '{}').items()}))
S = defaultdict(list)
for sheet, cl, st, sh in db.execute("SELECT gov_sheet, classes, styles, shells_json FROM qpl_sis"):
    S[sheet].append(({Bare(x) for x in Tok(cl)}, {Bare(x) for x in Tok(st)}, {k: {Bare(x) for x in v} for k, v in json.loads(sh or '{}').items()}))
SH = defaultdict(list)
for sheet, cl, st, sh in db.execute("SELECT gov_sheet, classes, styles, shells_json FROM qpl_sis WHERE classes LIKE '%Terminal%'"):
    parts = (cl or '').split(':'); SH[sheet].append((parts[0].split()[0], [x.strip() for x in parts[1].split(',')] if len(parts) > 1 else [],
        {Bare(x) for x in Tok(st)}, {k: {Bare(x) for x in v} for k, v in json.loads(sh or '{}').items()}))
r26h = re.compile(r'^(MS3(?:11[34]|44[0239]|47[379]))([HN])(\d{1,2})([A-DY])(\d{1,3})([PSC])([WXYZ])?$')
F = []
for sh, cl, ins in db.execute("SELECT sheets_json, classes_json, inserts_json FROM qpl_50151"):
    F.append((set(json.loads(sh)), set(json.loads(cl)), {x.rstrip('*') for x in json.loads(ins)}))
F_sheets = set().union(*[f[0] for f in F]) if F else set()
r27 = re.compile(r'^(MS27\d{3})([A-Z])(\d{1,2})([A-Z])(\d{1,3})([A-Z])[A-D]?$')
r389 = re.compile(r'^(D38999/\d{2})(AA-|AB-|[A-Z])([A-HJ])(\d{1,3})([A-Z])[A-Z]$')
r264 = re.compile(r'^(MS31[12]\d|MS34[47]\d)([A-Z])(\d{1,2})-(\d{1,3})([PS])([WXYZ])?[A-Z]?$')
r837 = re.compile(r'^(M83723/\d{2})([A-Z])(\d{1,2})(\d{2})([A-Z0-9])$')
# MS3119 thru-bulkhead adapter: no contact style letter in the PIN (MS3119E10-6); the QPL listing gives no styles
r3119 = re.compile(r'^(MS3119)([A-Z])(\d{1,2})-(\d{1,3})()([WXYZ])?[A-Z]?$')
r501 = re.compile(r'^(MS310[0-8]|MS34[05]\d|MS3436|MS3507|MS25183)([A-Z]{1,3})?(\d{1,2}[A-Z]{0,2}-\d+)([PS])([WXYZ])?$')
# 5015 class DJ: shell code + sealing-range letter in place of the dash (MS3400DJ13A4P = shell 12S, insert 4); 5015H 6.6.3
rdj501 = re.compile(r'^(MS340\d|MS3412)(DJS?)(\d{1,2})([A-Z])(\d{1,3})([PS])([WXYZ])?$')
DJSH = {"10": "10S", "11": "10SL", "13": "12S", "15": "14S", "17": "16S"}
def status(pn):
    m = r501.match(pn)
    mdj = None if m else rdj501.match(pn)
    if m or mdj:
        if m: sheet, cls, ins = m.group(1), m.group(2) or '-', m.group(3)
        else: sheet, cls, ins = mdj.group(1), mdj.group(2), DJSH.get(mdj.group(3), mdj.group(3)) + '-' + mdj.group(5)
        if sheet not in F_sheets: return 'sheet not on QPL'
        for shs, cls_, inss in F:
            if sheet in shs and (not cls_ or cls in cls_) and ins in inss: return 'qualified'
        return 'not qualified'
    m = r26h.match(pn)
    if m:  # 26482 hermetic: classes 'H Terminal Type: A, B, C'; shells keyed '8' or '8C'
        sheet, cls, shell, term, ins, st = m.groups()[:6]
        if not SH.get(sheet): return 'sheet not on QPL'
        for c0, terms, sts, shells in SH[sheet]:
            if c0 != cls or (sts and st not in sts): continue
            lst = shells.get(shell.lstrip('0') + term)
            if lst is None and (not terms or term in terms): lst = shells.get(shell.lstrip('0'))
            if lst and any(x.isdigit() and int(x) == int(ins) for x in lst): return 'qualified'
        return 'not qualified'
    m = r264.match(pn) or r3119.match(pn) or r837.match(pn)
    if m:
        sheet, cls, shell, ins = m.group(1), m.group(2), m.group(3), m.group(4)
        style = m.group(5) if pn.startswith('MS') else None
        if sheet.startswith('M83723/') and not (int(sheet[7:9]) >= 65 or sheet[7:9] == '37'): return None
        if not S.get(sheet): return 'sheet not on QPL'
        for cl, st, shells in S[sheet]:
            if cl and cls not in cl: continue
            if style and st and style not in st: continue
            if shells:
                lst = shells.get(shell.lstrip('0'))
                if lst is None or not any(x.isdigit() and int(x) == int(ins) for x in lst): continue
            return 'qualified'
        return 'not qualified'
    m = r27.match(pn); fin = None
    if m: sheet, cls, shell, fin, ins, ct = m.groups()
    else:
        m = r389.match(pn)
        if not m: return None
        sheet, cls, shell, ins, ct = m.group(1), m.group(2).rstrip('-'), m.group(3), m.group(4), m.group(5)
    if not L.get(sheet): return 'sheet not on QPL'
    for cl, fi, st, insm in L[sheet]:
        if cl and cls not in cl: continue
        if fin and fi and fin not in fi: continue
        if st and ct not in st: continue
        if insm:
            lst = insm.get(shell)
            if lst is None or not any(x.isdigit() and int(x) == int(ins) for x in lst): continue
        return 'qualified'
    return 'not qualified'
cols = [c[1] for c in db.execute("PRAGMA table_info(connectors)")]
if 'qpl_status' not in cols and APPLY: db.execute("ALTER TABLE connectors ADD COLUMN qpl_status TEXT")
upd = []; cnt = Counter(); fam = Counter()
for pn, spec in db.execute("SELECT part_number, spec FROM connectors"):
    s = status(pn) if spec != 'MIL-DTL-27599' else None  # MIL-DTL-27599 has no QPL on file
    cnt[s] += 1; fam[(spec, s)] += 1
    upd.append((s, pn))
print(cnt)
for k in sorted(fam, key=lambda k: (str(k[0]), str(k[1]))): print(k, fam[k])
import random
if '--sample' in sys.argv:
    random.seed(1); smp=random.sample([u for u in upd if u[0]],40); json.dump(smp, open(os.path.join(here,'_qs.json'),'w'))
if APPLY:
    db.executemany("UPDATE connectors SET qpl_status=? WHERE part_number=?", upd); db.commit(); print("COMMITTED")
