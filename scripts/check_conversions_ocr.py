# OCR variant of check_conversions.py: reads <name>.ocr.txt files (tesseract --psm 6 output, pages separated by form feeds) and
# tolerates OCR-dropped decimal points. Usage: python check_conversions_ocr.py <folder>
"""Scan spec PDFs for unit conversions that do not match: inch/mm tables, inline 'x in (y mm)', C/F, lb/N, in-lb/N-m.
Reports misses larger than one unit in the last printed digit ('BIG') and rounding misses within one unit ('round')."""
import os, re, subprocess, sys, json
root = sys.argv[1]; out = []
NUM = r'(?<![\w/.-])(-?\d*\.\d+|-?\d+)(?![\w/])'
def dec(s): return len(s.split('.')[1]) if '.' in s else 0
def judge(printed, exact):
    d = dec(printed); unit = 10 ** -d; diff = abs(float(printed) - exact)
    if diff <= unit / 2 + 1e-9: return None
    return 'BIG' if diff > unit + 1e-9 else 'round'
for dp, _, fs in os.walk(root):
    for f in sorted(fs):
        if not f.endswith('.ocr.txt'): continue
        p = os.path.join(dp, f)
        t = open(p, encoding='utf-8', errors='ignore').read()
        if len(t.strip()) < 200: out.append((f, 'NOTEXT', '', '')); continue
        rel = os.path.relpath(p, root); seen = set()
        def add(kind, what, sev):
            k = (kind, what)
            if k not in seen: seen.add(k); out.append((rel, sev, kind, what))
        # conversion tables
        lines = t.splitlines()
        for i, line in enumerate(lines):
            h = line.strip()
            if re.match(r'^\W*(Inches\s+mm|mm\s+Inches|Inch\s+mm|In\.\s+mm)(\s|$)', h, re.I):
                mmfirst = h.lower().startswith('mm')
                for l2 in lines[i+1:i+45]:
                    if re.search(r'[A-Za-z]{4}', l2): break
                    nums = re.findall(NUM, l2)
                    if len(nums) < 2 or len(nums) % 2: continue
                    for a, b in zip(nums[::2], nums[1::2]):
                        inch, mm = (b, a) if mmfirst else (a, b)
                        def vars_(x, is_inch):
                            v = {x, x.replace('-', '.')}
                            y = x.lstrip('-')
                            if '.' not in y: v.add('.' + y)
                            if '.' not in y and len(y) >= 3: v.add(y[:-2] + '.' + y[-2:]); v.add(y[:-3] + '.' + y[-3:])
                            out=set()
                            for z in v:
                                try: float(z); out.add(z)
                                except: pass
                            return out
                        ok = False
                        for iv in vars_(inch, True):
                            for mv in vars_(mm, False):
                                fi_, fm_ = float(iv), float(mv)
                                if fi_ <= 0 or fm_ <= 0: continue
                                if (judge(iv, fm_/25.4) if mmfirst else judge(mv, fi_*25.4)) is None: ok = True
                        if ok: continue
                        try: fi, fm = float(inch), float(mm)
                        except: continue
                        if fi == 0 and fm == 0: continue
                        if mmfirst: s = judge(inch, fm / 25.4); w = f'{mm} mm = {inch} in (exact {fm/25.4:.4f})'
                        else: s = judge(mm, fi * 25.4); w = f'{inch} in = {mm} mm (exact {fi*25.4:.3f})'
                        if s: add('table', w, s)
        flat = re.sub(r'\s+', ' ', t)
        for m in re.finditer(r'(\d*\.\d+|\d+)\s*(?:inch|inches|in\.?)?\s*\(\s*(\d*\.\d+|\d+)\s*mm\s*\)', flat):
            inch, mm = m.group(1), m.group(2); fi = float(inch)
            if fi == 0: continue
            s = judge(mm, fi * 25.4)
            if s and fi < 200: add('inline in(mm)', f'"{m.group(0)}" (exact {fi*25.4:.3f} mm)', s)
        for m in re.finditer(r'(\d*\.\d+|\d+)\s*mm\s*\(\s*(\d*\.\d+|\d+)\s*(?:inch|inches|in\.?)\s*\)', flat):
            mm, inch = m.group(1), m.group(2); fm = float(mm)
            if fm == 0: continue
            s = judge(inch, fm / 25.4)
            if s: add('inline mm(in)', f'"{m.group(0)}" (exact {fm/25.4:.4f} in)', s)
        for m in re.finditer(r'([+-]?\d+(?:\.\d+)?)\s*°?\s*C\s*\(\s*([+-]?\d+(?:\.\d+)?)\s*°?\s*F\s*\)', flat):
            c, fv = m.group(1), m.group(2); exact = float(c) * 9 / 5 + 32
            s = judge(fv, exact)
            if s: add('temp C(F)', f'"{m.group(0)}" (exact {exact:.1f} F)', s)
        for m in re.finditer(r'([+-]?\d+(?:\.\d+)?)\s*°?\s*F\s*\(\s*([+-]?\d+(?:\.\d+)?)\s*°?\s*C\s*\)', flat):
            fv, c = m.group(1), m.group(2); exact = (float(fv) - 32) * 5 / 9
            s = judge(c, exact)
            if s: add('temp F(C)', f'"{m.group(0)}" (exact {exact:.1f} C)', s)
        for m in re.finditer(r'(\d+(?:\.\d+)?)\s*(?:pounds?|lbs?|lbf)\s*\(\s*(\d+(?:\.\d+)?)\s*(?:N|Newtons?)\s*\)', flat):
            lb, n = m.group(1), m.group(2); exact = float(lb) * 4.44822
            s = judge(n, exact)
            if s: add('lb(N)', f'"{m.group(0)}" (exact {exact:.2f} N)', s)
        for m in re.finditer(r'(\d+(?:\.\d+)?)\s*(?:N|Newtons?)\s*\(\s*(\d+(?:\.\d+)?)\s*(?:pounds?|lbs?|lbf)\s*\)', flat):
            n, lb = m.group(1), m.group(2); exact = float(n) / 4.44822
            s = judge(lb, exact)
            if s: add('N(lb)', f'"{m.group(0)}" (exact {exact:.2f} lb)', s)
        for m in re.finditer(r'(\d+(?:\.\d+)?)\s*(?:inch-pounds|in-lbs?|in\.?-lb\.?|pound-inches|lb-in)\s*\(\s*(\d+(?:\.\d+)?)\s*N[·\-\s]?m\s*\)', flat, re.I):
            il, nm = m.group(1), m.group(2); exact = float(il) * 0.112985
            s = judge(nm, exact)
            if s: add('in-lb(N-m)', f'"{m.group(0)}" (exact {exact:.3f} N-m)', s)
        for m in re.finditer(r'(\d+(?:\.\d+)?)\s*N[·\-\s]?m\s*\(\s*(\d+(?:\.\d+)?)\s*(?:inch-pounds|in-lbs?|in\.?-lb\.?|pound-inches|lb-in)\s*\)', flat, re.I):
            nm, il = m.group(1), m.group(2); exact = float(nm) / 0.112985
            s = judge(il, exact)
            if s: add('N-m(in-lb)', f'"{m.group(0)}" (exact {exact:.2f} in-lb)', s)
json.dump(out, open('ocr_conv.json', 'w'), indent=0)
from collections import Counter
print(len(out), Counter(o[1] for o in out))
