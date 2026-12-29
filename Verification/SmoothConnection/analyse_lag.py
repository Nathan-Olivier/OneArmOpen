"""usage: analyse_lag.py OUTDIR   Compares what the guest's screen showed with the host's own screen."""
import sys,json,os,bisect,statistics as S
def load(f):
    P,E=[],[]
    for l in open(f):
        v=l.rstrip("\n").split(",")
        if v[0]=="P":P.append([float(x) for x in v[1:]])
        elif v[0]=="E":E.append((float(v[1]),v[2]))
    return P,E
def at(ts,xs,t):
    i=bisect.bisect(ts,t)
    if i<=0 or i>=len(ts):return None
    a=(t-ts[i-1])/max(1e-6,ts[i]-ts[i-1]);return xs[i-1]+(xs[i]-xs[i-1])*a
def lag(hp,gp,col,t0,t1):
    ht=[r[0] for r in hp];hx=[r[col] for r in hp];best=None
    g=[r for r in gp if t0<r[0]<t1][::3]
    for L in range(-300,500,4):
        e=[(r[col]-v)**2 for r in g if (v:=at(ht,hx,r[0]-L)) is not None]
        if e and (best is None or S.mean(e)<best[0]):best=(S.mean(e),L)
    return best[1],best[0]**.5*100
def smooth(p,col,t0,t1):
    r=[x for x in p if t0<x[0]<t1];sp=[(b[col]-a[col])/max(1e-3,(b[0]-a[0])/1000) for a,b in zip(r,r[1:])];bad=n=0;dev=[]
    for i in range(6,len(sp)-6):
        m=(r[i+7][col]-r[i-6][col])/max(1e-3,(r[i+7][0]-r[i-6][0])/1000)
        lo=min(sp[i-6:i+7],key=lambda v:v*(1 if m>0 else -1))
        if abs(m)<2.6:continue
        n+=1;dev.append((sp[i]-m)**2)
        if sp[i]/m<.5 or sp[i]/m>1.6:bad+=1
    return (S.mean(dev)**.5 if dev else 0),100*bad/max(1,n)
def steps(p,x,z,t0,t1):
    r=[v for v in p if t0<v[0]<t1];d=sorted(((b[x]-a[x])**2+(b[z]-a[z])**2)**.5*100 for a,b in zip(r,r[1:]))
    return f"{d[int((len(d)-1)*.999)]:.1f}/{d[-1]:.1f}" if d else "none"
q=lambda v,p:sorted(v)[min(len(v)-1,int(len(v)*p))] if v else float("nan")
print(f"{'condition':20}|{'own move':>9} p95 |{'own uneven':>10} |{'rival uneven':>12} |{'rival behind':>12} |{'punch ok':>9} p95 | n |{'kB/s':>6} {'pkt':>4} {'max':>4}")
out={}
for d in sorted(os.listdir(sys.argv[1]),key=lambda s:(s.count("_"),len(s),s)):
    b=os.path.join(sys.argv[1],d)
    if not os.path.exists(b+"/guest.csv") or not os.path.exists(b+"/host.csv"):print(d,"NO DATA");continue
    hp,he=load(b+"/host.csv");gp,ge=load(b+"/guest.csv");net=json.load(open(b+"/net.json"))
    mv=[e for e in ge if e[1].startswith("move")];resp=[]
    ts=[r[0] for r in gp]
    for t,e in mv:
        s=float(e.split()[1]);i=bisect.bisect_right(ts,t)-1;z=gp[i][4]
        for r in gp[i:i+60]:
            if (r[4]-z)*s>.02:resp.append(r[0]-t);break
    hts=[r[0] for r in hp];hresp=[]
    for t,e in he:
        if not e.startswith("move"):continue
        z0=float(e.split()[1]);i=bisect.bisect_right(hts,t)-1;z=hp[i][2]
        for r in hp[i:i+60]:
            if (r[2]-z)*-z0>.02:hresp.append(r[0]-t);break
    t0,t1=mv[0][0],mv[-1][0]
    pu=[t for t,e in ge if e=="punch"];at_=[t for t,e in ge if e.startswith("attack")];conf=[]
    for i,t in enumerate(pu):
        nx=pu[i+1] if i+1<len(pu) else t+600
        c=[a for a in at_ if t<=a<nx]
        if c:conf.append(c[0]-t)
    own=smooth(gp,4,t0,t1);riv=smooth(gp,2,t0,t1);rl=lag(hp,gp,2,t0,t1);ol=lag(hp,gp,4,t0,t1);hs=smooth(hp,2,t0,t1)
    g=net["to_guest"]
    print(f"{d:20}|{S.median(resp):6.0f} ms {q(resp,.95):4.0f}|{own[1]:9.1f}% |{riv[1]:11.1f}% |{rl[0]:9.0f} ms |{S.median(conf) if conf else 0:6.0f} ms {q(conf,.95):4.0f}|{len(conf):3}|{g['kB_per_s_udp_payload']:6.1f} {g['packets_per_s']:4.0f} {g['largest']:4}   host's own move {S.median(hresp) if hresp else 0:.0f} ms, uneven {hs[1]:.1f}%, own offset {ol[0]} ms err {ol[1]:.1f}cm rival err {rl[1]:.1f}cm, steps cm p99.9/max: own {steps(gp,3,4,t0,t1)} rival {steps(gp,1,2,t0,t1)}, true rival {steps(hp,1,2,t0,t1)}")
    out[d]=dict(own_move_ms=S.median(resp),own_move_p95=q(resp,.95),own_uneven_pct=own[1],rival_uneven_pct=riv[1],rival_behind_ms=rl[0],punch_confirm_ms=S.median(conf) if conf else None,punch_confirm_p95=q(conf,.95),punches=len(conf),net=net)
json.dump(out,open(os.path.join(sys.argv[1],"summary.json"),"w"),indent=1)
