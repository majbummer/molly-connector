"""MIL-STD-1560C: arrangements 25-46 and 25-47 are 2 x size 8 coax (M39029/59-366, /60-367) + 4 x 16 + 40 x 20 = 46.
Verified in the standard itself (figure 9, printed pages 159-161). Our JSON transcription had left the coax row out (44).
Also adds 25-46 back to the series I generator list (it was held out only because of this count)."""
import json, os
here = os.path.dirname(os.path.abspath(__file__))
p = os.path.join(here, "mil-std-1560c-inserts.json")
d = json.load(open(p))
for a in d["arrangements"]:
    if a["arrangement"] in ("25-46", "25-47") and a["total"] == 44:
        a["contacts"].insert(0, {"count": 2, "size": "8 coax"}); a["total"] = 46
        print("fixed", a["arrangement"])
json.dump(d, open(p, "w"), indent=1)
g = os.path.join(here, "gen_38999_s1.py")
s = open(g, encoding="utf-8").read()
if '"25-43", "25-61"]' in s:
    s = s.replace('"25-43", "25-61"]', '"25-43", "25-46", "25-61"]')
    s = s.replace("# 21-48 omitted: not a MIL-STD-1560 layout. 25-46 omitted: catalog shows 40 #20 + 4 #16 + 2 #8 coax (46),\n# our MIL-STD-1560C transcription has 44 - left out until checked against the standard.",
                  "# 21-48 omitted: not a MIL-STD-1560 layout. 25-46: 2 #8 coax + 4 #16 + 40 #20 = 46, checked in MIL-STD-1560C fig. 9.")
    open(g, "w", encoding="utf-8", newline="").write(s); print("series I list: 25-46 added")
