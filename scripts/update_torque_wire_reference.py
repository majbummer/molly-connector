"""
Replace the unsourced torque and wire tables on the Reference page with values transcribed from the specifications.
The old tables had no source and did not match the documents: e.g. 38999 shell 25 "90-110 in-lb" (the spec's maximum coupling
torque is 40 in-lb), 5015 torques (MIL-DTL-5015H has no coupling torque requirement), M22759/16 sizes 30-26 (the sheet starts at 24),
/16 called PTFE (it is ETFE), /32 called 200 C (it is 150 C), and resistances 3x too high (22 AWG 0.0549 ohm/ft; the sheet's max is
16.2 ohm/1000 ft). Current ratings had no source and are dropped (see SAE-AS50881).   python update_torque_wire_reference.py [--apply]
"""
import sqlite3, os, sys
here = os.path.dirname(os.path.abspath(__file__)); APPLY = "--apply" in sys.argv
NM = 0.1129848
T = []  # spec, shell, group, coupling, min_inlb, max_inlb, min_nm, max_nm, notes, source
S38 = "MIL-DTL-38999N w/Amendment 2 (27 Jul 2026), 3.11 table VI"
for sh, mx, mxn, mn, mnn in [(8,8,.9,2,.2),(9,8,.9,2,.2),(10,12,1.4,2,.2),(11,12,1.4,2,.2),(12,16,1.8,2,.2),(13,16,1.8,2,.2),(14,20,2.3,4,.4),(15,20,2.3,3,.3),
                             (16,24,2.7,4,.4),(17,24,2.7,3,.3),(18,28,3.2,5,.6),(19,28,3.2,3,.3),(20,32,3.6,6,.7),(21,32,3.6,5,.6),(22,36,4.1,7,.8),(23,36,4.1,5,.6),(24,36,4.1,7,.8),(25,40,4.6,5,.6)]:
    T.append(("MIL-DTL-38999", str(sh), "All series", "Bayonet, threaded or breech", mn, mx, mnn, mxn, "Min = minimum disengagement torque; max = maximum engagement and disengagement torque.", S38))
S26 = "MIL-DTL-26482J w/Amendment 2 (5 Mar 2024), 3.6.2 table V (series 1), 3.6.3 table VI (series 2)"
for sh, mx, mxn, mn, mnn in [(8,8,.904,1,.113),(10,12,1.36,1,.113),(12,16,1.81,2,.226),(14,20,2.26,4,.452),(16,24,2.71,4,.452),(18,28,3.16,4,.452),(20,32,3.61,6,.678),(22,36,4.07,7,.791),(24,44,4.97,7,.791)]:
    T.append(("MIL-DTL-26482", str(sh), "Series 1", "Bayonet", mn, mx, mnn, mxn, "Min = minimum disengagement torque; max = maximum engagement and disengagement torque (mated with the maximum number of contacts).", S26))
for sh, mx, mxn, mn, mnn in [(8,8,.904,1,.113),(10,10,1.13,1,.113),(12,14,1.58,2,.226),(14,17,1.92,4,.452),(16,23,2.60,4,.452),(18,26,2.94,4,.452),(20,31,3.50,6,.678),(22,38,4.29,7,.791),(24,38,4.29,7,.791)]:
    T.append(("MIL-DTL-26482", str(sh), "Series 2", "Bayonet", mn, mx, mnn, mxn, "Min = minimum disengagement torque; max = maximum engagement and disengagement torque. RFI plugs may exceed these by up to 20 percent.", S26))
S83 = "MIL-DTL-83723H w/Amendment 4 (26 Jan 2024), 3.5.10 table IV (type B) and table V (type T)"
for sh, mx, mn in [("08",8,2),("10",12,2),("12",14,2),("14",20,4),("16",24,4),("18",28,4),("20",32,6),("22",36,7),("24",44,7)]:
    T.append(("MIL-DTL-83723", sh, "Series III, type B", "Bayonet", mn, mx, round(mn*NM,2), round(mx*NM,2), "Min = minimum disengagement torque; max = maximum engagement and disengagement torque. N-m converted here; the spec gives pound-inches only.", S83))
for sh, ref, cpl, umin, umax in [("08","8S",12,8,20),("10","10S",14,8,25),("11","10SL",14,8,25),("12","12",16,10,28),("13","12S",16,10,28),("14","14",20,12,35),("15","14S",20,12,35),
                                 ("16","16",24,16,40),("17","16S",24,16,40),("18","18",30,22,45),("20","20",40,28,52),("22","22",46,35,65),("24","24",55,40,75),("28","28",66,50,90),
                                 ("32","32",78,60,105),("36","36",93,65,115),("40","40",106,70,125)]:
    T.append(("MIL-DTL-83723", f"{sh} (AS50151 {ref})", "Series II, type T", "Threaded", umin, cpl, round(umin*NM,2), round(cpl*NM,2),
              f"Max = maximum coupling torque; min = minimum uncoupling torque; maximum uncoupling torque {umax} lb-in. N-m converted here.", S83))
for sh, cpl, umin, umax in [("08",11,5,18),("10",13,6,23),("12",14,6,25),("14",18,8,32),("16",21,9,36),("18",27,11,40),("20",31,13,45),("22",32,13,59),("24",46,19,63)]:
    T.append(("MIL-DTL-83723", sh, "Series III, type T", "Threaded", umin, cpl, round(umin*NM,2), round(cpl*NM,2),
              f"Max = maximum coupling torque; min = minimum uncoupling torque; maximum uncoupling torque {umax} lb-in. N-m converted here.", S83))
W = []  # dash, awg, stranding, cond_min, cond_max, res_kft, fin_dia, fin_tol, weight_kft, temp, insulation, notes, source
S16 = "MIL-W-22759/16A (10 Mar 1981), table I (last MIL revision; now SAE-AS22759/16)"
for awg, st, cmin, cmax, res, fd, tol, wt in [(24,"19 x 36",.023,.024,26.2,.045,.002,2.57),(22,"19 x 34",.029,.031,16.2,.052,.002,3.68),(20,"19 x 32",.037,.039,9.88,.060,.002,5.36),
        (18,"19 x 30",.046,.049,6.23,.071,.002,7.89),(16,"19 x 29",.052,.055,4.81,.079,.002,9.95),(14,"19 x 27",.065,.069,3.06,.093,.002,14.9),(12,"37 x 28",.084,.089,2.02,.114,.003,22.6),
        (10,"37 x 26",.106,.112,1.26,.139,.003,35.1),(8,"133 x 29",.158,.169,.701,.199,.003,63.5),(6,"133 x 27",.198,.212,.445,.250,.003,99.9),(4,"133 x 25",.250,.268,.280,.312,.004,157.0)]:
    W.append(("/16", awg, st, cmin, cmax, res, fd, tol, wt, 150, "Extruded ETFE, medium weight", "Tin-coated copper, 600 V", S16))
S32 = "MIL-W-22759/32C (9 Sep 1988) w/Amendment 2 (7 Sep 1999), table I (last MIL revision; now SAE-AS22759/32)"
for awg, st, cmin, cmax, res, fd, tol, wt in [(30,"7 x 38",.011,.013,108.4,.024,.002,.66),(28,"7 x 36",.014,.016,68.6,.027,.002,.91),(26,"19 x 38",.018,.020,41.3,.032,.002,1.4),
        (24,"19 x 36",.023,.025,26.2,.037,.002,2.0),(22,"19 x 34",.029,.031,16.2,.043,.002,2.8),(20,"19 x 32",.037,.039,9.88,.050,.002,4.3),(18,"19 x 30",.046,.049,6.23,.060,.002,6.5),
        (16,"19 x 29",.052,.055,4.81,.068,.002,8.3),(14,"19 x 27",.065,.069,3.06,.085,.003,13.0),(12,"37 x 28",.084,.089,2.02,.103,.003,19.7)]:
    W.append(("/32", awg, st, cmin, cmax, res, fd, tol, wt, 150, "Crosslinked modified ETFE, lightweight", "Tin-coated copper, 600 V", S32))
db = sqlite3.connect(os.path.join(here, "..", "Data", "connectors.db"))
print("torque rows:", len(T), "wire rows:", len(W))
if APPLY:
    db.execute("DROP TABLE IF EXISTS torque_specs_old"); db.execute("ALTER TABLE torque_specs RENAME TO torque_specs_old")
    db.execute("""CREATE TABLE torque_specs (id INTEGER PRIMARY KEY, spec TEXT, shell_size TEXT, shell_class TEXT, coupling_type TEXT,
                  torque_min_inlb REAL, torque_max_inlb REAL, torque_min_nm REAL, torque_max_nm REAL, notes TEXT, source TEXT)""")
    db.executemany("INSERT INTO torque_specs (spec, shell_size, shell_class, coupling_type, torque_min_inlb, torque_max_inlb, torque_min_nm, torque_max_nm, notes, source) VALUES (?,?,?,?,?,?,?,?,?,?)", T)
    db.execute("DROP TABLE torque_specs_old")
    db.execute("DROP TABLE IF EXISTS wire_reference")
    db.execute("""CREATE TABLE wire_reference (id INTEGER PRIMARY KEY, spec TEXT, spec_dash TEXT, awg INTEGER, stranding TEXT, cond_dia_min_in REAL, cond_dia_max_in REAL,
                  resistance_ohm_per_kft REAL, finished_dia_in REAL, finished_dia_tol_in REAL, weight_lb_per_kft REAL, temp_rating INTEGER, insulation TEXT, notes TEXT, source TEXT)""")
    db.executemany("INSERT INTO wire_reference (spec, spec_dash, awg, stranding, cond_dia_min_in, cond_dia_max_in, resistance_ohm_per_kft, finished_dia_in, finished_dia_tol_in, weight_lb_per_kft, temp_rating, insulation, notes, source) VALUES ('M22759',?,?,?,?,?,?,?,?,?,?,?,?,?)", W)
    db.commit(); print("COMMITTED")
