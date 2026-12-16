"""Shell-style level equivalents ("same connector type from other makers"), transcribed from the
Cross-Reference & Compatibility table on each connector datasheet in the Milnec catalogs (Military & Defense /
Aerospace editions, downloaded 2026-12-15). Only the "Equivalents" column is used (mates come from the MIL specs).
This is a TYPE match (shell style), not a full part number match.

Typos in Milnec's tables are kept out and listed in NOTES instead (checked against the makers' own catalogs):
  - DL04 Amphenol printed "LTJPQ00" -> Amphenol's own number is LJTPQ00 (used here).
  - TX00 Amphenol printed "TV00, TVPS00"; the Amphenol Aerospace catalog pairs D38999/20 with TVP00 / TVPS00
    (TV00 is not listed for /20) -> TVP00, TVPS00 used.
  - TX07 Amphenol printed "TV07, TVPS07"; the Amphenol catalog pairs D38999/24 with TV07 / TVS07 -> TV07, TVS07 used.
Creates / refreshes table series_equivalents. Re-runnable."""
import sqlite3, os
here = os.path.dirname(os.path.abspath(__file__))
SRC = "Milnec catalog, {cat} - {ser} datasheet, Cross-Reference & Compatibility table"
# (mil prefix(es), family label, milnec series, catalog, {maker: [series...]})
T = [
 # MIL-DTL-38999 Series I (Milnec DL, 38999 Series I catalog)
 (["MS27467"], "MIL-DTL-38999 Series I", "DL06", "38999 Series I", {"Aero / Conesys": ["AE167"], "Amphenol": ["LJT06", "LJTS06"], "TE DEUTSCH": ["DJT6"], "ITT Cannon": ["KJL6"], "Souriau": ["8LT5"]}),
 (["MS27466"], "MIL-DTL-38999 Series I", "DL00", "38999 Series I", {"Aero / Conesys": ["AE166"], "Amphenol": ["LJT00"], "TE DEUTSCH": ["DJT0"], "ITT Cannon": ["KJL0"], "Souriau": ["8LT0"]}),
 (["MS27656"], "MIL-DTL-38999 Series I", "DL04", "38999 Series I", {"Aero / Conesys": ["AE156"], "Amphenol": ["LJTPQ00"], "ITT Cannon": ["KJL3"]}),
 (["MS27496"], "MIL-DTL-38999 Series I", "DL02", "38999 Series I", {"Aero / Conesys": ["AE196"], "Amphenol": ["LJT02"], "Souriau": ["8LT2"]}),
 (["MS27505"], "MIL-DTL-38999 Series I", "DL03", "38999 Series I", {"Aero / Conesys": ["AE105"], "Amphenol": ["LJTP02"], "ITT Cannon": ["KJL5"]}),
 (["MS27468"], "MIL-DTL-38999 Series I", "DL07", "38999 Series I", {"Aero / Conesys": ["AE168"], "Amphenol": ["LJT07"], "TE DEUTSCH": ["DJT4"], "ITT Cannon": ["KJL7"], "Souriau": ["8LT7"]}),
 # Series II (Milnec DS)
 (["MS27473", "MS27484"], "MIL-DTL-38999 Series II", "DS06", "38999 Series 2", {"Aero / Conesys": ["AE273", "AE284"], "Amphenol": ["JT06", "JTG06"], "ITT Cannon": ["KJ6", "KJG6"], "Souriau": ["8T6"]}),
 (["MS27472"], "MIL-DTL-38999 Series II", "DS00", "38999 Series 2", {"Aero / Conesys": ["AE272"], "Amphenol": ["JT00"], "ITT Cannon": ["KJ0"]}),
 (["MS27497"], "MIL-DTL-38999 Series II", "DS04", "38999 Series 2", {"Aero / Conesys": ["AE297"], "Amphenol": ["JTPQ00"], "ITT Cannon": ["KJ3"], "Souriau": ["8T3"]}),
 (["MS27499", "MS27513"], "MIL-DTL-38999 Series II", "DS02", "38999 Series 2", {"Aero / Conesys": ["AE299"], "Amphenol": ["JT02"], "ITT Cannon": ["KJ2"], "Souriau": ["8T2"]}),
 (["MS27508"], "MIL-DTL-38999 Series II", "DS03", "38999 Series 2", {"Aero / Conesys": ["AE208"], "Amphenol": ["JTP02"], "ITT Cannon": ["KJ5"]}),
 (["MS27474"], "MIL-DTL-38999 Series II", "DS07", "38999 Series 2", {"Aero / Conesys": ["AE274"], "Amphenol": ["JT07"], "ITT Cannon": ["KJ7"], "Souriau": ["8T7"]}),
 # Series III (Milnec TX, D38999 catalog)
 (["D38999/26"], "MIL-DTL-38999 Series III", "TX06", "D38999", {"Aero / Conesys": ["AE326"], "Amphenol": ["TV06", "TVS06"], "TE DEUTSCH": ["DTS26"], "ITT Cannon": ["KJA6"], "Souriau": ["8D5", "8DS06G"]}),
 (["D38999/20"], "MIL-DTL-38999 Series III", "TX00", "D38999", {"Aero / Conesys": ["AE320"], "Amphenol": ["TVP00", "TVPS00"], "TE DEUTSCH": ["DTS20"], "ITT Cannon": ["KJA0"], "Souriau": ["8D0"]}),
 (["D38999/24"], "MIL-DTL-38999 Series III", "TX07", "D38999", {"Aero / Conesys": ["AE324"], "Amphenol": ["TV07", "TVS07"], "TE DEUTSCH": ["DTS24"], "ITT Cannon": ["KJA7"], "Souriau": ["8D7"]}),
 # MIL-DTL-26482 Series 1 (Milnec HM) and Series 1 crimp (HR)
 (["MS3116"], "MIL-DTL-26482 Series 1", "HM06", "MIL-26482 Series 1", {"Amphenol": ["PT06"], "Array": ["PW06"], "ITT Cannon": ["KPT06"], "Souriau": ["85106"]}),
 (["MS3110"], "MIL-DTL-26482 Series 1", "HM00", "MIL-26482 Series 1", {"Amphenol": ["PT00"], "Array": ["PW00"], "ITT Cannon": ["KPT00"], "Souriau": ["85100"]}),
 (["MS3111"], "MIL-DTL-26482 Series 1", "HM01", "MIL-26482 Series 1", {"Amphenol": ["PT01"], "Array": ["PW01"], "ITT Cannon": ["KPT01"], "Souriau": ["85101"]}),
 (["MS3112"], "MIL-DTL-26482 Series 1", "HM02", "MIL-26482 Series 1", {"Amphenol": ["PT02"], "Array": ["PW02"], "ITT Cannon": ["KPT02"], "Souriau": ["85102"]}),
 (["MS3114"], "MIL-DTL-26482 Series 1", "HM07", "MIL-26482 Series 1", {"Amphenol": ["PT07"], "Array": ["PW07"], "ITT Cannon": ["KPT07"], "Souriau": ["85107"]}),
 (["MS3126"], "MIL-DTL-26482 Series 1 (crimp)", "HR06", "MIL-26482 Series 1 Crimp", {"Amphenol": ["PT06SE"], "Array": ["PWF06"], "ITT Cannon": ["KPSE06"], "Souriau": ["85106"]}),
 (["MS3120"], "MIL-DTL-26482 Series 1 (crimp)", "HR00", "MIL-26482 Series 1 Crimp", {"Amphenol": ["PT00SE"], "Array": ["PWF00"], "ITT Cannon": ["KPSE00"], "Souriau": ["85100"]}),
 (["MS3121"], "MIL-DTL-26482 Series 1 (crimp)", "HR01", "MIL-26482 Series 1 Crimp", {"Amphenol": ["PT01SE"], "Array": ["PWF01"], "ITT Cannon": ["KPSE01"], "Souriau": ["85101"]}),
 (["MS3122"], "MIL-DTL-26482 Series 1 (crimp)", "HR02", "MIL-26482 Series 1 Crimp", {"Amphenol": ["PT02SE"], "Array": ["PWF02"], "ITT Cannon": ["KPSE02"], "Souriau": ["85102"]}),
 (["MS3124"], "MIL-DTL-26482 Series 1 (crimp)", "HR07", "MIL-26482 Series 1 Crimp", {"Amphenol": ["PT07SE"], "Array": ["PWF07"], "ITT Cannon": ["KPSE07"], "Souriau": ["85107"]}),
 # MIL-DTL-26482 Series 2 (Milnec BM)
 (["MS3475", "MS3476"], "MIL-DTL-26482 Series 2", "BM06", "MIL-26482 Series 2", {"Aero / Conesys": ["AE775", "AE776"], "Amphenol / Matrix": ["MB16", "MB18"], "TE DEUTSCH": ["AFD56", "AFD57"], "Souriau": ["8526-5", "8526-6"]}),
 (["MS3470"], "MIL-DTL-26482 Series 2", "BM00", "MIL-26482 Series 2", {"Aero / Conesys": ["AE770"], "Amphenol / Matrix": ["MB10"], "TE DEUTSCH": ["AFD50"], "Souriau": ["8526-0"]}),
 (["MS3471"], "MIL-DTL-26482 Series 2", "BM01", "MIL-26482 Series 2", {"Aero / Conesys": ["AE771"], "Amphenol / Matrix": ["MB13"], "TE DEUTSCH": ["AFD51"]}),
 (["MS3474"], "MIL-DTL-26482 Series 2", "BM07", "MIL-26482 Series 2", {"Aero / Conesys": ["AE774"], "Amphenol / Matrix": ["MB14"], "TE DEUTSCH": ["AFD54"], "Souriau": ["8526-7"]}),
 # MIL-DTL-83723 Series III (Milnec EV)
 (["M83723/75", "M83723/76", "M83723/77", "M83723/78"], "MIL-DTL-83723 Series III", "EVB6", "M83723", {"Aero / Conesys": ["AE83375", "AE83376", "AE83377", "AE83378"], "Amphenol / Matrix": ["MB36", "MB38"], "TE DEUTSCH": ["DL66"]}),
 (["M83723/71", "M83723/72"], "MIL-DTL-83723 Series III", "EVB0", "M83723", {"Aero / Conesys": ["AE83371", "AE83372"], "Amphenol / Matrix": ["MB30"], "TE DEUTSCH": ["DL60"]}),
 (["M83723/73", "M83723/74"], "MIL-DTL-83723 Series III", "EVB7", "M83723", {"Aero / Conesys": ["AE83373", "AE83374"], "Amphenol / Matrix": ["MB34"], "TE DEUTSCH": ["DL64"]}),
 (["M83723/86", "M83723/87", "M83723/91", "M83723/92"], "MIL-DTL-83723 Series III", "EVT6", "M83723", {"Aero / Conesys": ["AE83386", "AE83387", "AE83391", "AE83392"], "Amphenol / Matrix": ["MT36", "MT38"], "TE DEUTSCH": ["DBA36"]}),
 (["M83723/82", "M83723/83"], "MIL-DTL-83723 Series III", "EVT0", "M83723", {"Aero / Conesys": ["AE83382", "AE83383"], "Amphenol / Matrix": ["MT30"], "TE DEUTSCH": ["DBA30"]}),
 (["M83723/84", "M83723/85"], "MIL-DTL-83723 Series III", "EVT7", "M83723", {"Aero / Conesys": ["AE83384", "AE83385"], "Amphenol / Matrix": ["MT34"], "TE DEUTSCH": ["DBA34"]}),
 (["M83723/95", "M83723/96"], "MIL-DTL-83723 Series III", "EVT9", "M83723", {"Aero / Conesys": ["AE83395", "AE83396", "AE83397", "AE83398"], "Amphenol / Matrix": ["MT37"]}),
 # MIL-DTL-22992 Class L (Milnec LM)
 (["MS90555"], "MIL-DTL-22992 Class L", "LM00", "MIL-22992", {"Cooper Interconnect": ["GCL55"], "Robert Technologies": ["RT90555"], "UEC": ["UEC90555"]}),
 (["MS90556"], "MIL-DTL-22992 Class L", "LM06", "MIL-22992", {"Cooper Interconnect": ["GCL56"], "Robert Technologies": ["RT90556"], "UEC": ["UEC90556"]}),
 (["MS90557"], "MIL-DTL-22992 Class L", "LM01", "MIL-22992", {"Cooper Interconnect": ["GCL57"], "Robert Technologies": ["RT90557"], "UEC": ["UEC90557"]}),
 (["MS90558"], "MIL-DTL-22992 Class L", "LM09", "MIL-22992", {"Cooper Interconnect": ["GCL58"], "Robert Technologies": ["RT90558"], "UEC": ["UEC90558"]}),
 # MIL-DTL-5015 crimp (Milnec TF)
 (["MS3400"], "MIL-DTL-5015 (crimp)", "TF00", "MIL-DTL-5015 Crimp", {}),
 (["MS3401"], "MIL-DTL-5015 (crimp)", "TF01", "MIL-DTL-5015 Crimp", {}),
 (["MS3402"], "MIL-DTL-5015 (crimp)", "TF02", "MIL-DTL-5015 Crimp", {}),
 (["MS3404"], "MIL-DTL-5015 (crimp)", "TF07", "MIL-DTL-5015 Crimp", {}),
 (["MS3406"], "MIL-DTL-5015 (crimp)", "TF06", "MIL-DTL-5015 Crimp", {}),
 (["MS3409"], "MIL-DTL-5015 (crimp)", "TF09", "MIL-DTL-5015 Crimp", {}),
 (["MS3408"], "MIL-DTL-5015 (crimp)", "TF08", "MIL-DTL-5015 Crimp", {}),
 # MIL-DTL-5015 solder (Milnec PM, MIL-C-5015 catalog)
 (["MS3100"], "MIL-DTL-5015 (solder)", "PM00", "MIL-C-5015", {"Amphenol": ["97-3100"], "Array": ["AC3100"]}),
 (["MS3101"], "MIL-DTL-5015 (solder)", "PM01", "MIL-C-5015", {"Amphenol": ["97-3101"], "Array": ["AC3101"]}),
 (["MS3102"], "MIL-DTL-5015 (solder)", "PM02", "MIL-C-5015", {"Amphenol": ["97-3102"], "Array": ["AC3102"]}),
 (["MS3106"], "MIL-DTL-5015 (solder)", "PM06", "MIL-C-5015", {"Amphenol": ["97-3106"], "Array": ["AC3106"]}),
 (["MS3108"], "MIL-DTL-5015 (solder)", "PM08", "MIL-C-5015", {"Amphenol": ["97-3108"], "Array": ["AC3108"]}),
 # MIL-DTL-5015 crimp, rear release (Milnec TM, MIL-DTL-5015 catalog)
 (["MS3450"], "MIL-DTL-5015 (crimp, MS3450 family)", "TM00", "MIL-DTL-5015", {"Amphenol / Matrix": ["9440"], "J-Tech / Conesys": ["DC60", "DC61"], "ITT Cannon": ["CV3450"]}),
 (["MS3451"], "MIL-DTL-5015 (crimp, MS3450 family)", "TM01", "MIL-DTL-5015", {"Amphenol / Matrix": ["9441"], "ITT Cannon": ["CV3451"]}),
 (["MS3452"], "MIL-DTL-5015 (crimp, MS3450 family)", "TM02", "MIL-DTL-5015", {"Amphenol / Matrix": ["9442"], "ITT Cannon": ["CV3452"]}),
 (["MS3456"], "MIL-DTL-5015 (crimp, MS3450 family)", "TM06", "MIL-DTL-5015", {"Amphenol / Matrix": ["9446"], "J-Tech / Conesys": ["DC62", "DC63"], "ITT Cannon": ["CV3456"]}),
 (["MS3454"], "MIL-DTL-5015 (crimp, MS3450 family)", "TM07", "MIL-DTL-5015", {"Amphenol / Matrix": ["9444"], "ITT Cannon": ["CV3454"]}),
]
db = sqlite3.connect(os.path.join(here, "..", "Data", "connectors.db"))
db.execute("""create table if not exists series_equivalents (mil_prefix text not null, family text, maker text not null,
              maker_series text not null, source text)""")
db.execute("delete from series_equivalents")
n = 0
for prefixes, fam, ser, cat, makers in T:
    src = SRC.format(cat=cat, ser=ser)
    for p in prefixes:
        db.execute("insert into series_equivalents values (?,?,?,?,?)", (p, fam, "Milnec", ser, src)); n += 1
        for mk, sers in makers.items():
            for s in sers:
                db.execute("insert into series_equivalents values (?,?,?,?,?)", (p, fam, mk, s, src)); n += 1
db.commit()
print("series_equivalents rows:", n)
