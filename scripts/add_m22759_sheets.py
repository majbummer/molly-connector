"""Add M22759 slash sheets /11 /12 /33 /34 /41-/46 /86-/92 to wire_reference.
Values transcribed from table I of each sheet as downloaded from DLA ASSIST (23 Dec 2026). The /11-/46 sheets
are scans; each row was read from the page image, not OCR. Amendments were checked: none change table I
(they change test requirements, test fluids, FSC and QPL activity only).
All of these sheets were cancelled by MIL-W-22759E Notice 1 (8 Dec 2004), replacement SAE-AS22759/<same dash>.
python add_m22759_sheets.py [--apply]
"""
import sqlite3, os, sys
here = os.path.dirname(os.path.abspath(__file__)); APPLY = "--apply" in sys.argv
CANC = "cancelled 8 Dec 2004 by MIL-W-22759E Notice 1; replaced by SAE-AS22759/{d}"
SHEETS = {
 # dash: (temp, insulation, conductor/notes, source)
 "11": (200, "Extruded TFE", "Silver-coated copper, 600 V", "MIL-W-22759/11F (10 Sep 1976) w/Amendment 1 (31 Dec 1990), table I"),
 "12": (260, "Extruded TFE", "Nickel-coated copper, 600 V", "MIL-W-22759/12F (10 Sep 1976) w/Amendment 1 (31 Dec 1990), table I"),
 "33": (200, "Crosslinked modified ETFE, lightweight", "Silver-coated high-strength copper alloy, 600 V", "MIL-W-22759/33C (9 Sep 1988) w/Amendments 1 and 2, table I"),
 "34": (150, "Crosslinked modified ETFE, normal weight (primary + jacket)", "Tin-coated copper, 600 V; braid on sizes 2 and larger", "MIL-W-22759/34D (9 Sep 1988) w/Amendments 1 and 2, table I"),
 "41": (200, "Crosslinked modified ETFE, normal weight (primary + jacket)", "Nickel-coated copper, 600 V; braid on sizes 2 and larger", "MIL-W-22759/41C (9 Sep 1988) w/Amendments 1 and 2, table I"),
 "42": (200, "Crosslinked modified ETFE, normal weight (primary + jacket)", "Nickel-coated high-strength copper alloy, 600 V", "MIL-W-22759/42B (9 Sep 1988) w/Amendments 1 and 2, table I"),
 "43": (200, "Crosslinked modified ETFE, normal weight (primary + jacket)", "Silver-coated copper, 600 V; braid on sizes 2 and larger", "MIL-W-22759/43C (9 Sep 1988) w/Amendments 1 and 2, table I"),
 "44": (200, "Crosslinked modified ETFE, lightweight", "Silver-coated copper, 600 V", "MIL-W-22759/44A (9 Sep 1988) w/Amendments 1 and 2, table I"),
 "45": (200, "Crosslinked modified ETFE, lightweight", "Nickel-coated copper, 600 V", "MIL-W-22759/45A (9 Sep 1988) w/Amendments 1 and 2, table I"),
 "46": (200, "Crosslinked modified ETFE, lightweight", "Nickel-coated high-strength copper alloy, 600 V", "MIL-W-22759/46A (9 Sep 1988) w/Amendments 1 and 2, table I"),
 "86": (200, "PTFE / polyimide / PTFE tape, normal weight", "Silver-coated copper, 600 V", "MIL-DTL-22759/86A (23 Feb 1998), table I"),
 "87": (260, "PTFE / polyimide / PTFE tape, normal weight", "Nickel-coated copper, 600 V", "MIL-DTL-22759/87A (23 Feb 1998), table I"),
 "88": (150, "PTFE / polyimide / PTFE tape, normal weight", "Tin-coated copper, 600 V", "MIL-DTL-22759/88A (23 Feb 1998), table I"),
 "89": (200, "PTFE / polyimide / PTFE tape, normal weight", "Silver-coated high-strength copper alloy (size 26 ultra high strength), 600 V", "MIL-DTL-22759/89A (23 Feb 1998), table I"),
 "90": (260, "PTFE / polyimide / PTFE tape, normal weight", "Nickel-coated high-strength copper alloy (size 26 ultra high strength), 600 V", "MIL-DTL-22759/90A (23 Feb 1998), table I"),
 "91": (200, "PTFE / polyimide / PTFE tape, lightweight", "Silver-coated copper, 600 V", "MIL-DTL-22759/91A (23 Feb 1998), table I"),
 "92": (260, "PTFE / polyimide / PTFE tape, lightweight", "Nickel-coated copper, 600 V", "MIL-DTL-22759/92A (23 Feb 1998), table I"),
}
# tolerance style (dash, awg, stranding, cmin, cmax, res, dia, tol, weight)
TOL = """
11 28 7x36 .014 .015 63.8 .033 .002 1.36
11 26 19x38 .018 .020 38.4 .038 .002 1.90
11 24 19x36 .023 .025 24.3 .043 .002 2.58
11 22 19x34 .029 .032 15.1 .049 .002 3.72
11 20 19x32 .037 .040 9.19 .058 .002 5.43
11 18 19x30 .046 .050 5.79 .068 .002 8.14
11 16 19x29 .052 .057 4.52 .075 .002 10.0
11 14 19x27 .065 .072 2.88 .090 .002 15.1
11 12 19x25 .082 .090 1.81 .111 .003 24.1
11 10 37x26 .106 .112 1.19 .139 .004 37.8
11 8 133x29 .158 .169 .658 .202 .004 65.5
12 28 7x36 .014 .016 67.9 .033 .002 1.36
12 26 19x38 .018 .021 42.2 .038 .002 1.90
12 24 19x36 .023 .026 25.9 .043 .002 2.58
12 22 19x34 .029 .033 16.0 .049 .002 3.72
12 20 19x32 .037 .041 9.77 .058 .002 5.43
12 18 19x30 .046 .051 6.10 .068 .002 8.14
12 16 19x29 .052 .058 4.76 .075 .002 10.0
12 14 19x27 .065 .073 3.00 .090 .002 15.6
12 12 19x25 .082 .092 1.89 .111 .003 24.4
12 10 37x26 .106 .114 1.24 .139 .004 39.0
12 8 133x29 .158 .173 .694 .204 .004 67.0
33 30 7x38 .011 .012 117.4 .024 .002 .66
33 28 7x36 .014 .016 74.4 .027 .002 .91
33 26 19x38 .018 .020 44.8 .032 .002 1.4
33 24 19x36 .023 .025 28.4 .037 .002 2.0
33 22 19x34 .029 .031 17.5 .043 .002 2.9
33 20 19x32 .037 .039 10.7 .050 .002 4.4
34 24 19x36 .023 .025 26.2 .045 .002 2.3
34 22 19x34 .029 .031 16.2 .050 .002 3.2
34 20 19x32 .037 .039 9.88 .058 .002 4.7
34 18 19x30 .046 .049 6.23 .070 .003 7.2
34 16 19x29 .052 .055 4.81 .077 .003 9.0
34 14 19x27 .065 .069 3.06 .094 .003 13.8
34 12 37x28 .084 .089 2.02 .111 .003 20.5
34 10 37x26 .106 .113 1.26 .134 .004 32.4
34 8 133x29 .158 .173 .701 .195 .008 60.3
34 6 133x27 .198 .217 .445 .241 .010 94.5
34 4 133x25 .250 .274 .280 .310 .010 150
34 2 665x30 .320 .340 .183 .405 .016 239
34 1 817x30 .360 .380 .149 .445 .016 290
34 1/0 1045x30 .395 .425 .116 .485 .016 377
34 2/0 1330x30 .440 .475 .091 .545 .016 487
41 26 19x38 .018 .020 42.2 .040 .002 1.7
41 24 19x36 .023 .025 25.9 .045 .002 2.3
41 22 19x34 .029 .031 16.0 .050 .002 3.2
41 20 19x32 .037 .039 9.77 .058 .002 4.7
41 18 19x30 .046 .049 6.10 .070 .003 7.2
41 16 19x29 .052 .055 4.76 .077 .003 9.0
41 14 19x27 .065 .069 3.00 .094 .003 13.8
41 12 37x28 .084 .089 1.98 .111 .003 20.5
41 10 37x26 .106 .113 1.24 .134 .004 32.4
41 8 133x29 .158 .173 .694 .195 .008 64.2
41 6 133x27 .198 .217 .436 .241 .010 96.8
41 4 133x25 .250 .274 .275 .310 .010 163
41 2 665x30 .320 .340 .177 .405 .016 246
41 1 817x30 .360 .380 .144 .445 .016 314
41 1/0 1045x30 .395 .425 .113 .485 .016 421
41 2/0 1330x30 .440 .475 .089 .545 .016 518
42 26 19x38 .018 .020 49.4 .040 .002 1.7
42 24 19x36 .023 .025 30.1 .045 .002 2.3
42 22 19x34 .029 .031 18.6 .050 .002 3.3
42 20 19x32 .037 .039 11.4 .058 .002 4.8
43 26 19x38 .018 .019 38.4 .040 .002 1.7
43 24 19x36 .023 .025 24.3 .045 .002 2.3
43 22 19x34 .029 .031 15.1 .050 .002 3.2
43 20 19x32 .037 .039 9.19 .058 .002 4.7
43 18 19x30 .046 .048 5.79 .070 .003 7.2
43 16 19x29 .052 .054 4.52 .077 .003 9.0
43 14 19x27 .065 .068 2.88 .094 .003 13.8
43 12 37x28 .084 .087 1.90 .111 .003 20.5
43 10 37x26 .106 .112 1.19 .134 .004 32.4
43 8 133x29 .158 .169 .658 .195 .008 61.9
43 6 133x27 .198 .213 .418 .241 .010 94.5
43 4 133x25 .250 .268 .264 .310 .010 158
43 2 665x30 .320 .340 .170 .405 .016 239
43 1 817x30 .360 .380 .139 .445 .016 305
43 1/0 1045x30 .395 .425 .108 .485 .016 385
43 2/0 1330x30 .440 .475 .085 .545 .016 487
44 28 7x36 .014 .015 63.8 .027 .002 .91
44 26 19x38 .018 .019 38.4 .032 .002 1.4
44 24 19x36 .023 .025 24.3 .037 .002 2.0
44 22 19x34 .029 .030 15.1 .043 .002 2.8
44 20 19x32 .037 .039 9.19 .050 .002 4.3
44 18 19x30 .046 .048 5.79 .060 .002 6.5
44 16 19x29 .052 .054 4.52 .068 .002 8.3
44 14 19x27 .065 .068 2.88 .085 .003 13.0
44 12 37x28 .084 .087 1.90 .103 .003 19.7
45 28 7x36 .014 .016 67.9 .027 .002 .91
45 26 19x38 .018 .020 42.2 .032 .002 1.4
45 24 19x36 .023 .025 25.9 .037 .002 2.0
45 22 19x34 .029 .031 16.0 .043 .002 2.8
45 20 19x32 .037 .039 9.77 .050 .002 4.3
45 18 19x30 .046 .049 6.10 .060 .002 6.5
45 16 19x29 .052 .055 4.76 .068 .002 8.3
45 14 19x27 .065 .069 3.00 .085 .003 13.0
45 12 37x28 .084 .089 1.98 .103 .003 19.7
46 28 7x36 .014 .016 79.0 .027 .002 .91
46 26 19x38 .018 .020 49.4 .032 .002 1.4
46 24 19x36 .023 .025 30.1 .037 .002 2.0
46 22 19x34 .029 .031 18.6 .043 .002 2.9
46 20 19x32 .037 .039 11.4 .050 .002 4.4
"""
# min/max style (dash, awg, stranding, cmin, cmax, res, fmin, fmax, weight)
MM = """
86 26 19x38 0.0175 0.0194 38.4 0.033 0.037 1.55
86 24 19x36 0.0225 0.0244 24.3 0.038 0.042 2.20
86 22 19x34 0.0285 0.0304 15.1 0.043 0.047 3.00
86 20 19x32 0.0365 0.0384 9.19 0.051 0.055 4.55
86 18 19x30 0.0455 0.0484 5.79 0.061 0.065 6.70
86 16 19x29 0.0515 0.0544 4.52 0.068 0.073 8.60
86 14 19x27 0.0645 0.0684 2.88 0.081 0.086 12.95
86 12 37x28 0.0835 0.0874 1.90 0.100 0.105 20.1
86 10 37x26 0.106 0.110 1.19 0.122 0.127 31.4
86 8 133x29 0.158 0.166 0.658 0.180 0.188 57.6
86 6 133x27 0.198 0.208 0.418 0.219 0.229 88.3
86 4 133x25 0.250 0.263 0.264 0.276 0.288 143.0
86 2 665x30 0.320 0.340 0.170 0.344 0.364 223.0
86 1 817x30 0.366 0.380 0.139 0.388 0.408 289.0
86 1/0 1045x30 0.395 0.425 0.108 0.420 0.450 345.0
86 2/0 1330x30 0.440 0.475 0.085 0.475 0.505 432.0
86 3/0 1665x30 0.500 0.540 0.068 0.530 0.560 542.0
86 4/0 2109x30 0.565 0.605 0.054 0.590 0.630 681.0
87 26 19x38 0.0175 0.0204 42.2 0.033 0.037 1.55
87 24 19x36 0.0225 0.0244 25.9 0.038 0.042 2.15
87 22 19x34 0.0285 0.0314 16.0 0.043 0.047 3.00
87 20 19x32 0.0365 0.0394 9.77 0.051 0.055 4.55
87 18 19x30 0.0455 0.0494 6.10 0.061 0.065 6.70
87 16 19x29 0.0515 0.0554 4.76 0.068 0.073 8.60
87 14 19x27 0.0645 0.0694 3.00 0.081 0.086 12.95
87 12 37x28 0.0835 0.0894 1.98 0.100 0.105 20.1
87 10 37x26 0.106 0.112 1.24 0.122 0.127 31.4
87 8 133x29 0.158 0.169 0.694 0.180 0.188 57.6
87 6 133x27 0.198 0.212 0.436 0.219 0.229 88.3
87 4 133x25 0.250 0.268 0.275 0.276 0.288 143.0
87 2 665x30 0.320 0.340 0.177 0.344 0.364 222.0
87 1 817x30 0.366 0.380 0.144 0.388 0.408 289.0
87 1/0 1045x30 0.395 0.425 0.113 0.420 0.450 345.0
87 2/0 1330x30 0.440 0.476 0.089 0.475 0.505 432.0
87 3/0 1665x30 0.500 0.540 0.071 0.530 0.560 542.0
87 4/0 2109x30 0.565 0.605 0.056 0.590 0.630 681.0
88 26 19x38 0.0175 0.0204 41.3 0.033 0.037 1.55
88 24 19x36 0.0225 0.0244 26.2 0.038 0.042 2.15
88 22 19x34 0.0285 0.0314 16.2 0.043 0.047 3.00
88 20 19x32 0.0365 0.0394 9.88 0.051 0.055 4.55
88 18 19x30 0.0455 0.0494 6.23 0.061 0.065 6.70
88 16 19x29 0.0515 0.0554 4.81 0.068 0.073 8.60
88 14 19x27 0.0645 0.0694 3.06 0.081 0.086 12.95
88 12 37x28 0.0835 0.0894 2.02 0.100 0.105 20.1
88 10 37x26 0.106 0.112 1.26 0.122 0.127 31.4
88 8 133x29 0.158 0.169 0.701 0.180 0.188 57.6
88 6 133x27 0.198 0.212 0.445 0.219 0.229 88.3
88 4 133x25 0.250 0.268 0.280 0.276 0.288 143.0
88 2 665x30 0.320 0.340 0.183 0.344 0.364 222.0
88 1 817x30 0.366 0.380 0.149 0.388 0.408 289.0
88 1/0 1045x30 0.395 0.425 0.116 0.420 0.450 345.0
88 2/0 1330x30 0.440 0.475 0.091 0.475 0.505 432.0
88 3/0 1665x30 0.392 0.540 0.071 0.530 0.560 542.0
88 4/0 2109x30 0.565 0.605 0.056 0.590 0.630 681.0
89 26 19x38 0.0175 0.0204 56.4 0.033 0.037 1.55
89 24 19x36 0.0225 0.0244 28.4 0.038 0.042 2.15
89 22 19x34 0.0285 0.0314 17.5 0.043 0.047 3.00
89 20 19x32 0.0365 0.0395 10.7 0.051 0.055 4.55
90 26 19x38 0.0175 0.0204 58.4 0.033 0.037 1.55
90 24 19x36 0.0225 0.0254 30.1 0.038 0.042 2.15
90 22 19x34 0.0285 0.0314 18.6 0.043 0.047 3.00
90 20 19x32 0.0365 0.0404 11.4 0.051 0.055 4.55
91 26 19x38 0.0175 0.0194 38.4 0.030 0.034 1.43
91 24 19x36 0.0225 0.0244 24.3 0.034 0.038 1.93
91 22 19x34 0.0285 0.0304 15.1 0.040 0.043 2.85
91 20 19x32 0.0365 0.0384 9.19 0.048 0.051 4.38
91 18 19x30 0.0455 0.0484 5.79 0.056 0.060 6.60
91 16 19x29 0.0515 0.0544 4.52 0.063 0.067 8.30
91 14 19x27 0.0645 0.0684 2.88 0.076 0.080 12.6
91 12 37x28 0.0835 0.0874 1.90 0.096 0.100 19.6
91 10 37x26 0.106 0.110 1.19 0.119 0.123 30.6
92 26 19x38 0.0175 0.0204 42.2 0.030 0.034 1.43
92 24 19x36 0.0225 0.0244 25.9 0.034 0.038 1.93
92 22 19x34 0.0285 0.0314 16.0 0.040 0.043 2.85
92 20 19x32 0.0365 0.0394 9.77 0.048 0.051 4.38
92 18 19x30 0.0455 0.0494 6.10 0.056 0.060 6.60
92 16 19x29 0.0515 0.0554 4.76 0.063 0.067 8.30
92 14 19x27 0.0645 0.0694 3.00 0.076 0.080 12.6
92 12 37x28 0.0835 0.0894 1.98 0.096 0.100 19.6
92 10 37x26 0.106 0.112 1.24 0.119 0.123 30.6
"""
def awg_sort(a):  # bigger number = smaller wire; 1/0 -> 0, 2/0 -> -1 ...
    return 1 - int(a.split('/')[0]) if '/' in a else int(a)
ROWNOTE = {("43","1"): "Sheet prints the finished diameter tolerance as +/-.106; shown here as .016, the value every other size 2 through 00 on this sheet (and /34, /41) uses.",
           ("88","3/0"): "Sheet prints conductor diameter min 0.392 (smaller than size 1/0's 0.395 min); /86 and /87 give 0.500 for 3/0.",
           ("34","1/0"): "Sheet footnote 2/: sizes 0 and 00 are superseded by -01 and -02.", ("34","2/0"): "Sheet footnote 2/: sizes 0 and 00 are superseded by -01 and -02.",
           ("41","1/0"): "Sheet footnote 2/: sizes 0 and 00 are superseded by -01 and -02.", ("41","2/0"): "Sheet footnote 2/: sizes 0 and 00 are superseded by -01 and -02.",
           ("43","1/0"): "Sheet footnote 2/: sizes 0 and 00 are superseded by -01 and -02.", ("43","2/0"): "Sheet footnote 2/: sizes 0 and 00 are superseded by -01 and -02."}
rows = []
def pn(d, a): return f"M22759/{d}-" + ({"1/0":"01","2/0":"02","3/0":"03","4/0":"04"}.get(a, a)) + "-*"
for line in TOL.strip().splitlines():
    d,a,s,cmin,cmax,res,dia,tol,wt = line.split()
    t,ins,cond,src = SHEETS[d]; n = ROWNOTE.get((d,a))
    rows.append(("/"+d, a, awg_sort(a), s.replace("x"," x "), float(cmin), float(cmax), float(res), float(dia), float(tol), None, None, float(wt), t, ins,
                 cond + ("; " + n if n else ""), src + "; " + CANC.format(d=d), pn(d,a)))
for line in MM.strip().splitlines():
    d,a,s,cmin,cmax,res,fmin,fmax,wt = line.split()
    t,ins,cond,src = SHEETS[d]; n = ROWNOTE.get((d,a)); fmin=float(fmin); fmax=float(fmax)
    rows.append(("/"+d, a, awg_sort(a), s.replace("x"," x "), float(cmin), float(cmax), float(res), round((fmin+fmax)/2,4), round((fmax-fmin)/2,4), fmin, fmax, float(wt), t, ins,
                 cond + ("; " + n if n else ""), src + "; " + CANC.format(d=d), pn(d,a)))
# sanity: resistance falls and diameters grow with size inside each sheet
from collections import defaultdict
by = defaultdict(list)
for r in rows: by[r[0]].append(r)
for d, rs in by.items():
    rs = sorted(rs, key=lambda r: -r[2])
    for p, q in zip(rs, rs[1:]):
        if not (q[6] < p[6] and q[7] > p[7] and q[11] > p[11] and q[5] > p[5]): print("CHECK", d, p[1], "->", q[1])
        if q[4] <= p[4]: print("CHECK cond min", d, p[1], q[1], p[4], q[4])
print(len(rows), "rows in", len(by), "sheets")
db = sqlite3.connect(os.path.join(here, "..", "Data", "connectors.db"))
cols = [c[1] for c in db.execute("PRAGMA table_info(wire_reference)")]
if APPLY:
    for c, t in (("awg_sort","INTEGER"),("finished_dia_min_in","REAL"),("finished_dia_max_in","REAL"),("part_number","TEXT")):
        if c not in cols: db.execute(f"ALTER TABLE wire_reference ADD COLUMN {c} {t}")
    db.execute("UPDATE wire_reference SET awg_sort = CAST(awg AS INTEGER), part_number = 'M22759' || spec_dash || '-' || awg || '-*' WHERE awg_sort IS NULL")
    db.execute("DELETE FROM wire_reference WHERE spec_dash IN (%s)" % ",".join("?"*len(by)), list(by))
    db.executemany("""INSERT INTO wire_reference (spec, spec_dash, awg, awg_sort, stranding, cond_dia_min_in, cond_dia_max_in, resistance_ohm_per_kft,
        finished_dia_in, finished_dia_tol_in, finished_dia_min_in, finished_dia_max_in, weight_lb_per_kft, temp_rating, insulation, notes, source, part_number)
        VALUES ('M22759',?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?,?)""", rows)
    db.commit(); print("COMMITTED", db.execute("select count(*), count(distinct spec_dash) from wire_reference").fetchone())
