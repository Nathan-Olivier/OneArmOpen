"""usage: case_near.py OUTDIR   Correction on the guest's screen for each punch thrown around the edge of its reach."""
import sys,os,re
rows=[]
for d in sorted(os.listdir(sys.argv[1])):
    b=os.path.join(sys.argv[1],d)
    try:h,g=open(b+"/host.csv").read(),open(b+"/guest.csv").read()
    except OSError:continue
    hit={m[0]:m[1:] for m in re.findall(r"IMPACT (\d+) gap (\S+) dot (\S+) (\w+) (\w+)",h)}
    line=[]
    for click,corr,step in re.findall(r"NEAR (\d+) correction (\S+) step (\S+)",g):
        if click not in hit:line.append(f"{click}: no swing");continue
        gap,dot,out,kind=hit[click];rows.append((float(corr),d,float(gap),float(dot),out,kind,float(step)))
        line.append(f"{float(gap):+.0f}cm/{float(dot):.2f} {out[:5]} {float(corr):.0f}")
    print(f"{d}: "+" | ".join(line))
for name,test in(("missed",lambda r:r[4]=="Miss"),("landed or blocked",lambda r:r[4]!="Miss")):
    s=sorted(r for r in rows if test(r))
    if s:print(f"{name}: {len(s)} punches, correction median {s[len(s)//2][0]:.0f} cm, worst {s[-1][0]:.0f} cm ({s[-1][1]}, {s[-1][2]:+.0f} cm from reach), largest frame step {max(r[6] for r in s):.0f} cm; over 30 cm: {sum(r[0]>30 for r in s)}")
