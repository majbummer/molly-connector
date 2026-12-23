"""
Rebuild the Crimp Inspection, Solder, ESD and Harness reference tabs from the standards themselves:
IPC/WHMA-A-620E (Oct 2022), IPC J-STD-001H (Sep 2020) and ANSI/ESD S20.20-2014.
Rows are short summaries in our own words with the clause to read; they are not a substitute for the standard.
The earlier unsourced rows stay in *_unverified.   python rebuild_std_tabs.py [--apply]
"""
import sqlite3, os, sys
here = os.path.dirname(os.path.abspath(__file__)); APPLY = "--apply" in sys.argv
A620, J001, E2020 = "IPC/WHMA-A-620E (October 2022)", "IPC J-STD-001H (September 2020)", "ANSI/ESD S20.20-2014"
CRIMP = [  # category, item, requirement, classes, clause
 ("Wire preparation","Strip length","A-620 sets no strip length or strip tolerance. Strip length comes from the contact, the tool maker or the work instruction; the standard judges the result (insulation clearance and conductor in the inspection hole).","All","5.3.1, 5.3.3"),
 ("Wire preparation","Strand damage","Scraped, nicked or severed strands may not exceed Table 3-1. Class 3 is tighter than 1 and 2 and depends on whether the wire will be tinned. Damage within the table is a process indicator for Class 2 and 3.","1, 2, 3","3.2, Table 3-1"),
 ("Wire preparation","Cutting strands to fit","Strands may not be cut or the conductor otherwise reduced to make it fit a contact.","Defect 2, 3","3.2"),
 ("Machined contacts","Insulation clearance","Insulation flush with the barrel up to one wire diameter away is acceptable. More than one but under two diameters is a process indicator for Class 2 and 3. Two diameters or more, or insulation inside the barrel, is a defect.","1, 2, 3","5.3.1"),
 ("Machined contacts","Insulation support style","On contacts with an insulation support barrel the insulation must go into it.","Defect 1, 2, 3","5.3.2"),
 ("Machined contacts","Inspection hole","Conductor must be visible in the inspection hole. Insulation in the hole, no conductor in the hole, strands outside the barrel, or wires twisted together before insertion are defects.","Defect 1, 2, 3","5.3.3"),
 ("Machined contacts","Crimp location and damage","The indent need not be centered if the inspection hole is not deformed. An indent outside the crimp area, a deformed wire entry, a deformed inspection hole, exposed basis metal or a bent barrel are defects for Class 2 and 3. Double crimping, cracks, or a wire not held by the crimp are defects for all classes.","1, 2, 3","5.3.4"),
 ("Machined contacts","Building up small wire (CMA buildup)","Filler strands must show in the inspection hole and stick out no more than one wire diameter past the contact. Solid conductors may not be used as filler.","Defect 1, 2, 3","5.3.5"),
 ("Stamped and formed contacts","Bellmouth and conductor brush","These criteria apply to open-barrel stamped and formed contacts, not to machined contacts such as M39029.","1, 2, 3","5.1.4, 5.1.5"),
 ("Testing","Crimp tool verification","Crimp height or pull testing at each new setup and at the interval the User sets (Table 19-9). Class 3 requires pull testing. Tools may not go more than 30 days between verifications unless historical data supports a longer interval; for Class 3 a longer interval needs User agreement.","1, 2, 3","19.7, Table 19-9"),
 ("Testing","Pull force","Minimum pull values are in Table 19-12 (not Table 3-1, which is strand damage).","1, 2, 3","19.7.2, Table 19-12"),
 ("Installation","Contact seating","Every contact must be seated and locked. A contact not seated, or a missing contact where unused positions must be filled, is a defect.","Defect 1, 2, 3","9.5.1"),
 ("Installation","Contact retention check","Required in-process for all classes. Unless another test is specified, use push-click-pull: push the contact in until it clicks, then pull the wire taut. Connectors held only by potting are exempt.","1, 2, 3","19.7.5"),
]
SOLDER = [
 ("Materials","Solder alloy","Solder to J-STD-006 or equivalent. Sn60Pb40, Sn62Pb36Ag2 and Sn63Pb37 are named; other alloys may be used with objective evidence that they meet the standard.","1, 2, 3","3.2"),
 ("Materials","Lead-free solder","Alloys under 0.1% Pb not listed in J-STD-006 need Manufacturer and User agreement. Pb-free work needs a documented procedure that controls mixing of Pb and Pb-free. When specified, Class 3 needs a Pb-free control plan (GEIA-STD-0005-1 and -2 are given as examples for tin whisker control).","1, 2, 3","3.1, 3.2.1"),
 ("Materials","Solder pot purity","Pots used for tinning, gold removal or machine soldering are analyzed against the contaminant limits in Table 3-1. SnPb tin content is held within 1.5% of nominal; records are kept at least a year.","2, 3","3.2.2, Table 3-1"),
 ("Materials","Flux","Flux to J-STD-004 or equivalent. Class 2 and 3 use activity levels L0 or L1 of rosin, resin or organic flux; ORL1 may not be used for no-clean. Type H or M flux may never be used to tin stranded wire.","1, 2, 3","3.3"),
 ("Wire preparation","Insulation damage","No cuts, breaks, cracks or splits; no melting into the strands; thickness not reduced more than 20%; no charring (slight discoloration from thermal stripping is allowed).","Defect 1, 2, 3","5.1.1"),
 ("Wire preparation","Strand damage and birdcaging","Damaged strands within Table 5-1 are process indicators. Strand separation over one strand diameter is a defect for Class 3; separation beyond the insulation diameter is a defect for Class 2 and 3.","1, 2, 3","5.1.2, Table 5-1"),
 ("Wire preparation","Tinning stranded wire","Tin stranded wire that will be formed onto solder terminals or into splices. Never tin wire that goes into a crimp, a threaded fastener or a mesh splice. Solder may not wick into the part of the wire that must stay flexible.","1, 2, 3","5.1.3, 5.1.3.1"),
 ("Wire preparation","Tinning coverage","Solder must wet the tinned portion; pinholes, voids and dewetting may not exceed 5% of the tinned area.","Defect 3","5.1.3.2"),
 ("Solder cups","Cup soldering","Solder fills the cup. A fillet forms along the wire-to-cup contact and solder wets the whole inside of the cup (defect for Class 3, process indicator for Class 2). Buildup outside the cup must not affect form, fit or function. Cups may not be modified to take an oversize wire.","1, 2, 3","5.2, 5.5.3"),
 ("Solder cups","Insulation clearance","Insulation may not be embedded in the joint or interfere with it. The gap may be up to two wire diameters including insulation, or 1.5 mm (0.06 in), whichever is larger.","Defect 3 (process indicator 2)","5.4.1.1"),
 ("Solder joints","Wetting angle and appearance","The wetting angle may not exceed 90 degrees, except where the solder runs over the edge of the termination or solder mask. Dull, matte, gray or grainy joints are normal for some alloys and processes and are acceptable.","Defect 1, 2, 3","4.15"),
 ("Solder joints","Anomalies","Fractured, disturbed or cold joints, nonwetting, bridging (unless designed), solder violating electrical clearance, and inclusions are defects. Blowholes and pinholes are process indicators for Class 2 and 3 if the joint meets everything else.","1, 2, 3","4.15.2, Table 4-1"),
 ("Through-hole","Vertical fill","Class 3: 75% vertical fill, 270 degrees wetting on the destination side and 330 degrees on the source side. Class 2: 75%, or 50% / 1.2 mm (whichever is less) for leads tied to a thermal plane with 360 degrees source-side wetting. 100% fill is the process goal, not the acceptance limit.","2, 3","6.2.2, Table 6-6"),
 ("Cleaning","Cleaning designator","A C-code on the drawing sets cleaning and residue testing. With no code given, C-22 applies: clean both sides and test for ionic residue. C-00 is no-clean with no residue testing.","2, 3","8.1.1"),
 ("Cleaning","Residues","Visible residue that violates electrical clearance is a defect unless shown to be benign. When rosin testing is required, Class 3 allows at most 40 micrograms per cm2 (Class 2: 100).","1, 2, 3","8.5, 8.6, Table 8-3"),
 ("Process","Iron temperature and dwell time","J-STD-001H does not set iron temperatures or dwell times; the soldering process and its qualification do.","-","4.14, 8.1"),
]
ESD = [
 ("Program","Scope","Covers items damaged by 100 V HBM, 200 V CDM or 35 V on isolated conductors. The program must document the lowest sensitivity it handles; more sensitive items may need extra controls.","-","2.0, 6.1"),
 ("Program","Training","Initial training before handling ESD-sensitive items, then recurrent training at a frequency the Training Plan sets (the standard does not say annual). Records are kept and comprehension is verified.","-","7.2"),
 ("Program","Protected area (EPA)","Unprotected ESD-sensitive items are handled only inside an EPA with clearly marked boundaries. Untrained people must be escorted.","-","8.3"),
 ("Grounding","Ground and bonding","Equipment grounding conductor under 1.0 ohm impedance; auxiliary ground under 25 ohms to it; equipotential bonding under 1 x 10^9 ohms.","-","8.1, Table 1"),
 ("Personnel","Wrist strap system","Person plus strap under 3.5 x 10^7 ohms, at qualification and in compliance checks. Seated operators must wear a wrist strap. The strap's resistor reads 0.8 to 1.2 x 10^6 ohms; band interior under 1 x 10^5, exterior over 1 x 10^7.","-","8.2, Tables 2 and 3"),
 ("Personnel","Footwear and flooring","For standing work instead of a wrist strap: person, footwear and floor under 1 x 10^9 ohms and under 100 V body voltage. Both limits must be met.","-","8.2, Table 2"),
 ("Workstation","Worksurface","Point to point and point to ground under 1 x 10^9 ohms. Where CDM failures are a concern, a lower limit of 1 x 10^6 ohms should be considered.","-","Table 3"),
 ("Workstation","Ionizer","Offset voltage between -35 and +35 V. Discharge time is set by the user.","-","Table 3"),
 ("Workstation","Soldering iron","Tip to ground under 2.0 ohms at qualification and under 10 ohms in compliance checks; tip voltage under 20 mV.","-","Table 3"),
 ("Workstation","Insulators","Remove nonessential insulators (cups, wrappers, personal items). A process-required insulator over 2000 V/in within 30 cm (12 in), or over 125 V/in within 2.5 cm (1 in), must be moved farther away or neutralized with ionization.","-","8.3.1"),
 ("Workstation","Isolated conductors","A conductor that touches ESD-sensitive items and cannot be grounded must stay within 35 V of the item.","-","8.3.2"),
 ("Packaging and marking","Packaging","Defined by the organization to ANSI/ESD S541, or by the contract or drawing.","-","8.4"),
 ("Packaging and marking","Marking","As the contract, purchase order or drawing requires. If none is given, the program decides whether marking is needed and documents it.","-","8.5"),
 ("Device sensitivity","Test models","Device sensitivity is characterized by HBM (e.g. ANSI/ESDA/JEDEC JS-001) and CDM (ANSI/ESD S5.3.1, JESD22-C101). Machine Model testing is no longer required. Sensitivity class tables are in those test standards, not in S20.20.","-","Annex B"),
]
HARNESS = [
 ("Routing","Bend radius","The bundle's bend radius may not be smaller than the largest minimum of any wire in it. Class 3 minimums (multiples of outside diameter): unshielded wire 3x for AWG 10 and smaller, 5x larger; shielded 5x; flexible coax 10x; fixed coax 5x; polyimide-insulated 10x; composite insulation (AS22759/80-92, /180-192) 6x.","3 (other classes in table)","14.3.2, Table 14-1"),
 ("Securing","Lacing knots","Spot ties start with a clove hitch and finish with a locking knot (square or surgeon's). Bowknots and other nonlocking knots are defects. Continuous lacing uses lock stitches and starts and ends with a locking knot.","Defect 1, 2, 3","14.1"),
 ("Securing","Lacing cut end","Final cut end between 6 mm (0.25 in) and 13 mm (0.5 in) from the knot.","Defect 2, 3","14.1"),
 ("Securing","Lacing tape","Beeswax-impregnated tape may not be used on Class 3 product. Continuous lacing may not suit aerospace use per AS50881.","Defect 3","14.1"),
 ("Securing","Tie wrap tail","Cut off no longer than one tie wrap thickness. Longer is a process indicator for Class 2 and a defect for Class 3. Inverted or unlocked ties are defects.","2, 3","14.1"),
 ("Securing","Tightness","Ties may rotate but must not slide along the bundle. Distorting the bundle or compressing insulation more than 20% is a defect.","Defect 1, 2, 3","14.1.1"),
 ("Securing","Spacing","Ties evenly spaced to hold the bundle's shape; irregular spacing is a process indicator for Class 2 and 3. A-620 sets no fixed spacing.","1, 2, 3","14.1.3"),
 ("Coverings","Spiral wrap","Firm contact with the bundle, ends trimmed and secured. Unsecured ends or sharp edges are defects for Class 2 and 3. No overlap figure is given.","2, 3","16.3"),
 ("Installation","Clamping","Held securely, not pinched, insulation compressed no more than 20%. Filler rods, if used, extend 1 to 19 mm (0.04 to 0.75 in) each side of the clamp, on the gap side.","Defect 1, 2, 3","17.3.4"),
 ("Installation","Safety wire","To SAE AS567, NASM33540 or equivalent. Double-twist method for Class 2 and 3, except single wire in closely spaced patterns (5 cm or less between centers). No reused wire; pigtail at least four turns, no longer than 19 mm (0.75 in), bent back; wire pulls tight if the part loosens.","2, 3","17.2.3"),
 ("Identification","Wire marking location","Where the documentation says. If not specified, within 300 mm (12 in) of the breakout, wire end or rearmost connector accessory (defect for Class 2 and 3 if farther). Color bands read away from the connector. Marking over spot ties is a defect for Class 3.","2, 3","12.4"),
]
db = sqlite3.connect(os.path.join(here, "..", "Data", "connectors.db"))
sets = {"crimp_inspection": (CRIMP, A620), "solder_standards": (SOLDER, J001), "esd_reference": (ESD, E2020), "harness_standards": (HARNESS, A620)}
for t, (rows, src) in sets.items(): print(t, len(rows))
if APPLY:
    for t, (rows, src) in sets.items():
        db.execute(f"DROP TABLE IF EXISTS {t}")
        db.execute(f"CREATE TABLE {t} (id INTEGER PRIMARY KEY, category TEXT, item TEXT, requirement TEXT, classes TEXT, clause TEXT, source TEXT)")
        db.executemany(f"INSERT INTO {t} (category, item, requirement, classes, clause, source) VALUES (?,?,?,?,?,?)", [r + (src,) for r in rows])
    db.commit(); print("COMMITTED")
