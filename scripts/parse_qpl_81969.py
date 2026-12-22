"""Parse QPL-81969-16 (SAE AS81969 contact installing/removal tools, 2 June 2026)."""
import re, json, sys
pages = open(sys.argv[1]).read().split('\f')
TR = re.compile(r'\d{7,8}\.[A-Z]{2}/\d{1,2}-\d{1,2}-\d{2,4}')
rows = []; title = {}; cur_sheet = None; cur_title = ''; sup = ''; trs = []; prev_mfr = ''; block = []; in_title = False
def flush():
    for r in block: r['supplier'] = sup.strip(); r['test_ref'] = ', '.join(trs)
    rows.extend(block)
for p in pages:
    L = p.split('\n')
    h = [l for l in L if 'NAME AND' in l]
    if not h: continue
    ncol = h[0].find('NAME AND')
    for l in L:
        if not l.strip() or 'QPL-81969' in l or re.match(r'^\s*\d+\s*$', l) or 'DESIGNATION' in l or 'STANDARDS BODIES' in l or 'NON-GOVERNMENT' in l or 'PREVIOUS GOVERNMENT' in l: continue
        m = re.match(r'^\s*AS81969/(\d+),\s*(.*)$', l)
        if m: cur_title = m.group(2).strip(); in_title = True; title[int(m.group(1))] = cur_title; tsheet = int(m.group(1)); continue
        left = l[:ncol - 6].rstrip(); right = l[ncol - 6:].strip() if len(l) > ncol - 6 else ''
        mm = re.match(r'^\s*(M81969/(\d+))?\s*(-\d+M?)\s+(\S.*)?$', left)
        if in_title and not mm:
            title[tsheet] += ' ' + l.strip(); continue
        in_title = False
        if mm and mm.group(1):
            flush(); block = []; sup = ''; trs = []; cur_sheet = int(mm.group(2))
        if mm:
            mfr = (mm.group(4) or '').strip()
            if mfr.startswith('-') and prev_mfr: mfr = re.sub(r'-[^-]+$', '', prev_mfr) + mfr
            prev_mfr = mfr or prev_mfr
            block.append(dict(mil=f"M81969/{cur_sheet}{mm.group(3)}", mfr=mfr))
        if right:
            t = TR.search(right)
            if t: trs.append(t.group(0))
            elif right.lower() != '(continued)' and not sup.endswith(right): 
                if not (block and block[0] is not None and sup and right in ('Daniels Manufacturing',)): sup = (sup + ' ' + right).strip()
flush()
for k in title: title[k] = re.sub(r'\s+', ' ', title[k]).strip().rstrip('.')
json.dump(dict(rows=rows, titles=title), open(sys.argv[2], 'w'), indent=0)
import collections; print(len(rows), collections.Counter(r['supplier'] for r in rows))
