"""Parse QPL-39029-41 (SAE AS39029 contacts, 15 May 2024): for each M39029 sheet + dash number, the qualified
manufacturer's part numbers, supplier and qualification test reference."""
import re, json, sys
pages = open(sys.argv[1]).read().split('\f')
TR = re.compile(r'\d{7,8}\.[A-Z]{2}/\d{1,2}-\d{1,2}-\d{2,4}')
blocks = []; cur = None; last_dash = None; noqs = []
for pno, p in enumerate(pages, 1):
    L = p.split('\n')
    hdr = [l for l in L if 'MANUFACTURER’S NAME' in l]
    if not hdr: 
        for l in L:
            m = re.match(r'^AS39029/(\d+)\s*\.+\s*NO QUALIFIED SOURCE', l.strip())
            if m: noqs.append(int(m.group(1)))
        continue
    ncol = hdr[0].find('MANUFACTURER’S NAME')
    for l in L:
        if not l.strip() or 'QPL-39029' in l or re.search(r'\d+ of \d+', l) or 'DESIGNATION' in l or 'MANUFACTURER' in l or 'Finish: overall' in l: continue
        if re.match(r'^\s*(SAE )?AS39029/\d+,', l) or (re.match(r'^\s*[A-Z0-9 ,/()&-]+$', l.strip()) and not re.search(r'M39029|-\d{3}', l) and l.strip().isupper() and len(l.strip()) > 25):
            continue  # section title lines
        if l.strip() == 'SPECIFICATION' or re.search(r'\b(REMOVABLE|THERMOCOUPLE|CONNECTORS|SOCKETS|SERIES \d|MIL-DTL-|SHIELDED|EXPANDED PERFORMANCE)\b', l) and not re.search(r'^\s*(M39029/|-\d)', l):
            continue
        segs = [(m.start(), m.group()) for m in re.finditer(r'\S+(?: \S+)*', l)]
        right = [s for x, s in segs if x >= ncol - 10]
        left = [(x, s) for x, s in segs if x < ncol - 10]
        if left and left[0][1].startswith('M39029/'):
            m = re.match(r'^M39029/(\d+)\s*(-[0-9/]+(?:-[0-9/]+L?)?)?\s*(.*)$', left[0][1])
            cur = dict(sheet=int(m.group(1)), items=[], supplier='', test_refs=[], page=pno); blocks.append(cur)
            rest = [m.group(2) or '', m.group(3)] + [s for _, s in left[1:]]
            left_txt = ' '.join(x for x in rest if x).strip()
        else:
            left_txt = ' '.join(s for _, s in left).strip()
        if cur is None: continue
        if left_txt:
            m = re.match(r'^(-[0-9/]+(?:-[0-9/]+L?)?)\s*(.*)$', left_txt)
            if m:
                last_dash = dict(dash=m.group(1)[1:], mfr=m.group(2).strip()); cur['items'].append(last_dash)
            elif last_dash is not None and cur['items']:
                cur['items'][-1]['mfr'] = (cur['items'][-1]['mfr'] + ' ' + left_txt).strip()
        for r in right:
            t = TR.search(r)
            if t: cur['test_refs'].append(t.group(0)); continue
            r = re.sub(r'\(\d\)(,\s*\(\d\))*', '', r).strip()
            if r: cur['supplier'] = (cur['supplier'] + ' ' + r).strip()
SUPN = {'Corsair Electrical': 'Corsair Electrical Connectors', 'Corsair': 'Corsair Electrical Connectors', 'Glenair, Inc': 'Glenair, Inc.', 'Aero-Electric': 'Aero-Electric Connectors', 'Amphenol Aerospace Pyle-National Connectors': 'Amphenol Aerospace (Pyle-National)'}
rows = []
for b in blocks:
    for it in b['items']:
        it['mfr'] = re.split(r'\s+SPECIFICATION\b|\s+\(FOR\b|\s+REMOVABLE\b', it['mfr'])[0]
        mfr = [x.strip() for x in re.split(r'\s+or\s*|\s*\bor(?=\d)|,\s*', it['mfr']) if x.strip() and x.strip() != 'or']
        sup = SUPN.get(b['supplier'].strip(), b['supplier'].strip())
        rows.append(dict(mil=f"M39029/{b['sheet']}-{it['dash']}", supplier=sup, mfr_pns=mfr, raw=it['mfr'],
                         test_ref=', '.join(b['test_refs']), page=b['page']))
json.dump(dict(rows=rows, no_qualified_source=sorted(set(noqs))), open(sys.argv[2], 'w'), indent=0)
print(len(blocks), 'blocks', len(rows), 'rows; no-QS sheets:', sorted(set(noqs)))
