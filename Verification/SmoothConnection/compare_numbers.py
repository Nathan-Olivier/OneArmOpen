"""usage: compare_numbers.py HOST_FILE GUEST_FILE   Compares positions, health, stamina and throw speed on both screens."""
import sys,re
# Position is packed to 0.5 mm and stamina to 0.005. A peak speed may be read one update late.
LIMIT=dict(pos=.01,hp=0,stamina=.02,speed=.3)
def load(path):
    out={}
    for line in open(path,errors="replace"):
        m=re.search(r"NUM (\S+) (.*)",line)
        if not m:continue
        field=None
        for word in m[2].split():
            if word in LIMIT:field=word;out[m[1],field]=[]
            else:out[m[1],field].append(float(word))
    return out
a,b=load(sys.argv[1]),load(sys.argv[2]);both=[k for k in a if k in b]
worst={f:0 for f in LIMIT};bad=[]
for k in both:
    d=max(abs(x-y) for x,y in zip(a[k],b[k]));worst[k[1]]=max(worst[k[1]],d)
    if d>LIMIT[k[1]]:bad.append(f"{k[0]} {k[1]} {a[k]} / {b[k]}")
print(f"numbers {'DIFFER' if bad or not both else 'AGREE'} on {len(both)}, only on one screen {len(set(a)^set(b))}, worst "+" ".join(f"{f} {v:.3f}" for f,v in worst.items() if any(k[1]==f for k in both))+(" BAD "+"; ".join(bad[:4]) if bad else ""))
