"""Parse QPL-85049-35 (SAE AS85049 connector accessories, 27 Jan 2023) into per-listing records:
slash sheet, supplier, manufacturer designation, test reference and the government designation columns as printed."""
import re, json, sys
pages = open(sys.argv[1]).read().split('\f')
TR = re.compile(r'\d{7,8}\.[A-Z]{2}/\d{1,2}-\d{1,2}-\d{2,4}')
recs = []
COLTOK = re.compile(r'^([A-Z0-9]{1,4}|thru|-\d+|-\d+-\d+|\d+-[A-Z]|\d+[A-Z]-[A-Z]|\(omit for none\)|[0-9]{2}[,-][0-9]{2}|STD|[A-Z0-9]{1,3}( [A-Z0-9]{1,3})+)$')
for pno, p in enumerate(pages, 1):
    L = p.split('\n')
    hn = [l for l in L if 'MANUFACTURER’S NAME' in l]
    hd = [l for l in L if 'SPECIFICATION' in l and 'MANUFACTURER’S' in l]
    if not hn or not hd: continue
    ncol = hn[0].find('MANUFACTURER’S NAME'); mcol = hd[0].find('MANUFACTURER’S')
    in_title = False
    for l in L:
        if not l.strip() or 'QPL-85049' in l or re.search(r'\d+ of \d+', l) or 'DESIGNATION' in l or 'MANUFACTURER' in l or 'TEST REFERENCE' in l: continue
        if re.match(r'^\s*SAE AS85049/\d+', l): in_title = True; recs.append(('title', re.match(r'^\s*SAE AS85049/(\d+)', l).group(1), pno)); continue
        segs = [(m.start(), m.group()) for m in re.finditer(r'\S+(?: \S+)*', l)]
        left = [(x, s) for x, s in segs if x < mcol - 4]
        mid = [(x, s) for x, s in segs if mcol - 4 <= x < ncol - 12]
        right = [s for x, s in segs if x >= ncol - 12 and not COLTOK.match(s)]
        mid += [(x, s) for x, s in segs if x >= ncol - 12 and COLTOK.match(s)]
        start = bool(left) and left[0][1].startswith('M85049/')
        if in_title and not start:
            if left or mid: continue
        in_title = False if start or (right and not left and not mid) else in_title
        recs.append(('line', dict(start=start, left=' '.join(s for _, s in left), mid=' '.join(s for _, s in mid), right=right), pno))
# assemble
blocks = []; cur = None; pending_name = []; pending_tr = []
lines = [r for r in recs if r[0] == 'line']
for i, (_, ln, pno) in enumerate(lines):
    nxt = next((x[1] for x in lines[i + 1:] if x[1]['left'] or x[1]['start']), None)
    if ln['start']:
        m = re.match(r'^M85049/(\d+)', ln['left'])
        cur = dict(sheet=int(m.group(1)), gov=[ln['left']], mfr=[ln['mid']] if ln['mid'] else [], names=list(pending_name), test_refs=list(pending_tr), page=pno)
        if not cur['names'] and blocks and blocks[-1]['sheet'] == cur['sheet'] and not any(TR.search(r) or r for r in ln['right'] if not TR.search(r)):
            cur['names'] = list(blocks[-1]['names']); cur['inherited'] = True
            if not cur['test_refs']: cur['test_refs'] = list(blocks[-1]['test_refs'])
        blocks.append(cur); pending_name = []; pending_tr = []
        for r in ln['right']:
            (cur['test_refs'] if TR.search(r) else cur['names']).append(TR.search(r).group(0) if TR.search(r) else r)
        continue
    goes_next = (not ln['left'] and not ln['mid']) and nxt is not None and nxt['start']
    for r in ln['right']:
        t = TR.search(r)
        if goes_next or cur is None:
            (pending_tr if t else pending_name).append(t.group(0) if t else r)
        else:
            if t: cur['test_refs'].append(t.group(0))
            elif not cur.get('inherited'): cur['names'].append(r)
    if cur is not None and not goes_next:
        if ln['left']: cur['gov'].append(ln['left'])
        if ln['mid']: cur['mfr'].append(ln['mid'])
NORM = {'Glenair': 'Glenair, Inc.', 'Joslyn Sunbank': 'Joslyn Sunbank Corporation', 'SOURIAU': 'Souriau', 'Spacecraft': 'Spacecraft Components Corp.'}
out = []
for b in blocks:
    name = re.sub(r'\s*\(\d\)', '', ' '.join(b['names'])).strip()
    name = re.sub(r'^(omit\s+|-\s*)|(\s*-|\s*\(continued\)|\s*\(Cage Code:[^)]*\))$', '', name).strip()
    name = NORM.get(name, name)
    mfr0 = b['mfr'][0].split()[0] if b['mfr'] else ''
    gov = [g for g in b['gov']]
    out.append(dict(sheet=b['sheet'], supplier=name, mfr_designation=mfr0, mfr_lines=b['mfr'], gov_lines=gov, test_refs=sorted(set(b['test_refs'])), page=b['page']))
json.dump(out, open(sys.argv[2], 'w'), indent=0); print(len(out), 'listings')
