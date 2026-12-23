import urllib.request, json, sys
for pn in sys.argv[1:]:
    d=json.load(urllib.request.urlopen("http://localhost:5099/api/connector/"+pn.replace('/','%2F')))
    o=d.get('contactOptions') or []
    print(pn, '|', d.get('contactFamily'), '|', [(x['contactPartNumber'], x['contactSize'], x['wireGaugeRange'], x['crimperTool'], x['positioner']) for x in o])
