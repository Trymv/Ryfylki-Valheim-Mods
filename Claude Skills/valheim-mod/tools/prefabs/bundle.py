"""Reads UnityFS bundles (read only) with their type trees."""
import struct, lzma, io
def lz4(src, size):
    d=bytearray(); i=0; n=len(src)
    while i<n:
        t=src[i]; i+=1; l=t>>4
        if l==15:
            while True:
                b=src[i]; i+=1; l+=b
                if b!=255: break
        d+=src[i:i+l]; i+=l
        if i>=n: break
        o=src[i]|src[i+1]<<8; i+=2; m=(t&15)
        if m==15:
            while True:
                b=src[i]; i+=1; m+=b
                if b!=255: break
        m+=4; p=len(d)-o
        if o>=m: d+=d[p:p+m]
        else:
            s=bytes(d[p:]); d+=(s*(m//o+1))[:m]
    return bytes(d)
def unlzma(src,size):
    prop=src[0]; dic=struct.unpack('<I',src[1:5])[0]
    lc=prop%9; r=prop//9; pb=r//5; lp=r%5
    dec=lzma.LZMADecompressor(lzma.FORMAT_RAW,filters=[dict(id=lzma.FILTER_LZMA1,dict_size=dic,lc=lc,lp=lp,pb=pb)])
    return dec.decompress(src[5:],size)
def unpack(kind,src,size): return src if kind==0 else unlzma(src,size) if kind==1 else lz4(src,size)
def cstr(f):
    b=bytearray()
    while True:
        c=f.read(1)
        if c in(b'\0',b''): return b.decode('utf8','replace')
        b+=c
def load(path):
    f=open(path,'rb'); assert cstr(f)=='UnityFS'
    ver=struct.unpack('>I',f.read(4))[0]; cstr(f); cstr(f)
    total,ci,ui,fl=struct.unpack('>QIII',f.read(20))
    if ver>=7: f.seek((f.tell()+15)&~15)
    if fl&0x80:
        p=f.tell(); f.seek(-ci,2); info=f.read(ci); f.seek(p)
    else: info=f.read(ci)
    if fl&0x200: f.seek((f.tell()+15)&~15)
    b=io.BytesIO(unpack(fl&63,info,ui)); b.read(16)
    blocks=[struct.unpack('>IIH',b.read(10)) for _ in range(struct.unpack('>I',b.read(4))[0])]
    nodes=[]
    for _ in range(struct.unpack('>I',b.read(4))[0]):
        o,s,g=struct.unpack('>QQI',b.read(20)); nodes.append((cstr(b),o,s))
    data=b''.join([unpack(g&63,f.read(c),u) for u,c,g in blocks])
    return {n:data[o:o+s] for n,o,s in nodes}
COMMON=None
class SF:
    def __init__(s,data,common):
        s.d=data; f=io.BytesIO(data); f.read(8); s.ver=struct.unpack('>I',f.read(4))[0]; f.read(4)
        end=f.read(1)[0]; f.read(3); f.read(4); s.size,s.off=struct.unpack('>QQ',f.read(16)); f.read(8)
        s.uver=cstr(f); s.plat=struct.unpack('<i',f.read(4))[0]; s.tt=f.read(1)[0]
        s.types=[]
        for _ in range(struct.unpack('<i',f.read(4))[0]): s.types.append(s.rtype(f,common,False))
        s.objs={}
        n=struct.unpack('<i',f.read(4))[0]
        for _ in range(n):
            f.seek((f.tell()+3)&~3); pid,o,sz,t=struct.unpack('<qqIi',f.read(24)); s.objs[pid]=(o+s.off,sz,t)
        n=struct.unpack('<i',f.read(4))[0]
        for _ in range(n): f.read(4); f.seek((f.tell()+3)&~3); f.read(8)
        s.ext=[]
        for _ in range(struct.unpack('<i',f.read(4))[0]): cstr(f); f.read(20); s.ext.append(cstr(f))
    def rtype(s,f,common,ref):
        cid=struct.unpack('<i',f.read(4))[0]; f.read(1); si=struct.unpack('<h',f.read(2))[0]
        if cid==114: f.read(16)
        f.read(16); tree=None
        if s.tt:
            n,ss=struct.unpack('<ii',f.read(8)); raw=[struct.unpack('<HBBIIiiIQ',f.read(32)) for _ in range(n)]; st=f.read(ss)
            def g(o):
                src,o2=(common,o&0x7fffffff) if o&0x80000000 else (st,o)
                return src[o2:src.index(b'\0',o2)].decode()
            tree=[(r[1],g(r[3]),g(r[4]),r[5],r[7],r[2]) for r in raw]
            k=struct.unpack('<i',f.read(4))[0]; f.read(4*k)
        return cid,tree
    def read(s,pid):
        o,sz,t=s.objs[pid]; cid,tree=s.types[t]; s.f=io.BytesIO(s.d[o:o+sz]); v,_=s.node(tree,0); return cid,v
    def node(s,T,i):
        lv,ty,nm,size,meta,arr=T[i]; f=s.f; j=i+1
        e=j
        while e<len(T) and T[e][0]>lv: e+=1
        P={'int':'<i','SInt32':'<i','unsigned int':'<I','UInt32':'<I','float':'<f','bool':'?','UInt8':'B','SInt8':'b','char':'B','UInt16':'<H','SInt16':'<h','unsigned short':'<H','short':'<h','SInt64':'<q','UInt64':'<Q','long long':'<q','unsigned long long':'<Q','double':'<d','Type*':'<i','FileSize':'<Q'}
        if ty in P: v=struct.unpack(P[ty],f.read(struct.calcsize(P[ty])))[0]
        elif ty=='string':
            n=struct.unpack('<i',f.read(4))[0]; v=f.read(n).decode('utf8','replace'); f.seek((f.tell()+3)&~3)
        elif ty=='TypelessData':
            n=struct.unpack('<i',f.read(4))[0]; v=f.read(n); f.seek((f.tell()+3)&~3)
        elif j<e and T[j][5]&1 or (arr&1):
            a=i if arr&1 else j; k=a+2
            n=struct.unpack('<i',f.read(4))[0]; v=[]
            if T[k][1] in('UInt8','char') : v=f.read(n)
            else:
                for _ in range(n): v.append(s.node(T,k)[0])
            if T[a][4]&0x4000: f.seek((f.tell()+3)&~3)
        else:
            v={}
            while j<e: v[T[j][2]],j=s.node(T,j)
        if meta&0x4000: f.seek((f.tell()+3)&~3)
        return v,e
