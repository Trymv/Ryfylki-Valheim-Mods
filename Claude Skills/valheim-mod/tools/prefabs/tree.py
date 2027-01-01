import pickle,sys
O,ext=pickle.load(open('d59cfac.pkl','rb'))
def nm(p): return O[p][1].get('m_Name','') if p in O else '?ext'
# rect transforms = class 224
rt={p:v for p,(c,v) in O.items() if c in(224,4)}
def comps(go): return [c['component']['m_PathID'] for c in O[go][1]['m_Component']]
def solve(name,W=1920.,H=1080.,depth=9,only=None):
    roots=[p for p,v in rt.items() if v['m_Father']['m_PathID']==0 and nm(v['m_GameObject']['m_PathID'])==name]
    for r in roots: walk(r,(0,0,W,H),0,depth,True)
def desc(go):
    s=[]
    for c in comps(go):
        if c not in O: continue
        k,v=O[c]
        if k==114:
            if 'm_Sprite' in v: s.append('Img[%s%s c=%.2f,%.2f,%.2f,%.2f t%d%s]'%(nm(v['m_Sprite']['m_PathID']) if v['m_Sprite']['m_PathID'] else '-', ' x%d'%v['m_Sprite']['m_FileID'] if v['m_Sprite']['m_FileID'] else '',*[v['m_Color'][i] for i in 'rgba'],v['m_Type'],'' if v['m_Enabled'] else ' OFF'))
            elif 'm_text' in v and 'm_fontSize' in v: s.append('TMP[%r %s]'%(v['m_text'][:30],v['m_fontSize']))
            elif 'm_ReferenceResolution' in v: s.append('Scaler%s'%v['m_ReferenceResolution'])
            else:
                ks=[q for q in v if q not in('m_GameObject','m_Enabled','m_Script','m_Name')][:3]; s.append('MB'+str(ks))
        elif k not in(224,4,222): s.append('c%d'%k)
    return ' '.join(s)
def walk(p,pr,d,maxd,root=False):
    v=rt[p]; go=v['m_GameObject']['m_PathID']
    if 'm_AnchorMin' in v and not root:
        a,b,pv,ap,sd=v['m_AnchorMin'],v['m_AnchorMax'],v['m_Pivot'],v['m_AnchoredPosition'],v['m_SizeDelta']
        ax=pr[0]+a['x']*pr[2]; bx=pr[0]+b['x']*pr[2]; ay=pr[1]+a['y']*pr[3]; by=pr[1]+b['y']*pr[3]
        w=bx-ax+sd['x']; h=by-ay+sd['y']
        x=ax+(bx-ax)*pv['x']+ap['x']-w*pv['x']; y=ay+(by-ay)*pv['y']+ap['y']-h*pv['y']
        r=(x,y,w,h); sc=v['m_LocalScale']['x']
        info='x%.0f top%.0f w%.0f h%.0f a(%.1f,%.1f-%.1f,%.1f) p(%.1f,%.1f)%s'%(x,1080-y-h,w,h,a['x'],a['y'],b['x'],b['y'],pv['x'],pv['y'],'' if sc==1 else ' S%.2f'%sc)
    else: r=pr; info=''
    print('  '*d+nm(go)+('' if O[go][1]['m_IsActive'] else ' (off)'),info,desc(go))
    if d<maxd:
        for c in v['m_Children']: walk(c['m_PathID'],r,d+1,maxd)
if __name__=='__main__': solve(sys.argv[1],depth=int(sys.argv[2]))
