# Builds m85049_formats.json: part-number formats for the most common AS85049 sheets, hand-transcribed from the
# Glenair Mil-Spec Backshells catalog B-pages. Each entry: regex with named groups, code tables, size table.
import json, os
S3 = ["9","11","13","15","17","19","21","23","25"]
S3REF = dict(zip(S3, "ABCDEFGHJ"))
S3THR = dict(zip(S3, ["M12 x 1-6H","M15 x 1-6H","M18 x 1-6H","M22 x 1-6H","M25 x 1-6H","M28 x 1-6H","M31 x 1-6H","M34 x 1-6H","M37 x 1-6H"]))
S12 = ["8","10","12","14","16","18","20","22","24"]
S12THR = dict(zip(S12, ["7/16-28 UNEF","9/16-24 UNEF","11/16-24 UNEF","13/16-20 UNEF","15/16-20 UNEF","1 1/16-18 UNEF","1 3/16-18 UNEF","1 5/16-18 UNEF","1 7/16-18 UNEF"]))
CE = ["0.098-0.234 (2.5-5.9)","0.153-0.234 (3.9-5.9)","0.190-0.328 (4.8-8.3)","0.260-0.457 (6.6-11.6)","0.283-0.614 (7.2-15.6)",
      "0.325-0.634 (8.3-16.1)","0.343-0.698 (8.7-17.7)","0.381-0.823 (9.7-20.9)","0.418-0.853 (10.6-21.7)"]
F4 = {"A":"Aluminum, black anodize","N":"Aluminum, electroless nickel","S":"300 series stainless steel, passivated",
      "W":"Aluminum, cadmium olive drab over electroless nickel (500 hr salt spray per Glenair page)"}
F7 = {"A":"Aluminum, black anodize","N":"Aluminum, electroless nickel","W":"Aluminum, cadmium olive drab","X":"Aluminum, nickel fluorocarbon polymer",
      "Y":"Aluminum, pure dense electrodeposited aluminum","Z":"Aluminum, zinc-nickel","S":"300 series stainless steel, passivated"}
LOCK = {"S":"Self-locking (detented)","N":"Self-locking, non-detented","-":"Non-self-locking"}
def s3sizes(cable=True):
    return {s: dict(ref=f"Series III/IV shell {s} (code {S3REF[s]})", thread=S3THR[s], **({"cable": CE[i]} if cable else {})) for i,s in enumerate(S3)}
def s12sizes(cable=True, key_series2=True):
    return {s: dict(ref=f"Series II shell {s} / Series I shell {int(s)+1}", thread=S12THR[s], **({"cable": CE[i]} if cable else {})) for i,s in enumerate(S12)}
MSV = {"3":"8S, 10S","4":"10SL, 12S, 12","6":"14S, 14","8":"16S, 16","10":"18","12":"20, 22","16":"24, 28","20":"32","24":"36","28":"40","32":"44","40":"48"}
MSVT = {"3":"1/2-28 UNEF","4":"5/8-24 UNEF","6":"3/4-20 UNEF","8":"7/8-20 UNEF","10":"1-20 UNEF","12":"1 3/16-18 UNEF","16":"1 7/16-18 UNEF",
        "20":"1 3/4-18 UNS","24":"2-18 UNS","28":"2 1/4-16 UN","32":"2 1/2-16 UN","40":"3-16 UN"}
def msv(dashes, cable=None):
    return {d: dict(ref=f"MIL-DTL-5015 shell {MSV[d]}", thread=MSVT[d], **({"cable": cable[d]} if cable and d in cable else {})) for d in dashes}
CL18 = {"01":"0.062-0.125 (1.6-3.2)","02":"0.125-0.250 (3.2-6.4)","03":"0.250-0.375 (6.4-9.5)","04":"0.375-0.500 (9.5-12.7)","05":"0.500-0.625 (12.7-15.9)",
        "06":"0.625-0.750 (15.9-19.1)","07":"0.750-0.875 (19.1-22.2)","08":"0.875-1.000 (22.2-25.4)","09":"1.000-1.125 (25.4-28.6)","10":"1.125-1.250 (28.6-31.8)"}
CL21 = {"01":"0.062-0.125 (1.6-3.2)","02":"0.125-0.250 (3.2-6.4)","03":"0.250-0.375 (6.4-9.5)","04":"0.312-0.500 (7.9-12.7)","05":"0.437-0.625 (11.1-15.9)",
        "06":"0.562-0.750 (14.3-19.1)","07":"0.687-0.875 (17.4-22.2)","08":"0.812-1.000 (20.6-25.4)","09":"0.937-1.125 (23.8-28.6)","10":"1.062-1.250 (27.0-31.8)"}
CLR = dict(zip(S3, [("01","02"),("01","03"),("02","04"),("02","05"),("02","06"),("03","07"),("03","08"),("03","09"),("04","10")]))
LEN = {"":"Standard length 1.500 (38.1)","A":"Length 2.500 (63.5)","B":"Length 3.500 (88.9)","C":"Length 4.500 (114.3)"}
A_THR = {"3":".562-24 UNEF","8":".500-20 UNF","10":".625-24 UNEF","12":".750-20 UNEF","14":".875-20 UNEF","16":"1.000-20 UNEF","18":"1.062-18 UNEF",
         "20":"1.188-18 UNEF","22":"1.313-18 UNEF","24":"1.438-18 UNEF","28":"1.750-18 UNS","32":"2.000-18 UNS","36":"2.250-16 UN","40":"2.500-16 UN",
         "44":"2.750-16 UN","48":"3.000-16 UN","61":"1.500-18 UNEF"}
A_CAB = {"3":"0.125-0.204 (3.2-5.2)","8":"0.125-0.204 (3.2-5.2)","10":"0.187-0.286 (4.7-7.3)","12":"0.291-0.416 (7.4-10.6)","14":"0.351-0.476 (8.9-12.1)",
         "16":"0.501-0.625 (12.7-15.9)","18":"0.518-0.706 (13.2-17.9)","20":"0.581-0.831 (14.8-21.1)","22":"0.644-0.956 (16.4-24.3)","24":"0.706-1.081 (17.9-27.5)",
         "28":"0.750-1.187 (19.1-30.1)","32":"0.875-1.250 (22.2-31.8)","36":"0.938-1.375 (23.8-34.9)","40":"0.938-1.500 (23.8-38.1)","44":"1.188-1.750 (30.2-44.5)",
         "48":"1.312-1.875 (33.3-47.6)","61":"0.706-1.081 (17.9-27.5)"}
def asizes(note):
    return {d: dict(ref=f"Accessory thread size {d} ({note})", thread=A_THR[d], cable=A_CAB[d]) for d in A_THR}
SZ = "Shell size"; DASH = "Dash no. (shell size)"
F = []
QPLFIN = {"X":"X (meaning per the AS85049 slash sheet; on other AS85049 sheets X = nickel fluorocarbon polymer)","Y":"Y (on other AS85049 sheets Y = pure dense electrodeposited aluminum)","Z":"Z (on other AS85049 sheets Z = zinc-nickel)","":"No finish letter given - QPL-85049-35 lists X, Y or Z for this sheet"}
for n, pg, nd, angle in [(38,"B-62","AS85049/124","Straight"),(39,"B-63","AS85049/126","90°")]:
    F.append(dict(slash=n, page=pg, example=f"M85049/{n}S11W", new_design=nd,
        pattern=rf"^M85049/{n}(?<lock>[SN-])(?<size>9|11|13|15|17|19|21|23|25)(?<finish>[ANSW])$",
        fields=[["lock","Locking",LOCK],["size",SZ,None],["finish","Material / finish",F4]], sizes=s3sizes(), size_info="cable = cable entry min-max, in (mm)"))
for n, pg, angle in [(124,"B-134",""),(126,"B-136","")]:
    F.append(dict(slash=n, page=pg, example=f"M85049/{n}S09W",
        pattern=rf"^M85049/{n}(?<lock>[SN-])(?<size>09|11|13|15|17|19|21|23|25)(?<finish>[ANWXYZS])$",
        fields=[["lock","Locking",LOCK],["size",DASH,None],["finish","Material / finish",F7]],
        sizes={("0"+s if len(s)==1 else s): v for s, v in s3sizes(cable=False).items()}))
F.append(dict(slash=123, page="B-132", example="M85049/123S08W",
    pattern=r"^M85049/123(?<lock>[SN-])(?<size>08|10|12|14|16|18|20|22|24)(?<finish>[ANWXYZS])$",
    fields=[["lock","Locking",LOCK],["size",DASH,None],["finish","Material / finish",F7]],
    sizes={("0"+s if len(s)==1 else s): v for s, v in s12sizes(cable=False).items()}))
F.append(dict(slash=47, page="B-70", example="M85049/47SW10", new_design="AS85049/123",
    pattern=r"^M85049/47(?<lock>[SN]?)(?<finish>[NSW])(?<size>8|10|12|14|16|18|20|22|24)$",
    fields=[["lock","Locking",{"S":"Self-locking","N":"Self-locking, non-detented","":"Non-self-locking (no letter)"}],
            ["finish","Material / finish",{k:F4[k] for k in "NSW"}],["size",DASH,None]], sizes=s12sizes(),
    note="Finish comes BEFORE the dash number on this sheet. Supersedes MS27507."))
F.append(dict(slash=49, page="B-74", example="M85049/49-2S10W", new_design="AS85049/121",
    pattern=r"^M85049/49-2(?<lock>[SN-]?)(?<size>8|10|12|14|16|18|20|22|24)(?<finish>[ANSW])$",
    fields=[["lock","Locking",{"S":"Self-locking","N":"Self-locking, non-detented","-":"Non-self-locking","":"Non-self-locking"}],
            ["size",DASH,None],["finish","Material / finish",F4]], sizes=s12sizes(), note="Straight strain relief for MIL-DTL-38999 Series I & II and MIL-DTL-27599. Supersedes MS27506."))
F.append(dict(slash=18, page="B-38", example="M85049/1811N03A",
    pattern=r"^M85049/18-?0?(?<size>9|11|13|15|17|19|21|23|25)(?<finish>[NWXZ])(?<clamp>0[1-9]|10)(?<len>[ABC]?)$",
    fields=[["size",SZ,None],["finish","Finish",{"N":"Electroless nickel","W":"Cadmium olive drab over electroless nickel (1,000 hr)","X":"Aluminum, nickel fluorocarbon polymer","Z":"Aluminum, zinc-nickel, black"}],
            ["clamp","Clamp size (cable range, in (mm))",CL18],["len","Length",LEN]], sizes=s3sizes(cable=False), clamp_range={k: list(v) for k,v in CLR.items()}, note="Glenair shows shell 9 without a leading zero; 09 is accepted."))
F.append(dict(slash=21, page="B-42", example="M85049/2111A02",
    pattern=r"^M85049/21-?0?(?<size>9|11|13|15|17|19|21|23|25)(?<finish>[ANWXYZ])(?<clamp>0[1-9]|10)(?<len>[ABC]?)$",
    fields=[["size",SZ,None],["finish","Finish",{k:F7[k] for k in "ANWXYZ"}],["clamp","Clamp size (cable range, in (mm))",CL21],["len","Length",LEN]],
    sizes=s3sizes(cable=False), clamp_range={k: list(v) for k,v in CLR.items()}, note="Glenair shows shell 9 without a leading zero; 09 is accepted."))
F.append(dict(slash=20, page="B-41", example="M85049/20-11W",
    pattern=r"^M85049/20-?(?<size>9|11|13|15|17|19|21|23|25)(?<finish>[NWXZ])$",
    fields=[["size",SZ,None],["finish","Finish",{"N":"Electroless nickel","W":"Cadmium olive drab over electroless nickel (1,000 hr)","X":"Aluminum, nickel fluorocarbon polymer","Z":"Aluminum, zinc-nickel, black"}]],
    sizes={s: dict(v, crimp_ring=f"M85049/26-2-{int(s)-1}") for s, v in s3sizes(cable=False).items()}))
F.append(dict(slash=1, page="B-2", example="M85049/1-12B", superseded="MS3057-xxB",
    pattern=r"^M85049/1-(?<size>3|4|6|8|10|12|16|20|24|28|32|40)B(?<finish>[XYZ]?)$", fields=[["size",DASH,None],["finish","Finish",QPLFIN]], sizes=msv(list(MSV)),
    note="The finish letter (X, Y or Z) is from QPL-85049-35; the Glenair page shows the number without it."))
F.append(dict(slash=2, page="B-3", example="M85049/2-12C", superseded="MS3057-xxC",
    pattern=r"^M85049/2-(?<size>3|4|6|8|10|12|16|20|24|28|32)C(?<finish>[XYZ]?)$", fields=[["size",DASH,None],["finish","Finish",QPLFIN]], note="The finish letter (X, Y or Z) is from QPL-85049-35; the Glenair page shows the number without it.",
    sizes=msv([d for d in MSV if d!="40"], {"3":"max 0.219 (5.6)","4":"max 0.312 (7.9)","6":"max 0.438 (11.1)","8":"max 0.531 (13.5)","10":"max 0.625 (15.9)","12":"max 0.750 (19.1)",
        "16":"max 0.938 (23.8)","20":"max 1.250 (31.8)","24":"max 1.375 (34.9)","28":"max 1.625 (41.3)","32":"max 1.875 (47.6)"})))
F.append(dict(slash=41, page="B-64", example="M85049/41-3A", superseded="MS3057-xxA",
    pattern=r"^M85049/41-(?<size>3|4|6|8|10|12|16|20|24|28|32|40)A$", fields=[["size",DASH,None]],
    sizes=msv(list(MSV), {"3":"max 0.250 (6.4)","4":"max 0.312 (7.9)","6":"max 0.438 (11.1)","8":"max 0.562 (14.3)","10":"max 0.625 (15.9)","12":"max 0.750 (19.1)",
        "16":"max 0.938 (23.8)","20":"max 1.250 (31.8)","24":"max 1.375 (34.9)","28":"max 1.625 (41.3)","32":"max 1.875 (47.6)","40":"max 2.375 (60.3)"}),
    note="Finish is cadmium olive drab over electroless nickel (1,000 hr salt spray); there is no finish letter."))
F.append(dict(slash=42, page="B-65", example="M85049/42-10DW", superseded="MS3057-xxD + finish",
    pattern=r"^M85049/42-(?<size>4|6|8|10|12|16|20|24|28|32)D(?<finish>XS|YS|ZS|[NWXYZBS])$",
    fields=[["size",DASH,None],["finish","Material / finish",{"N":"Aluminum, electroless nickel","W":"Aluminum, 1,000 hr cadmium over electroless nickel","X":"Aluminum, nickel fluorocarbon polymer",
        "Y":"Aluminum, pure dense electrodeposited aluminum","Z":"Aluminum, zinc-nickel black","B":"Stainless steel, cadmium black","S":"Stainless steel, passivated",
        "XS":"Stainless steel, nickel fluorocarbon polymer","YS":"Stainless steel, pure dense electrodeposited aluminum","ZS":"Stainless steel, zinc-nickel black"}]],
    sizes=msv(["4","6","8","10","12","16","20","24","28","32"], {"4":"0.125-0.312 (3.2-7.9)","6":"0.250-0.437 (6.4-11.1)","8":"0.312-0.562 (7.9-14.3)","10":"0.350-0.625 (8.9-15.9)",
        "12":"0.500-0.750 (12.7-19.1)","16":"0.625-0.937 (15.9-23.8)","20":"0.875-1.250 (22.2-31.8)","24":"1.000-1.375 (25.4-34.9)","28":"1.250-1.625 (31.8-41.3)","32":"1.437-1.875 (36.5-47.6)"})))
F.append(dict(slash=43, page="B-66", example="M85049/43S10W", superseded="MS3415",
    pattern=r"^M85049/43(?<lock>[SN-])(?<size>3|8|10|12|14|16|18|20|22|24|28|32|36|40|44|48|61)(?<finish>[ANWXYZ])$",
    fields=[["lock","Locking",LOCK],["size",DASH,None],["finish","Finish",{k:F7[k] for k in "ANWXYZ"}]], sizes=asizes("AS50151 / 26482 Series 2 / 83723")))
F.append(dict(slash=52, page="B-77", example="M85049/52S10W", superseded="MS3417", new_design="AS85049/118",
    pattern=r"^M85049/52(?<lock>S|N|-1|-)(?<size>3|8|10|12|14|16|18|20|22|24|28|32|36|40|44|48|61)(?<finish>[ANSW])$",
    fields=[["lock","Locking",{"S":"Self-locking","N":"Self-locking, non-detented","-1":"Non-self-locking","-":"Non-self-locking"}],["size",DASH,None],
            ["finish","Material / finish",{"A":"Aluminum, black anodize","N":"Aluminum, electroless nickel","S":"Stainless steel, passivated","W":"Aluminum, 1,000 hr cadmium olive drab"}]],
    sizes=asizes("AS50151 / 26482 Series 2 / 83723"), note="Dash 28 and up and dash 61 are not available under M83723/15S."))

# 600-series replacements (/118 straight and /120 90° for the "A" interface, /121 straight for 38999 Series I/II), and the /128 band
A6 = [("03","9/16-24 UNEF","","","3",""),("08","1/2-20 UNF","8","8S","","8"),("10","5/8-24 UNEF","10","10S, 10SL","","10"),
      ("12","3/4-20 UNEF","12","12, 12S","7","12"),("14","7/8-20 UNEF","14","14, 14S","12","14"),("16","1-20 UNEF","16","16, 16S","19","16"),
      ("18","1 1/16-18 UNEF","18","18","27","18"),("20","1 3/16-18 UNEF","20","20","37","20"),("22","1 5/16-18 UNEF","22","22","","22"),
      ("24","1 7/16-18 UNEF","24","24","",""),("28","1 3/4-18 UNS","","28","",""),("32","2-18 UNS","","32","",""),("36","2 1/4-16 UN","","36","",""),
      ("40","2 1/2-16 UN","","40","",""),("44","2 3/4-16 UN","","44","",""),("48","3-16 UN","","48","",""),("61","1 1/2-18 UNEF","","","61","")]
def a6sizes():
    out = {}
    for d, thr, m83723, ms, as81703, m26482 in A6:
        refs = [x for x in [m83723 and f"MIL-DTL-83723 Series III {m83723}", ms and f"MIL-DTL-5015 MS3400 {ms}", as81703 and f"AS81703 Series III {as81703}", m26482 and f"MIL-DTL-26482 Series II {m26482}"] if x]
        out[d] = dict(ref="; ".join(refs), thread=thr)
    return out
A6NOTE = "Dash 10 thread is 5/8-24 UNEF as on the AS85049/120, /43 and /52 pages (the /118 page prints 5/8-20 UNEF, which is not a UNEF thread)."
for n, pg, kind in [(118, "B-126", "Straight"), (120, "B-128", "90°")]:
    F.append(dict(slash=n, page=pg, example=f"M85049/{n}S08W",
        pattern=rf"^M85049/{n}(?<lock>[SN-])(?<size>03|08|10|12|14|16|18|20|22|24|28|32|36|40|44|48|61)(?<finish>[ANSWXYZ])$",
        fields=[["lock","Locking",LOCK],["size",DASH,None],["finish","Material / finish",F7]], sizes=a6sizes(),
        note=f"{kind} strain relief; Glenair lists it as the new-design replacement for AS85049/{'52' if n == 118 else '51'}. " + A6NOTE))
F.append(dict(slash=121, page="B-130", example="M85049/121S08W",
    pattern=r"^M85049/121(?<lock>[SN-])(?<size>08|10|12|14|16|18|20|22|24)(?<finish>[ANWXYZS])$",
    fields=[["lock","Locking",LOCK],["size",DASH,None],["finish","Material / finish",F7]],
    sizes={("0"+s if len(s)==1 else s): v for s, v in s12sizes(cable=False).items()}, note="Straight strain relief; replacement for AS85049/49."))
F.append(dict(slash=128, page="B-139", example="M85049/128-3",
    pattern=r"^M85049/128-(?<size>[34])$",
    fields=[["size","Band type",None]],
    sizes={"3": dict(ref="Standard clamping band, flat", thread=""), "4": dict(ref="Standard clamping band, precoiled", thread="")},
    note="300 series stainless steel, passivated; 14.256 (362.1) long. Double-wrapped bands fit diameters up to about 1.8 in (45.7). Installed with the Glenair 600-058 hand banding tool."))

# Series I/II EMI and non-environmental backshells (/17, /29, /36) and Series III/IV non-environmental EMI (/19)
CLR12 = dict(zip(S12, [CLR[s] for s in S3]))
S12Z = {("0"+s if len(s)==1 else s): v for s, v in s12sizes(cable=False).items()}
FIN4 = {"N":"Electroless nickel","W":"Cadmium olive drab over electroless nickel (1,000 hr)","X":"Aluminum, nickel fluorocarbon polymer","Z":"Aluminum, zinc-nickel, black"}
LEN_RULES = [dict(when={"len": ["B"], "size": ["08","10","12"]}, msg="Length B is offered for shell 14-24 only."),
             dict(when={"len": ["C"], "size": ["08","10","12","14","16","18"]}, msg="Length C is offered for shell 20-24 only.")]
F.append(dict(slash=17, page="B-37", example="M85049/1710N03A", superseded="MIL-C-38999/5",
    pattern=r"^M85049/17-?(?<size>08|10|12|14|16|18|20|22|24)(?<finish>[NWXZ])(?<clamp>0[1-9]|10)(?<len>[ABC]?)$",
    fields=[["size",DASH,None],["finish","Finish",FIN4],["clamp","Clamp size (cable range, in (mm))",CL18],["len","Length",LEN]],
    sizes=S12Z, clamp_range={("0"+k if len(k)==1 else k): list(v) for k,v in CLR12.items()}, rules=LEN_RULES))
F.append(dict(slash=36, page="B-60", example="M85049/3610N03A", superseded="MIL-DTL-38999/7",
    pattern=r"^M85049/36-?(?<size>08|10|12|14|16|18|20|22|24)(?<finish>[NWXZ])(?<clamp>0[1-9]|10)(?<len>[ABC]?)$",
    fields=[["size",DASH,None],["finish","Finish",FIN4],["clamp","Clamp size (cable range, in (mm))",CL21],["len","Length",LEN]],
    sizes=S12Z, clamp_range={("0"+k if len(k)==1 else k): list(v) for k,v in CLR12.items()}, rules=LEN_RULES))
F.append(dict(slash=29, page="B-55", example="M85049/2910N03A", superseded="MIL-DTL-38999/6",
    pattern=r"^M85049/29-?(?<size>08|10|12|14|16|18|20|22|24)(?<finish>[ANWXYZ])(?<clamp>0[1-9]|10)(?<len>[ABC]?)$",
    fields=[["size",DASH,None],["finish","Finish",{k:F7[k] for k in "ANWXYZ"}],["clamp","Clamp size (cable range, in (mm))",CL21],
            ["len","Length",{"":"Standard length 1.00 (25.4)","A":"Length 2.00 (50.8)","B":"Length 3.00 (76.2)","C":"Length 4.00 (101.6)"}]],
    sizes=S12Z, clamp_range={("0"+k if len(k)==1 else k): list(v) for k,v in CLR12.items()},
    note="Lengths on /29 are 1, 2, 3 and 4 inches, not the 1.5-inch steps used on /17, /18, /21 and /36."))
F.append(dict(slash=19, page="B-39", example="M85049/1911W03A",
    pattern=r"^M85049/19-?0?(?<size>9|11|13|15|17|19|21|23|25)(?<finish>[NWXZ])(?<clamp>0[1-9]|10)(?<len>[ABC]?)$",
    fields=[["size",SZ,None],["finish","Finish",{"N":"Electroless nickel","W":"Cadmium olive drab","X":"Nickel fluorocarbon polymer","Z":"Zinc-nickel"}],
            ["clamp","Clamp size (cable range, in (mm))",CL21],["len","Length",LEN]],
    sizes=s3sizes(cable=False), clamp_range={k: list(v) for k,v in CLR.items()}))


# Shield-sock (pre-shield) shrink boot adapters: /109 straight + /111 90 deg (A interface), /112 + /114 (38999 I/II), /115 + /117 (38999 III/IV)
ENTRY_D = [".250",".312",".375",".438",".500",".562",".625",".688",".750",".812",".875",".938","1.000","1.125","1.250","1.375","1.500",
           "1.625","1.750","1.875","2.000","2.125","2.250","2.375","2.500"]
ENTRY_MM = ["6.4","7.9","9.5","11.1","12.7","14.3","15.9","17.5","19.1","20.6","22.2","23.8","25.4","28.6","31.8","34.9","38.1","41.3","44.5","47.6","50.8","54.0","57.2","60.3","63.5"]
ENTRY = {f"{i+1:02d}": f"Entry size {d} ({ENTRY_MM[i]}) +/- .020" for i, d in enumerate(ENTRY_D)}
BRAID_FIN = {"T":"Tin-plated copper braid","K":"Nickel-plated copper braid"}
SS_FIN = {"N":"Electroless nickel","W":"Cadmium olive drab over electroless nickel (1,000 hr salt spray)","X":"Nickel fluorocarbon polymer","Z":"Zinc-nickel"}
BRAID_LEN = {str(i): f"Braid length {i} in" for i in range(6, 19)}
DRAIN = {"":"No drain holes","D":"With drain holes"}
SS_LOCK = {"S":"Detented, self-locking","N":"Non-detented, self-locking","-":"Non-self-locking"}
def ssfields(size_label):
    return [["lock","Coupling nut",SS_LOCK],["size",size_label,None],["braidfin","Shield (braid) finish",BRAID_FIN],["finish","Adapter finish",SS_FIN],
            ["clamp","Entry size (Table II)",ENTRY],["braid","Braid length",BRAID_LEN],["drain","Drain holes",DRAIN]]
SS_TAIL = r"(?<braidfin>[TK])(?<finish>[NWXZ])(?<clamp>0[1-9]|1\d|2[0-5])-(?<braid>[6-9]|1[0-8])(?<drain>D?)$"
SS_A = {"03":("9/16-24 UNEF","AS81703 Series III 3"),"08":("1/2-20 UNF","MIL-DTL-26482 Series II / MIL-DTL-83723 Series III 8; MIL-DTL-5015 8S"),
        "10":("5/8-24 UNEF","26482 Series II / 83723 Series III 10; 5015 10S & 10SL"),"12":("3/4-20 UNEF","AS81703 7; 26482 Series II / 83723 Series III 12; 5015 12S & 12"),
        "14":("7/8-20 UNEF","AS81703 12; 26482 Series II / 83723 Series III 14; 5015 14S & 14"),"16":("1-20 UNEF","AS81703 19; 26482 Series II / 83723 Series III 16; 5015 16S & 16"),
        "18":("1 1/16-18 UNEF","AS81703 27; 26482 Series II / 83723 Series III 18; 5015 18"),"20":("1 3/16-18 UNEF","AS81703 37; 26482 Series II / 83723 Series III 20; 5015 20"),
        "22":("1 5/16-18 UNEF","26482 Series II / 83723 Series III 22; 5015 22"),"24":("1 7/16-18 UNEF","26482 Series II / 83723 Series III 24; 5015 24"),
        "28":("1 3/4-18 UNS","MIL-DTL-5015 28"),"32":("2-18 UNS","MIL-DTL-5015 32"),"36":("2 1/4-16 UN","MIL-DTL-5015 36"),"40":("2 1/2-16 UN","MIL-DTL-5015 40"),
        "44":("2 3/4-16 UN","MIL-DTL-5015 44"),"48":("3-16 UN","MIL-DTL-5015 48"),"61":("1 1/2-18 UNEF","AS81703 Series III 61")}
SS_A_RNG = {"03":("01","01"),"08":("01","01"),"10":("01","03"),"12":("01","05"),"14":("02","06"),"16":("04","08"),"18":("05","09"),"20":("07","11"),
            "22":("09","13"),"24":("11","14"),"28":("14","16"),"32":("16","17"),"36":("17","19"),"40":("19","21"),"44":("21","23"),"48":("23","25"),"61":("12","14")}
SS_12_RNG = dict(zip(["08","10","12","14","16","18","20","22","24"], [("01","01"),("01","03"),("01","05"),("03","07"),("05","09"),("06","10"),("08","12"),("09","13"),("10","14")]))
SS_3_RNG = dict(zip(["09","11","13","15","17","19","21","23","25"], SS_12_RNG.values()))
for n, pg, ang in [(109,"B-114","Straight"),(111,"B-116","90°")]:
    F.append(dict(slash=n, page=pg, example=f"M85049/{n}S10TW03-6D",
        pattern=rf"^M85049/{n}(?<lock>[SN-])(?<size>03|08|10|12|14|16|18|20|22|24|28|32|36|40|44|48|61)" + SS_TAIL,
        fields=ssfields(DASH), sizes={k: dict(ref=v[1], thread=v[0]) for k, v in SS_A.items()}, clamp_range={k: list(v) for k,v in SS_A_RNG.items()},
        note=f"{ang} shield-sock shrink boot adapter. Shrink boot (when required) per AS5258."))
for n, pg, ang in [(112,"B-118","Straight"),(114,"B-120","90°")]:
    F.append(dict(slash=n, page=pg, example=f"M85049/{n}S10TW03-6D",
        pattern=rf"^M85049/{n}(?<lock>[SN-])(?<size>08|10|12|14|16|18|20|22|24)" + SS_TAIL,
        fields=ssfields(DASH), sizes=S12Z, clamp_range={k: list(v) for k,v in SS_12_RNG.items()},
        note=f"{ang} shield-sock shrink boot adapter. Shrink boot (when required) per AS5258."))
S3Z = {("0"+s if len(s)==1 else s): v for s, v in s3sizes(cable=False).items()}
for n, pg, ang in [(115,"B-122","Straight"),(117,"B-124","90°")]:
    F.append(dict(slash=n, page=pg, example=f"M85049/{n}S11TW03-6D",
        pattern=rf"^M85049/{n}(?<lock>[SN-])(?<size>09|11|13|15|17|19|21|23|25)" + SS_TAIL,
        fields=ssfields(SZ), sizes=S3Z, clamp_range={k: list(v) for k,v in SS_3_RNG.items()},
        note=f"{ang} shield-sock shrink boot adapter. Shrink boot (when required) per AS5258."))


# Dash-number sheets for the "A" interface (/6-/11, /23-/25; formerly MS3189, MS3188, MS3437): each dash number = shell + cable range
DT = json.load(open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "m85049_dash_tables.json")))
DFIN = {"B":"Stainless steel, black cadmium","N":"Aluminum, electroless nickel","S":"Stainless steel, passivated",
        "W":"Aluminum, 1,000 hr cadmium olive drab over electroless nickel","X":"Aluminum, nickel fluorocarbon polymer","Z":"Aluminum, zinc-nickel, black",
        "XS":"Stainless steel, nickel fluorocarbon polymer","ZS":"Stainless steel, zinc-nickel, black"}
DSH = [(6,"B-19","MS3189A","45° EMI/RFI environmental"),(7,"B-21","MS3189B","45° environmental"),(8,"B-23","MS3188A","90° EMI/RFI environmental"),
       (9,"B-25","MS3188B","90° environmental"),(10,"B-27","MS3437A","Straight EMI/RFI environmental"),(11,"B-31","MS3437B","Straight environmental"),
       (23,"B-43","MS3189C","45° EMI/RFI non-environmental"),(24,"B-45","MS3188C","90° EMI/RFI non-environmental"),(25,"B-47","MS3437C","Straight EMI/RFI non-environmental")]
for n, pg, ms, kind in DSH:
    sizes = {}
    for dash, r in DT[str(n)].items():
        style = r["style"] or ("2" if r["star"] else "1")
        info = dict(ref=f"Shell {r['shell']}, style {style}",
                    cable=f"{r['cmin'][0]}-{r['cmax'][0]} ({r['cmin'][1]}-{r['cmax'][1]})", thread=A_THR.get(r["shell"], ""))
        if r["length"]: info["ref"] += f", length {r['length'][0]} ({r['length'][1]}) max"
        info["ref"] += f"; M85049/42 size {r['ref42']} strain relief (ref)"
        sizes[dash] = info
        alt = dash.lstrip("0") if dash.startswith("0") else (dash.zfill(2) if len(dash) == 1 else None)
        if alt and alt not in DT[str(n)]: sizes[alt] = info
    F.append(dict(slash=n, page=pg, example=f"M85049/{n}-21W", superseded=ms,
        pattern=rf"^M85049/{n}-(?<size>\d{{1,3}})(?<finish>XS|ZS|[BNSWXZ])$",
        fields=[["size","Dash no. (shell + cable range)",None],["finish","Material / finish",DFIN]], sizes=sizes,
        note=f"{kind} backshell (formerly {ms}). The dash number sets the shell size and cable range; the shell is the MIL-DTL-26482 Series 2 / 83723 Series III / AS50151 accessory size."))


# E nuts (/31 "A" interface, /27 38999 I/II) and Qwik-Ty tie-wrap strain reliefs (/15-/16, /53-/55, /56-/57, /63)
A_SIZES_E = {d: dict(ref=f"Accessory thread size {d}", thread=A_THR[d]) for d in A_THR}
A_SIZES_E["22"] = dict(ref="Accessory thread size 22", thread="1.313-18 UNEF")
F.append(dict(slash=31, page="B-57", example="M85049/31S22W", superseded="MS3416 / M83723/15N",
    pattern=r"^M85049/31(?<lock>[SN-])(?<size>3|8|10|12|14|16|18|20|22|24|28|32|36|40|44|48|61)(?<finish>[ANWXYZ])$",
    fields=[["lock","Locking",{"S":"Self-locking","N":"Self-locking, non-detented","-":"Non-self-locking"}],["size",DASH,None],["finish","Finish",{k:F7[k] for k in "ANWXYZ"}]],
    sizes=A_SIZES_E, rules=[dict(when={"lock": ["S","N"], "size": ["3","61"]}, msg="No self-locking dimensions are given for dash 3 and 61 (non-self-locking only).")],
    note="E nut (self-locking or non-self-locking). Supersedes MS3416 and M83723/15N."))
F.append(dict(slash=27, page="B-53", example="M85049/27N10W", superseded="M38999/1",
    pattern=r"^M85049/27(?<lock>[SN])(?<size>08|10|12|14|16|18|20|22|24)(?<finish>[NWXYZ])$",
    fields=[["lock","Locking",{"S":"Self-locking","N":"Self-locking, non-detented"}],["size",DASH,None],
            ["finish","Finish",{k:F7[k] for k in "NWXYZ"}]], sizes=S12Z, note="E nut for MIL-DTL-38999 Series I & II and MIL-DTL-27599. Supersedes M38999/1."))
QT_CAB3 = dict(zip(S3, ["0.264 (6.7)","0.392 (10.0)","0.506 (12.9)","0.631 (16.0)","0.756 (19.2)","0.845 (21.5)","0.970 (24.6)","1.095 (27.8)","1.220 (31.0)"]))
QT_CAB12 = dict(zip(S12, QT_CAB3.values()))
QT_LOCK = {"-":"Non-self-locking","N":"Non-detented, self-locking","G":"Self-locking with ground lug","H":"Non-detented with ground lug","S":"Self-locking without ground lug"}
FIN6 = {k:F7[k] for k in "ANWXYZ"}
for n, ang in [(15,"45°"),(16,"90°")]:
    F.append(dict(slash=n, page="B-36", example=f"M85049/{n}G11N",
        pattern=rf"^M85049/{n}(?<lock>[-NGHS])0?(?<size>9|11|13|15|17|19|21|23|25)(?<finish>[ANWXYZ])$",
        fields=[["lock","Configuration",QT_LOCK],["size",SZ,None],["finish","Finish",FIN6]],
        sizes={k: dict(ref=f"Series III/IV shell {k}", thread=S3THR[k], cable=f"max {QT_CAB3[k]}") for k in S3},
        note=f"{ang} Qwik-Ty strain relief (cable tie). Ground lug MS3367-1 on G and H configurations."))
for n, ang, locks in [(56,"Straight","[-]"),(57,"45°","[-NGHS]"),(63,"90°","[-NGHS]")]:
    rules = []
    if n == 57: rules = [dict(when={"lock": ["-"]}, msg="Glenair lists non-self-locking (dash) for /56 only, not /57 - but Amphenol's catalog prints M85049/57-18W. Check the slash sheet.", prefix="CHECK")]
    F.append(dict(slash=n, page="B-86" if n == 63 else "B-79", example=f"M85049/{n}{'-' if n == 56 else 'G'}16W",
        pattern=rf"^M85049/{n}(?<lock>[-NGHS])0?(?<size>8|10|12|14|16|18|20|22|24)(?<finish>[ANWXYZ])$",
        fields=[["lock","Configuration",QT_LOCK],["size",DASH,None],["finish","Finish",FIN6]],
        sizes={k: dict(ref=f"Series II shell {k} / Series I shell {int(k)+1}", thread=S12THR[k], cable=f"max {QT_CAB12[k]}") for k in S12},
        rules=rules + ([] if n != 56 else [dict(when={"lock": ["N","G","H","S"]}, msg="/56 is non-self-locking only (dash).")]),
        note=f"{ang} Qwik-Ty strain relief (cable tie) for MIL-DTL-38999 Series I & II."))
QT_A_CAB = {"03":"0.260 (6.6)","08":"0.260 (6.6)","10":"0.365 (9.3)","12":"0.501 (12.7)","14":"0.575 (14.6)","16":"0.700 (17.8)","18":"0.779 (19.8)",
            "20":"0.904 (23.0)","22":"1.029 (26.1)","24":"1.144 (29.1)","28":"1.379 (35.0)"}
QT_A_THR = {"03":".562-24 UNEF","08":".500-20 UNF","10":".625-24 UNEF","12":".750-20 UNEF","14":".875-20 UNEF","16":"1.000-20 UNEF","18":"1.062-18 UNEF",
            "20":"1.188-18 UNEF","22":"1.313-18 UNEF","24":"1.438-18 UNEF","28":"1.750-18 UNS"}
QT_A_LOCK = {"-":"Non-self-locking","G":"Non-self-locking with ground lug","S":"Detented, self-locking","T":"Detented, self-locking with ground lug",
             "N":"Non-detented, self-locking","H":"Non-detented, self-locking with ground lug"}
for n, ang in [(53,"Straight"),(54,"45°"),(55,"90°")]:
    F.append(dict(slash=n, page="B-78", example=f"M85049/{n}{'G' if n == 55 else '-'}22N",
        pattern=rf"^M85049/{n}(?<lock>[-GSTNH])(?<size>03|08|10|12|14|16|18|20|22|24|28)(?<finish>[ANWXYZ])$",
        fields=[["lock","Configuration",QT_A_LOCK],["size",DASH,None],["finish","Finish",FIN6]],
        sizes={k: dict(ref=f"Accessory thread size {k}", thread=QT_A_THR[k], cable=f"max {QT_A_CAB[k]}") for k in QT_A_THR},
        rules=[] if n == 55 else [dict(when={"lock": ["G","S","T","N","H"]}, msg="Configurations G, S, T, H and N are only available on AS85049/55.")],
        note=f"{ang} Qwik-Ty strain relief (cable tie). On this sheet G means NON-self-locking with ground lug (on /15, /16, /57 and /63 G is self-locking with ground lug)."))


# Banding backshells (/82-/84 "A" interface, /85-/87 38999 I/II) and /62 shrink boot adapter
BAND_FIN = {"N":"Electroless nickel","P":"Cadmium olive drab over electroless nickel, with polysulfide sealant strips","W":"1,000 hr cadmium olive drab over electroless nickel",
            "X":"Aluminum, nickel fluorocarbon polymer","YP":"Aluminum, pure dense electrodeposited aluminum, with polysulfide sealant strips",
            "Z":"Aluminum, zinc-nickel, black","ZP":"Aluminum, zinc-nickel, with polysulfide sealant strips"}
BAND_LOCK = {"-":"Detented","N":"Non-detented"}
BAND_ENT = {"02":"Entry size 02 (smaller cable entry - see the size line)","03":"Entry size 03 (larger cable entry - see the size line)"}
E2 = {"12":".312 (7.9)","14":".438 (11.1)","16":".500 (12.7)","18":".625 (15.9)","20":".625 (15.9)","22":".688 (17.5)","24":".750 (19.1)","28":".875 (22.2)","61":".750 (19.05)"}
E3 = {"08":".250 (6.4)","10":".312 (7.9)","12":".438 (11.1)","14":".562 (14.3)","16":".625 (15.9)","18":".750 (19.1)","20":".812 (20.6)","22":".938 (23.8)","24":"1.000 (25.4)","28":"1.125 (28.6)","61":"1.000 (25.40)"}
def band_cable(k):
    return f"max {E2[k]} with entry 02, max {E3[k]} with entry 03" if k in E2 and k in E3 else (f"max {E3[k]} with entry 03 (entry 02 N/A)" if k in E3 else "not listed on the Glenair page")
for n, ang in [(82,"Straight"),(83,"45°"),(84,"90°")]:
    F.append(dict(slash=n, page="B-97", example=f"M85049/{n}N16P02",
        pattern=rf"^M85049/{n}(?<lock>[-N])(?<size>08|10|12|14|16|18|20|22|24|28|61)(?<finish>YP|ZP|[NPWXZ])(?<clamp>0[23])$",
        fields=[["lock","Coupling",BAND_LOCK],["size",DASH,None],["finish","Finish",BAND_FIN],["clamp","Entry size",BAND_ENT]],
        sizes={k: dict(ref=f"Accessory thread size {k}", thread=QT_A_THR.get(k, "1.500-18 UNEF"), cable=band_cable(k)) for k in ["08","10","12","14","16","18","20","22","24","28","61"]},
        rules=[dict(when={"size": ["08","10"], "clamp": ["02"]}, msg="Entry size 02 is N/A for shell 08 and 10.")] +
              ([] if n == 82 else [dict(when={"size": ["61"]}, msg="Shell size 61 is available in the /82 straight configuration only.")]),
        note=f"{ang} banding backshell (shield termination band, see AS85049/128)."))
for n, ang in [(85,"Straight"),(86,"45°"),(87,"90°")]:
    F.append(dict(slash=n, page="B-99", example=f"M85049/{n}N16P02",
        pattern=rf"^M85049/{n}(?<lock>[-N])(?<size>08|10|12|14|16|18|20|22|24)(?<finish>YP|ZP|[NPWXZ])(?<clamp>0[23])$",
        fields=[["lock","Coupling",BAND_LOCK],["size",DASH,None],["finish","Finish",BAND_FIN],["clamp","Entry size",BAND_ENT]],
        sizes={k: dict(ref=f"Series II shell {k} / Series I shell {int(k)+1}", thread=S12THR[k.lstrip('0')], cable=(band_cable(k) if k in E2 else "not listed on the Glenair page for this shell")) for k in ["08","10","12","14","16","18","20","22","24"]},
        note=f"{ang} banding backshell for MIL-DTL-38999 Series I & II (shield termination band, see AS85049/128)."))
F.append(dict(slash=62, page="B-85", example="M85049/62-10WD", superseded="M38999/2",
    pattern=r"^M85049/62-0?(?<size>8|10|12|14|16|18|20|22|24)(?<finish>[AWXYZ])(?<drain>D?)$",
    fields=[["size",DASH,None],["finish","Finish",{k:F7[k] for k in "AWXYZ"}],["drain","Drain hole",{"":"No drain hole","D":"Drain hole"}]],
    sizes={k: dict(ref=f"Series II shell {k} / Series I shell {int(k)+1}", thread=S12THR[k]) for k in S12},
    note="Straight shrink boot adapter for MIL-DTL-38999 Series I & II. Supersedes M38999/2."))

# Size / option combinations the Glenair pages say are not offered
RULES = {43: [dict(when={"lock": ["S","N"], "size": ["3","61"]}, msg="Dash 3 and 61 are non-self-locking only.")],
         52: [dict(when={"lock": ["S","N"], "size": ["3","61"]}, msg="Dash 3 and 61 are not available self-locking.")]}
for f in F:
    if f["slash"] in RULES: f["rules"] = RULES[f["slash"]]

json.dump(F, open("m85049_formats.json","w"), indent=1, ensure_ascii=False)
print(len(F), [f["slash"] for f in F])

import sqlite3, os, sys
if len(sys.argv) > 1:
    db = sqlite3.connect(sys.argv[1])
    db.execute("drop table if exists m85049_formats")
    db.execute("create table m85049_formats (slash integer primary key, spec_json text, source text)")
    for f in F:
        db.execute("insert into m85049_formats values (?,?,?)", (f["slash"], json.dumps(f, ensure_ascii=False),
                   f"Glenair Mil-Spec Backshells catalog, AS85049/{f['slash']} page {f['page']}"))
    db.commit(); print("m85049_formats:", len(F))
