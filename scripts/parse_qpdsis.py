"""Parse a DLA 'Supplemental Information Sheet for Electronic QPL-xxxx' (two-column supplier blocks) into JSON.
Columns are split with pdfplumber at the x-position of the right column's 'Supplier:' / 'Government' words."""
import pdfplumber, re, json, sys
def halves(path):
    with pdfplumber.open(path) as pdf:
        for i, p in enumerate(pdf.pages):
            w = p.width
            xs = [x['x0'] for x in p.extract_words() if x['text'] in ('Supplier:', 'Government', 'Shell:', 'Class:', 'Test') and x['x0'] > w * 0.3]
            split = min(xs) - 1 if xs else w / 2
            for h in (p.crop((0, 0, split, p.height)), p.crop((split, 0, w, p.height))):
                yield i + 1, (h.extract_text() or '').split('\n')
SKIP = re.compile(r'^(Supplemental Information Sheet|-\s*\d+\s*-?$|PART LISTING|DLA Weapons|Date:)')
KEY = re.compile(r'^(Supplier|Government Designation|Manufacturer Designation|Class|Finish|Contact Style|Coupling|Boot Configuration|Test or Qualification Reference|Note|Shell)\s*:\s*(.*)$')
def parse(path):
    blocks, cur, last = [], None, None
    started = False
    for page, lines in halves(path):
        for l in lines:
            l = l.strip()
            if not l: continue
            if l.startswith('Supplier:'): started = True
            if not started or SKIP.match(l): continue
            if re.match(r'^(Assembly Plants|ASSEMBLY PLANT|Manufacturer.s Full Name)', l, re.I): started = False; continue
            m = KEY.match(l)
            if m and m.group(1) == 'Supplier':
                cur = dict(supplier=m.group(2).strip(), page=page, shells={}, extra=[]); blocks.append(cur); last = 'supplier'; continue
            if cur is None: continue
            if m and m.group(1) == 'Shell':
                sm = re.match(r'^(\w+)\s*(?:(Insert|Component Design)\s*:\s*(.*))?$', m.group(2).strip())
                if sm:
                    cur['shells'][sm.group(1)] = (sm.group(3) or '').strip(); last = ('shell', sm.group(1))
                    if sm.group(2) == 'Component Design': cur['shell_field'] = 'Component Design'
                else: cur['extra'].append(l)
                continue
            if m:
                cur[m.group(1)] = m.group(2).strip(); last = m.group(1); continue
            # unlabeled line: manufacturer designation right after Government Designation, else a continuation
            if last == 'Government Designation' and 'Manufacturer Designation' not in cur:
                cur['Manufacturer Designation'] = l; last = 'Manufacturer Designation'
            elif isinstance(last, tuple):
                cur['shells'][last[1]] = (cur['shells'][last[1]] + ' ' + l).strip()
            elif last in ('Note', 'Test or Qualification Reference', 'Class', 'Finish', 'Contact Style'):
                cur[last] += ' ' + l
            else: cur['extra'].append(l)
    return blocks
if __name__ == '__main__':
    b = parse(sys.argv[1]); json.dump(b, open(sys.argv[2], 'w'), indent=0); print(len(b), 'listings')
