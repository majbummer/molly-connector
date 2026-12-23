import urllib.request, json, sys
B="http://localhost:5099"
for pn in sys.argv[1:]:
    try:
        d=json.load(urllib.request.urlopen(B+"/api/decode/"+pn))
        print(pn, "|", d.get("family") or d.get("Family"), "|", (d.get("warning") or d.get("Warning") or "")[:220])
        for f in (d.get("fields") or d.get("Fields") or [])[:9]: print("    ", f)
    except Exception as e: print(pn, "ERR", e)
r=json.load(urllib.request.urlopen(B+"/api/search?q=MS3406DJ18A11PY")); print("search hits", len(r) if isinstance(r,list) else r)
