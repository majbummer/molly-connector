"""
Rewrite the MIL-Spec Guide overview (table milspec_reference) so every statement comes from a document, and add a source column.
The old text had no source and several errors (e.g. MIL-W-22759/16 called PTFE, /32 called 200 C, MIL-DTL-26482 given size 22D, AS95234
given sizes 16 and 20, MIL-DTL-5015 and MIL-W-22759 shown as current although both were cancelled). Statements below are from the scope,
classification and intended-use sections of the current base specs on ASSIST (downloaded 23 Dec 2026), their cancellation notices, ASSIST
document titles, or this site's own verified data where noted.   python update_milspec_reference.py [--apply]
"""
import sqlite3, os, sys
here = os.path.dirname(os.path.abspath(__file__)); APPLY = "--apply" in sys.argv
R = [
 dict(spec="MIL-DTL-38999", common_name="D38999 / MS27466-MS27513 (Series I-IV)", supersedes="MIL-C-38999", superseded_by=None,
  description="Miniature, high density, circular, environment resistant connectors with removable crimp contacts, plus hermetically sealed receptacles with fixed contacts (1.1). Four series, not intermateable with each other: I scoop-proof bayonet; II non-scoop-proof bayonet, low silhouette; III scoop-proof triple-start self-locking threaded (metric); IV scoop-proof breech coupling (metric) (1.2.1).",
  connector_types="Plugs: straight with or without spring fingers, lanyard release. Receptacles: box mounting, wall mounting, jam nut, solder mounting, thru-bulkhead (1.2.1)",
  contact_sizes="23, 22D, 22M, 22, 20, 16, 12, 10; size 8 twinax and coax (table IV). 22M and 22 are inactive for new design.",
  shell_styles="Series I and II: MS numbers (e.g. MS27467). Series III and IV: D38999/20-type slash sheets (1.3)",
  environment="-65 C to +200 C maximum, or as specified for the class (1.1). All series include EMI shielding capability; series I, III and IV have conductive finishes (1.2).",
  typical_use="Series I: weapon systems needing quick-disconnect blind mating; high vibration; SWAMP areas with proper accessories (6.1)",
  notes="Current revision: MIL-DTL-38999N w/Amendment 2 (27 Jul 2026). Part numbers on this site were built to revision M; check them against revision N.",
  source="MIL-DTL-38999N w/Amendment 2 (27 Jul 2026), sections 1.1-1.3, table IV, 6.1 (ASSIST)"),
 dict(spec="MIL-DTL-5015", common_name="MS3100-MS3108, MS3400, MS3450 series (AN type)", supersedes="MIL-C-5015", superseded_by="SAE-AS50151 (cancelled 23 Dec 2009)",
  description="Circular threaded connectors with solder or removable crimp contacts (front and rear release), for electronic, electrical power and control circuits (1.1). Series I solder, II front-release crimp, III rear-release crimp, IV accessories (1.2.2).",
  connector_types="Receptacle styles: flange (box or wall), jam nut, cable connecting, solder mounting (1.2.3); plugs",
  contact_sizes="16, 12, 8, 4, 0 (table V)",
  shell_styles="Classes A, B, C, D, DJ, E, F, H, K, L, P, R, U, W (1.2.1)",
  environment="-55 C to 125 C, 175 C or 200 C depending on class (6.1)",
  typical_use="Military and commercial applications (6.1)",
  notes="MIL-DTL-5015 and its MS sheets were cancelled 23 Dec 2009 and replaced by SAE-AS50151 and SAE-AS3xxxx sheets (e.g. MS3100 by SAE-AS31001, MS3106 by SAE-AS31061). Old MS numbers still appear on drawings.",
  source="MIL-DTL-5015H w/Amendment 1 (12 Aug 2008), 1.1-1.2, table V, 6.1; Notice 1 cancellation (23 Dec 2009) (ASSIST)"),
 dict(spec="MIL-DTL-26482", common_name="MS3110-MS3116 (Series 1), MS3470-MS3476 (Series 2)", supersedes="MIL-C-26482", superseded_by=None,
  description="Environment resisting, quick disconnect, miniature circular connectors in two series, each with hermetic receptacles. The series intermate with power contacts but not with shielded contacts (1.1). Series 1: bayonet coupling, solder or front release crimp contacts. Series 2: bayonet coupling, rear release crimp contacts (1.1.2).",
  connector_types="Plugs and receptacles, including hermetic receptacles (1.1)",
  contact_sizes="20, 16, 12 (table X)",
  shell_styles="Classes by series in table I (e.g. series 1: E, P, H, J, F; series 2: A, L, W, K, T, V, AA, AB)",
  environment="Series 1: 125 C. Series 2: classes A and L 200 C; classes H, N, T, W, K, V, AA 175 C (1.1.2)",
  typical_use="Series 1 classes E, F, J, P: environment-resisting applications, -55 C to 125 C (6.1)",
  notes="Current revision: MIL-DTL-26482J w/Amendment 2 (5 Mar 2024). Part numbers on this site were built to revision H; check them against revision J. Earlier MIL-C-83723 Series I sheets were superseded by 26482 Series 2.",
  source="MIL-DTL-26482J w/Amendment 2 (5 Mar 2024), 1.1-1.2, table I, table X, 6.1 (ASSIST)"),
 dict(spec="MIL-DTL-83723", common_name="M83723 Series I, II, III", supersedes="MIL-C-83723", superseded_by=None,
  description="Environment resisting and hermetically sealed circular connectors with crimp or solder contacts (1.1). Series I bayonet (sheets cancelled, superseded by MIL-DTL-26482 Series 2); Series II threaded, intermateable with SAE-AS50151 (for new design use SAE-AS34501, -34511, -34521, -34561, -34591); Series III threaded and bayonet, intermateable with MIL-DTL-26500 (1.1.1).",
  connector_types="Plugs, receptacles and hermetic receptacles; see the slash sheets",
  contact_sizes="20, 16, 12 (table IIIA); Series II uses MIL-STD-1651 inserts, which include sizes 8, 4 and 0",
  shell_styles="Classes A, G, H, J, K, L, M, N, P, R, S, T, W (1.2); class F cancelled, superseded by R",
  environment="Classes G and R: 200 C service; class H: 150 C (6.1)",
  typical_use="Class S: firewall applications needing RFI protection (6.1)",
  notes="Often confused with D38999 Series III - check the prefix. Current revision: MIL-DTL-83723H w/Amendment 4 (26 Jan 2024).",
  source="MIL-DTL-83723H w/Amendment 4 (26 Jan 2024), 1.1-1.2, table IIIA, 6.1 (ASSIST)"),
 dict(spec="MIL-DTL-83513", common_name="Micro-D (M83513)", supersedes="MIL-C-83513", superseded_by=None,
  description="Polarized shell, microminiature, rectangular connectors (1.1).",
  connector_types="Class P all plastic; class M metal shell. Type I crimp contacts, type II solder contacts, both nonremovable (1.2)",
  contact_sizes="See the slash sheets",
  shell_styles="Slash sheets M83513/01 and up",
  environment="-55 C to +125 C, nonenvironmental; not for blind-mating rack and panel use (6.1)",
  typical_use="Airborne, ground support and shipboard electrical and electronic equipment (6.1). Electroless nickel is intended for space; cadmium is not for space (6.1.3)",
  notes="M83513 part numbers on this site come from the Airborn (Molex) cross-reference chart, not from the slash sheets.",
  source="MIL-DTL-83513H w/Amendment 2 (13 Sep 2023), 1.1-1.2, 6.1 (ASSIST)"),
 dict(spec="MIL-DTL-22992", common_name="MS17343-type (classes C, J, R), MS90555-MS90558 (class L)", supersedes="MIL-C-22992", superseded_by=None,
  description="Multi-contact, heavy duty, quick disconnect, waterproof plug and receptacle connectors and accessories for electronic and electrical power and control circuits (1.1).",
  connector_types="Plugs: cable connecting (without coupling ring), straight. Receptacles: wall mounting, box mounting, jam nut, jam nut (box), wall mounting with coupling ring (class L only) (1.2.1)",
  contact_sizes="16, 12, 8, 6, 4, 1/0, 2/0, 4/0 (table III)",
  shell_styles="Classes C, J, L, R",
  environment="-55 C to +125 C (1.1)",
  typical_use="Class C: external interconnection on vans, shelters, trailers, buildings and rough service, not primary power distribution. Class L: power connections from 40 to 200 amperes; conductive finish for AC, nonconductive for DC (6.1)",
  notes=None,
  source="MIL-DTL-22992H w/Amendment 4 (10 Apr 2024), 1.1-1.2, table III, 6.1 (ASSIST)"),
 dict(spec="MIL-DTL-24308", common_name="M24308 D-subminiature", supersedes="MIL-C-24308", superseded_by=None,
  description="Nonenvironmental, polarized shell, miniature rack and panel connectors with crimp (removable), solder, or insulation displacement contacts, rigid or float mounting (1.1).",
  connector_types="Terminations: crimp, solder, insulation displacement (IDC), printed wiring board (1.3.2)",
  contact_sizes="Type I standard density: size 20; type II high density: size 22D; type III: size 20 IDC (1.3.3)",
  shell_styles="Classes G general purpose, N nonmagnetic, H hermetic; M, D, K are space versions of N, G, H (1.3.1)",
  environment="-55 C to +125 C (1.1)",
  typical_use="General military use; class N where residual magnetism must be very low; class H where pressure must be contained (6.1)",
  notes=None,
  source="MIL-DTL-24308K w/Amendment 1 (5 Dec 2022), 1.1-1.3, 6.1 (ASSIST)"),
 dict(spec="AS95234", common_name="AS95234 reverse bayonet", supersedes=None, superseded_by=None,
  description="Reverse bayonet coupling circular connectors using MIL-STD-1651 (MIL-DTL-5015 type) insert arrangements.",
  connector_types="Sheets /1 to /13 on this site: in-line, box mount, wall mount, jam nut and thru-bulkhead receptacles; straight plugs, including a grounding-spring (EMI/RFI) plug",
  contact_sizes="16, 12, 8, 4, 0 (MIL-STD-1651 arrangements)",
  shell_styles="AS95234/1 to /13",
  environment=None, typical_use=None,
  notes="AS95234 is an SAE document and is not on ASSIST. The part numbers on this site are built from the Spacecraft catalog 802 part numbering and MIL-STD-1651B arrangements; confirm on the SAE sheet.",
  source="This site's AS95234 data (Spacecraft catalog 802 + MIL-STD-1651B w/Change 2); SAE document not on file"),
 dict(spec="MIL-W-22759", common_name="M22759 fluoropolymer-insulated wire", supersedes=None, superseded_by="SAE-AS22759 (cancelled 8 Dec 2004)",
  description="Wire, electrical, fluoropolymer-insulated, copper or copper alloy (title).",
  connector_types="N/A - wire specification",
  contact_sizes="N/A",
  shell_styles="Examples: /16 extruded ETFE, medium weight, tin-coated copper, 600 V, 150 C; /32 crosslinked modified ETFE, lightweight, tin-coated copper, 150 C, 600 V; /33 crosslinked modified ETFE, lightweight, silver-coated high-strength copper alloy, 200 C, 600 V; /34 crosslinked modified ETFE, normal weight, tin-coated copper, 150 C, 600 V",
  environment="Rated by slash sheet (see examples)",
  typical_use=None,
  notes="MIL-W-22759 and its slash sheets were cancelled 8 Dec 2004 and replaced by SAE-AS22759 with the same slash numbers (M22759/16 is now SAE-AS22759/16).",
  source="MIL-W-22759E Notice 1 group cancellation (8 Dec 2004); ASSIST titles of MIL-W-22759/16, /32, /33, /34"),
]
db = sqlite3.connect(os.path.join(here, "..", "Data", "connectors.db"))
cols = [c[1] for c in db.execute("pragma table_info(milspec_reference)")]
print("columns:", cols)
old = {r[0] for r in db.execute("select spec from milspec_reference")}
print("specs now:", sorted(old), "new:", sorted(x["spec"] for x in R))
if APPLY:
    if "source" not in cols: db.execute("alter table milspec_reference add column source text")
    db.execute("delete from milspec_reference")
    keys = ["spec","common_name","supersedes","superseded_by","description","connector_types","contact_sizes","shell_styles","environment","typical_use","notes","source"]
    db.executemany(f"insert into milspec_reference ({','.join(keys)}) values ({','.join('?'*len(keys))})", [tuple(r[k] for k in keys) for r in R])
    db.commit(); print("COMMITTED", len(R))
