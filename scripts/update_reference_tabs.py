"""
Rebuild the Finish Codes, Wire Colors and Heat Shrink tables from the specifications, correct the glossary, and hide the
crimp inspection / solder / ESD / harness tables (their content paraphrases IPC, J-STD and ANSI/ESD documents that were never
checked; rows are kept in *_unverified tables with a hidden_reason).   python update_reference_tabs.py [--apply]
"""
import sqlite3, os, sys, json
here = os.path.dirname(os.path.abspath(__file__)); APPLY = "--apply" in sys.argv
db = sqlite3.connect(os.path.join(here, "..", "Data", "connectors.db"))

# ---------------- finish codes ----------------
F = []  # spec, code, applies_to, material, finish, temp, features, notes, source
S38 = "MIL-DTL-38999N w/Amendment 2, table II"
ss = {"A":"48 h static","B":"500 h dynamic","C":"500 h dynamic","D":"48 h static","E":"500 h dynamic","F":"48 h static","G":"48 h static","H":"500 h dynamic",
      "J":"2000 h dynamic","K":"500 h dynamic","L":"500 h dynamic","M":"2000 h dynamic","N":"48 h static","R":"96 h static","S":"500 h dynamic","T":"500 h dynamic",
      "U":"96 h static","V":"500 h dynamic","W":"500 h dynamic","Y":"500 h dynamic","Z":"500 h dynamic","AA":"1000 h dynamic","AB":"1000 h dynamic"}
I2, I2H, I3, I3H = "Series I/II finish", "Series I/II hermetic finish", "Series III/IV class", "Series III/IV hermetic class"
for code, app, mat, fin, hi, feat in [
    ("A",[I2],"Aluminum","Cadmium, yellow",150,"Conductive, nickel underplate"),
    ("B",[I2],"Aluminum","Cadmium, olive drab",175,"Conductive"),
    ("C",[I2,I3],"Aluminum","Anodic",200,"Nonconductive"),
    ("D",[I2],"Aluminum","Fused tin",150,"Conductive"),
    ("E",[I2],"Stainless steel","Passivated",200,"Conductive"),
    ("F",[I2,I3],"Aluminum","Electroless nickel",200,"Conductive plating"),
    ("G",[I3],"Aluminum","Electroless nickel",200,"Same as F, but space grade"),
    ("H",[I3H],"Stainless steel","Passivated",200,"Same as Y, but space grade"),
    ("J",[I3],"Composite","Cadmium, olive drab",175,"Conductive plating"),
    ("K",[I3],"Stainless steel","Passivated",200,"Firewall, conductive"),
    ("L",[I2,I3],"Stainless steel","Electrodeposited nickel",200,"Conductive plating"),
    ("M",[I3],"Composite","Electroless or electrodeposited nickel",200,"Conductive plating"),
    ("N",[I2H,I3H],"Stainless steel","Electrodeposited nickel",200,"Conductive"),
    ("R",[I2,I3],"Aluminum","Electroless nickel",200,"Same as F, but higher corrosion requirement"),
    ("S",[I3],"Stainless steel","Electrodeposited nickel",200,"Firewall, more conductive than K"),
    ("T",[I2,I3],"Aluminum","Nickel fluorocarbon polymer",175,"Conductive plating"),
    ("U",[I2],"Aluminum","Cadmium, yellow",150,"Same as A, but higher corrosion requirement"),
    ("V",[I2,I3],"Aluminum","Tin-zinc",175,"Conductive. Not approved for NAVAIR use"),
    ("W",[I3],"Aluminum","Cadmium, olive drab",175,"Conductive plating"),
    ("Y",[I3H],"Stainless steel","Passivated",200,"Conductive plating"),
    ("Z",[I2,I3],"Aluminum","Zinc-nickel",175,"Conductive plating"),
    ("AA",[I2,I3],"Aluminum","Tri-nickel alloy",200,"Conductive plating. Not approved for NAVAIR use"),
    ("AB",[I2,I3],"Aluminum","Tin-zinc",175,"Higher performance variant of V. Not approved for NAVAIR use")]:
    F.append(("MIL-DTL-38999", code, ", ".join(app), mat, fin, f"-65 to {hi} °C", feat, f"Salt spray {ss[code]}.", S38))
S26 = "MIL-DTL-26482J w/Amendment 2, table I and 3.3.9.4-3.3.9.5"
for code, mat, fin, t, feat, note in [
    ("T","Aluminum","Nickel fluorocarbon polymer","125 °C","Conductive, nonreflective","500 h dynamic salt spray."),
    ("W","Aluminum","Cadmium, olive drab","125 °C","Conductive","48 h salt spray."),
    ("K","Aluminum","Zinc-nickel, black (ASTM B841 type D)","125 °C","Conductive, nonreflective","500 h dynamic salt spray."),
    ("V","Aluminum","Tin-zinc over electroless nickel","125 °C","Conductive","500 h dynamic salt spray. Not approved for NAVAIR use."),
    ("AA","Aluminum","Tri-nickel alloy (electroless nickel)","125 °C","Conductive","1000 h dynamic salt spray. Not approved for NAVAIR use."),
    ("AB","Aluminum","Tin-zinc, as V","125 °C","Conductive","1000 h dynamic salt spray. Not approved for NAVAIR use."),
    ("H","Stainless steel or tin-plated ferrous alloy","Passivated (stainless) or tin over nickel (ferrous)","125 °C","Hermetic","Shell types A and B stainless; types C and Y ferrous.")]:
    F.append(("MIL-DTL-26482", code, "Series 1 finish" if code!="H" else "Series 1 class (hermetic)", mat, fin, t, feat, note, S26))
for code, mat, fin, t, feat, note in [
    ("A","Aluminum","Hard anodic (MIL-PRF-8625 type III)","200 °C","Nonconductive, grommet seal",""),
    ("L","Aluminum","Electroless nickel","200 °C","Conductive, fluid resistant","Created for space use; the spec calls it unsuitable for Navy and most Air Force use (low corrosion resistance). Replaces series 2 class E."),
    ("H","Stainless steel or tin-plated ferrous alloy","Passivated (stainless) or tin over nickel (ferrous)","175 °C","Hermetic seal",""),
    ("N","Ferrous alloy","Tin over nickel","175 °C","Hermetic seal, crimp termination","Shell type D."),
    ("W","Aluminum","Cadmium, olive drab","175 °C","Conductive, corrosion and fluid resistant","500 h dynamic salt spray."),
    ("K","Aluminum","Zinc-nickel, black","175 °C","Conductive, corrosion and fluid resistant","500 h dynamic salt spray."),
    ("T","Aluminum","Nickel fluorocarbon polymer","175 °C","Conductive, corrosion and fluid resistant","500 h dynamic salt spray."),
    ("V","Aluminum","Tin-zinc over electroless nickel","175 °C","Conductive","Not approved for NAVAIR use."),
    ("AA","Aluminum","Tri-nickel alloy (electroless nickel)","200 °C","Conductive","1000 h dynamic salt spray. Not approved for NAVAIR use."),
    ("AB","Aluminum","Tin-zinc, as V","125 °C as printed","Conductive","The spec prints 125 °C for series 2 class AB, although series 2 is a 175 °C series. Not approved for NAVAIR use.")]:
    F.append(("MIL-DTL-26482", code, "Series 2 class", mat, fin, t, feat, note, S26))
F.append(("MIL-DTL-26482", "E, P, J, F", "Series 1 classes", "Aluminum", "Takes a finish letter (W, T, K, V, AA or AB)", "125 °C", "Seal and construction classes, not finishes",
          "E grommet seal, P potted seal, J gland seal for jacketed cable, F grommet seal with strain relief clamp.", S26))
S50 = "MIL-DTL-5015H w/Amendment 1, 3.3.6.1 and table XIX (cancelled 23 Dec 2009; replaced by SAE-AS50151)"
for code, mat, fin, t, feat, note in [
    ("A","Aluminum","Cadmium, olive drab","85 °C (1000 h), 125 °C (60 h)","Solid shell, solder contacts",""),
    ("B","Aluminum","Cadmium, olive drab","85 °C (1000 h), 125 °C (60 h)","Split shell, solder contacts",""),
    ("C","Aluminum","Cadmium, olive drab","85 °C (1000 h), 125 °C (60 h)","Pressurized, solder contacts","Inactive for new design; use class L."),
    ("D","Wrought aluminum","Cadmium over nickel, olive drab","125 °C (20 yr), 175 °C (1000 h)","High-impact shock, crimp",""),
    ("DJ","Wrought aluminum","Cadmium over nickel, olive drab","125 °C (20 yr), 175 °C (1000 h)","High-impact shock with backshell assembly",""),
    ("E","Aluminum","Cadmium, olive drab","85 °C (1000 h), 125 °C (60 h)","Environment resistant, solder","Inactive for new design; use class L."),
    ("F","Aluminum","Cadmium, olive drab","85 °C (1000 h), 125 °C (60 h)","Environment resistant with clamp, solder",""),
    ("H","Ferrous alloy","Electroless nickel","175 °C","Hermetic seal",""),
    ("K","Ferrous alloy","Series I: cadmium, olive drab. Series II/III: electroless nickel","175 °C","Firewall",""),
    ("L","Aluminum","Electroless nickel","200 °C","Fluid resistant, crimp",""),
    ("P","Aluminum","Cadmium, olive drab","85 °C (1000 h), 125 °C (60 h)","Potting seal, solder",""),
    ("R","Aluminum","Cadmium, olive drab","85 °C (1000 h), 125 °C (60 h)","Grommet seal without clamp",""),
    ("U","Aluminum","Electroless nickel","200 °C","Fluid resistant, crimp","Inactive for new design; use class L."),
    ("W","Aluminum","Cadmium over nickel, olive drab","125 °C (20 yr), 175 °C (1000 h)","General purpose, crimp",""),
    ("DS","Corrosion-resistant steel","Cadmium, black","","Stainless version of D",""),
    ("HS, KS, LS, US","Corrosion-resistant steel","Passivated","","Stainless versions of H, K, L, U",""),
    ("HT","Ferrous alloy","Fused tin","","Hermetic",""),
    ("KT","Ferrous alloy","Cadmium, olive drab","","Firewall, series II and III","")]:
    F.append(("MIL-DTL-5015", code, "Class", mat, fin, t, feat, note, S50))
S83 = "MIL-DTL-83723H w/Amendment 4, 1.2, table I and 3.4.6.1"
for code, mat, fin, t, feat, note in [
    ("A","Aluminum","Hard anodic","200 °C","Nonconductive, fluid resistant insert",""),
    ("G","Stainless steel","Passivated","200 °C","Conductive, fluid resistant insert",""),
    ("H","Steel","Fused or bright tin","150 °C","Hermetic, solder cup and feed-thru contacts",""),
    ("J","Steel","Tin","150 °C","Hermetic, eyelet contacts","1.2 and table I describe a tin-finished steel shell at 150 °C, but 3.4.6.1 lists J with the passivated stainless classes at 200 °C."),
    ("K","Stainless steel","Passivated","200 °C","Firewall",""),
    ("L","Steel (receptacles)","Electrodeposited nickel","200 °C","Hermetic, eyelet contacts",""),
    ("M","Aluminum","Electrodeposited aluminum","175 °C","Conductive, nonreflective, 500 h salt spray",""),
    ("N","Steel","Electrodeposited nickel","200 °C","Firewall plugs; environmental or hermetic receptacles",""),
    ("P","Stainless steel","Passivated","200 °C","Hermetic, eyelet contacts",""),
    ("R","Aluminum","Electroless nickel","200 °C","Conductive","Replaces cancelled class F."),
    ("S","Stainless steel","Passivated","200 °C","Firewall, RFI grounding",""),
    ("T","Aluminum","Nickel fluorocarbon polymer","175 °C","Conductive, nonreflective, 500 h salt spray",""),
    ("W","Aluminum","Cadmium, olive drab","175 °C","Conductive, 500 h salt spray",""),
    ("Y","Stainless steel","Passivated","200 °C","Hermetic, solder cup and feed-thru contacts",""),
    ("Z","Aluminum","Zinc-nickel, black","175 °C","Conductive, nonreflective, 500 h salt spray","")]:
    F.append(("MIL-DTL-83723", code, "Class", mat, fin, t, feat, note, S83))

# ---------------- wire colors ----------------
HEX = {"Black":"#1a1a1a","Brown":"#7b4a1e","Red":"#c8102e","Orange":"#f27a00","Yellow":"#f5d000","Green":"#1f8a3b","Blue":"#1f4fd1","Violet":"#7a3ea8","Gray":"#8a8a8a","White":"#f2f2f2"}
FUNC = {"0":"Control grids and transistor bases, low logic","1":"Heaters or filaments","2":"Power supply, B+","3":"Screen grids, clock",
        "4":"Cathodes and transistor emitters, high logic","5":"Grounds, grounded elements","6":"Anodes (plates) and transistor collectors, control","7":"Power supply, minus"}
ALT = {"90":"0","91":"1","92":"2","93":"3","94":"4","95":"5","96":"6","97":"7"}
DC = {"2":"DC +151 to +500 V","92":"DC +61 to +150 V","912":"DC +26 to +60 V","923":"DC +7 to +25 V","924":"DC +2 to +6 V","7":"DC -26 to -60 V","97":"DC -11 to -25 V","947":"DC -2 to -10 V","5":"DC ground"}
S681 = "MIL-STD-681F w/Change 1 (validated by Notice 2, 4 Jun 2026)"
W = []  # category, color, code, hex, use, notes, source, sort
for i, (code, cols) in enumerate(json.load(open(os.path.join(here, "mil_std_681_table1.json")))):
    use = []
    if code in FUNC: use.append(FUNC[code] + " (table II)")
    if code in ALT: use.append(FUNC[ALT[code]] + " (table II alternate)")
    if code in DC: use.append(DC[code] + " (table III, optional)")
    W.append(("Table I - preferred color sequence", "/".join(cols), code, ",".join(HEX[c] for c in cols), "; ".join(use), "", S681 + ", table I", i))
for i, (svc, a, b, c, n, g) in enumerate([("115 V 60 Hz single phase","Black","-","-","White","Green"),("208 V 60 Hz 3-phase Y","Black","Red","Orange or blue","White","Green"),
        ("230 V 60 Hz 3-phase delta","Black","Red","Orange or blue","-","Green"),("115 V 400 Hz 3-phase delta","Black","Red","Orange or blue","-","Green"),
        ("208 V 400 Hz 3-phase Y","Black","Red","Orange or blue","White","Green")]):
    W.append(("Table IV - AC power, 100 V and above", svc, "", "", f"Phase A {a}; phase B {b}; phase C {c}; neutral {n}; ground {g}",
              "Optional colors: phase A gray, phase B white/gray, phase C white/brown/gray, neutral white. Below 100 V AC use gray unless the optional code is specified.", S681 + ", table IV", 1000+i))

# ---------------- heat shrink ----------------
H = []  # part, class, supplied_min, recovered_max, wall, tol, notes
rows1 = [(101,.046,.023,.016,.003),(102,.063,.031,.017,.003),(103,.093,.046,.020,.003),(104,.125,.062,.020,.003),(105,.187,.093,.020,.003),(106,.250,.125,.025,.003),
         (107,.375,.187,.025,.003),(108,.500,.250,.025,.003),(109,.750,.375,.030,.003),(110,1.000,.500,.035,.005),(111,1.500,.750,.040,.006),(112,2.000,1.000,.045,.007),
         (113,3.000,1.500,.050,.008),(114,4.000,2.000,.055,.009)]
for n, s, r, w, t in rows1: H.append((f"M23053/5-{n}-*", "1 - flame resistant", s, r, w, t, ""))
for n, s, r in [(115,1.000,.275),(116,2.000,.550),(117,3.000,.810),(118,4.000,1.050),(119,1.000,.462),(120,2.375,.680),(121,3.000,.840),(122,3.750,.930),(123,4.500,1.450)]:
    H.append((f"M23053/5-{n}-*", "1 - overexpanded", s, r, .045, .007, ""))
for n, s, r, w, t in rows1: H.append((f"M23053/5-{n+100}-C", "2 - flammable, clear only", s, r, w, t, ""))
for n, s, r, w, t in rows1[:11]: H.append((f"M23053/5-{n+200}-*", "3 - highly flame resistant", s, r, w, t, ""))
S235 = "MIL-DTL-23053/5C (17 Jun 1996), table I (cancelled 16 Sep 1999; superseded by SAE-AMS-DTL-23053/5)"

# ---------------- glossary corrections ----------------
G = {
 "AS9100": (None, None, "Revision D was published in 2016; check SAE/IAQG for the current revision."),
 "Backshell": (None, "M85049, strain relief, EMI", "Common types: straight, 45°, 90°, in-line, clamp style. M85049 part numbers come from MIL-C-85049, cancelled 19 Jun 2003 and superseded by SAE-AS85049."),
 "Bayonet Coupling": ("Push-and-rotate coupling that locks in a fraction of a turn. Faster to mate than threaded coupling. Used by MIL-DTL-26482, MIL-DTL-38999 series I and II, and MIL-DTL-83723 type B.", None, None),
 "Contact Retention": ("The axial load a seated contact must hold in its insert cavity without being pushed out. Each connector specification sets a minimum and tests it.", None, None),
 "Electroless Nickel": ("Chemical nickel plating deposited without electric current, so the thickness is uniform on complex shapes. Common conductive finish on MIL-spec connectors (MIL-DTL-38999 classes F, G and R; MIL-DTL-26482 series 2 class L).", None,
                        "MIL-DTL-26482J says class L is unsuitable for Navy and most Air Force use because of the low corrosion resistance of electroless nickel."),
 "Front Release": ("Contact removal method where the extraction tool goes in from the front (mating face) of the connector.", None,
                   "The connector must be unmated to remove contacts. MIL-DTL-26482 series 1 and MIL-DTL-5015 series II use front release crimp contacts."),
 "Hermetic": (None, None, "Typically glass-to-metal seals. MIL-DTL-38999 hermetic classes are H, N and Y (table II)."),
 "Insert Arrangement": (None, None, "Not all insert arrangements exist in every shell size. Arrangements are defined in MIL-STD-1560 (38999), MIL-STD-1669 (26482), MIL-STD-1651 and MIL-STD-1554 (83723)."),
 "Keying": ("Physical features that let only connectors with the same key position mate. The position letter or number in the part number selects it; N is the normal position.", None,
            "Each specification defines its own alternate positions, e.g. A to E in MIL-DTL-38999 series III and N through 5 (series II) or 6 through Y (series III) in MIL-DTL-83723."),
 "Olive Drab Cadmium": ("Cadmium electroplate with an olive drab chromate conversion coat, over aluminum (or other) shells. Gives corrosion and galvanic protection and is conductive.", None,
                        "Being replaced by zinc-nickel in new designs because of cadmium restrictions: MIL-DTL-38999 class Z, MIL-DTL-26482 finish K, MIL-DTL-83723 class Z. In MIL-DTL-38999, olive drab cadmium is class W (series III/IV) or B and J."),
 "Positioner": ("Adapter that fits into a hand crimp tool and locates the contact in the indenters at the right depth along the barrel. Different contacts need different positioners.", None,
                "The wire size selector on the tool sets the indent depth; the positioner sets where on the contact the crimp lands."),
 "QPD": ("Qualified Products Database. The electronic system DLA uses for Qualified Products Lists (QPLs) and Qualified Manufacturers Lists (QMLs).", None, "Search at qpldocs.dla.mil. More current than printed QPLs."),
 "Reverse Bayonet": ("Variant of bayonet coupling used by SAE-AS95234 connectors; see that specification for the coupling detail.", None, ""),
 "Series III": ("MIL-DTL-38999 series III: threaded, self-locking coupling. Shell styles include /20 (wall mount receptacle), /24 (jam nut receptacle) and /26 (straight plug). Shell size letters A to J.", None,
                "Classes C, F, G, H, J, K, L, M, N, R, S, T, V, W, Y, Z, AA and AB (MIL-DTL-38999N table II)."),
 "Shell Size": (None, None, "In MIL-DTL-38999 series III/IV part numbers the size is a letter: A=9, B=11, C=13, D=15, E=17, F=19, G=21, H=23, J=25. MIL-DTL-5015 uses numbers, some with S or SL suffixes (e.g. 10SL, 14S)."),
 "Solder Cup": (None, None, "In MIL-DTL-38999 solder cups appear on hermetic connectors, which still use the P (pin) and S (socket) contact letters. There is no PH or SH designator. Solder joints are made to J-STD-001."),
 "Strip Length": (None, None, "Specified per contact and wire combination. Where a contact page shows a strip length, it states its source."),
 "Zinc-Nickel": (None, None, "Preferred finish where cadmium is restricted. MIL-DTL-38999 class Z, MIL-DTL-26482 finish K and MIL-DTL-83723 class Z (all black, 500 h dynamic salt spray)."),
 "DPRV": ("Delegated Product Release Verification. A customer delegates product release to a supplier employee it has trained and approved, who verifies and releases product on the customer's behalf.", "FAI, AS9102, DQR",
          "Terms and rules are customer-specific; follow the customer's supplier quality requirements."),
 "Contact Size": ("Physical size designation for the contact (pin or socket). Examples: 8, 12, 16, 20, 22D. A smaller number is a larger contact.", None, None),
 "Lacing": (None, "Spiral wrap, cable tie, A-A-52080", "Specified by drawing or work instruction. Lacing tape was MIL-T-43435, superseded by A-A-52080 through A-A-52084."),
 "D38999": (None, None, "Series III and IV are the most common in new designs."),
}

HID = ["crimp_inspection","solder_standards","esd_reference","harness_standards"]
print("finish", len(F), "colors", len(W), "heat shrink", len(H), "glossary edits", len(G))
if APPLY:
    db.execute("DROP TABLE IF EXISTS finish_codes")
    db.execute("CREATE TABLE finish_codes (id INTEGER PRIMARY KEY, spec TEXT, code TEXT, applies_to TEXT, material TEXT, finish TEXT, temp_rating TEXT, environment TEXT, notes TEXT, source TEXT)")
    db.executemany("INSERT INTO finish_codes (spec, code, applies_to, material, finish, temp_rating, environment, notes, source) VALUES (?,?,?,?,?,?,?,?,?)", F)
    db.execute("DROP TABLE IF EXISTS wire_colors")
    db.execute("CREATE TABLE wire_colors (id INTEGER PRIMARY KEY, category TEXT, color TEXT, color_code TEXT, hex_display TEXT, typical_use TEXT, notes TEXT, source TEXT, sort INTEGER)")
    db.executemany("INSERT INTO wire_colors (category, color, color_code, hex_display, typical_use, notes, source, sort) VALUES (?,?,?,?,?,?,?,?)", W)
    db.execute("DROP TABLE IF EXISTS heat_shrink")
    db.execute("CREATE TABLE heat_shrink (id INTEGER PRIMARY KEY, part_number TEXT, sleeving_class TEXT, supplied_id_min_in REAL, recovered_id_max_in REAL, wall_in REAL, wall_tol_in REAL, notes TEXT, source TEXT)")
    db.executemany(f"INSERT INTO heat_shrink (part_number, sleeving_class, supplied_id_min_in, recovered_id_max_in, wall_in, wall_tol_in, notes, source) VALUES (?,?,?,?,?,?,?,'{S235}')", H)
    for term, (d, rel, notes) in G.items():
        cur = db.execute("SELECT definition, related_terms, notes FROM glossary WHERE term=?", (term,)).fetchone()
        assert cur, term
        db.execute("UPDATE glossary SET definition=?, related_terms=?, notes=? WHERE term=?", (d or cur[0], rel or cur[1], notes if notes is not None else cur[2], term))
    for t in HID:
        db.execute(f"DROP TABLE IF EXISTS {t}_unverified")
        db.execute(f"CREATE TABLE {t}_unverified AS SELECT *, 'Paraphrases IPC/J-STD/ANSI-ESD documents that were never checked; several values conflict with those standards' AS hidden_reason FROM {t}")
        db.execute(f"DELETE FROM {t}")
    db.commit(); print("COMMITTED")
