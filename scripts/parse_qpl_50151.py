import re,json
pages=open('qpl50151_29.txt').read().split('\f')
TR=re.compile(r'\d{8}\.[A-Z]{2}/\d{1,2}-\d{1,2}-\d{2,4}')
INS=re.compile(r'^(\d{1,2}[A-Z]{0,2}-\d+[A-Z]?|-\d+[A-Z]?)(\**)$')
blocks=[]; cur=None; mat=None; MISMATCH=[]
KNOWN=['Aero-Electric','Amphenol Aerospace','Amphenol Interconnect','Corsair','ElecSys','Eaton','Glenair','ITT Cannon','J-Tech','Spacecraft Component']
def new_matrix():
    global mat
    mat=dict(sheets=[],classes=[],inserts=[],last_shell=None,cls_x=None,ins_x=None); cur['matrices'].append(mat)
for pno,p in enumerate(pages,1):
    L=p.split('\n')
    hdr=[i for i,l in enumerate(L) if 'STANDARDS BODIES' in l]
    if not hdr or pno<7: continue
    h=hdr[0]; mcol=L[h].find('MANUFACTURER'); ncol=L[h-1].find('NAME AND')
    if mcol<0 or ncol<0: continue
    firstline=True
    for l in L[h+2:]:
        if not l.strip() or re.match(r'^\s*\d+\s*$',l): continue
        if 'SAE-AS50151 SERIES' in l or '(continued)' in l.strip()[:15] and len(l.strip())<15: continue
        if re.search(r'EXAMPLE|Reference|XX|:|Per latest|Leave blank|Omit for|qualified for all|Contact Style|Alternate Insert', l): continue
        l=re.sub(r'(?<=\s)(\d{1,2}[A-Z]{0,2}) -(\d)', lambda m: m.group(1)+'-'+m.group(2)+' ', l) if re.search(r'\s\d{1,2}[A-Z]{0,2} -\d', l[:mcol]) else l
        left=l[:mcol]; right=l[ncol-2:] if len(l)>ncol-2 else ''; mid=l[mcol:ncol-2] if len(l)>mcol else ''
        rt=right.strip(); rx=(len(right)-len(right.lstrip()))+ncol-2
        if rt:
            kn=next((k for k in KNOWN if rt.startswith(k)), None)
            if TR.search(rt):
                if cur: cur['test_refs'].append(TR.search(rt).group(0))
            elif kn:
                cont = 'continued' in rt.lower() or (len(L)>0 and False)
                if not (cur and cur['key']==kn and (cont or not cur['test_refs'] or not re.match(r'^\s*MS\d', left))):
                    cur=dict(name=rt.replace('(continued)','').strip(),key=kn,test_refs=[],notes=[],matrices=[],name_done=False,page=pno); blocks.append(cur); mat=None
                    pending_cont=True
            elif rt.lower().startswith('(continued)'):
                pass
            elif rt.startswith('*') or rt.startswith('('):
                if cur: cur['notes'].append(rt)
            elif cur and cur['notes'] and rx>ncol+1:
                cur['notes'][-1]+=' '+rt
            elif cur and not cur['test_refs'] and not cur['notes']:
                if not cur['name_done']: cur['name']+=' '+rt
            elif cur and cur['notes']:
                cur['notes'][-1]+=' '+rt
        firstline=False
        if cur and cur['test_refs']: cur['name_done']=True
        if not cur: continue
        toks=[(m.start(),m.group()) for m in re.finditer(r'\S+',left)]
        if not toks: continue
        if re.match(r'^MS\d{4,5}$',toks[0][1]):
            if mat is None or mat['inserts']: new_matrix()
            mat['sheets'].append(toks[0][1]); toks=toks[1:]
            mt=mid.split()
            if mt: mat.setdefault('mfr',{})[toks and mat['sheets'][-1] or mat['sheets'][-1]]=mt[0]
        if mat is None: new_matrix()
        insert_seen=False
        for x,t in toks:
            m=INS.match(t)
            if m and not insert_seen:
                ins,st=m.groups()
                if ins.startswith('-'):
                    ins=(mat['last_shell'] or '?')+ins
                else: mat['last_shell']=ins.split('-')[0]
                mat['inserts'].append(ins+st); insert_seen=True; mat['ins_x']=mat['ins_x'] or x
                mi=[u for u in mid.split() if INS.match(u)]
                if mi:
                    mu=mi[0].rstrip('*'); full=ins
                    if mu.startswith('-'): mu=full.split('-')[0]+mu
                    if mu!=full and not mat['sheets'][-1:]==['MS25042'] and 'MS2504' not in str(mat['sheets']): MISMATCH.append((pno,cur['name'],mat['sheets'],full,mi[0]))
            elif not insert_seen and re.match(r'^([A-Z]{1,3}|-)$',t) and (mat['ins_x'] is None or x < mat['ins_x']-1):
                mat['classes'].append(t)
BADCLS={'P','S','EXA','AND','-'}
for b in blocks:
    for m in b['matrices']:
        m['classes']=[c for c in m['classes'] if c not in BADCLS] + (['-'] if '-' in m['classes'] else [])
json.dump(blocks,open('qpl5015.json','w'),indent=0)
print('MISMATCHES',MISMATCH)
print(len(blocks))
for b in blocks:
    print(f"p{b['page']} {b['name'][:40]:40} refs={len(set(b['test_refs']))} mats={len(b['matrices'])} sheets={sorted(set(s for m in b['matrices'] for s in m['sheets']))} cls={sorted(set(c for m in b['matrices'] for c in m['classes']))} ins={sum(len(m['inserts']) for m in b['matrices'])} notes={len(b['notes'])}")
