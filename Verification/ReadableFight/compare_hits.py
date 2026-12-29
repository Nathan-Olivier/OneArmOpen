#!/usr/bin/env python3
# usage: compare_hits.py host.csv guest.csv   Every hit the host decided against the messages on both screens (one computer, so one clock).
import sys, re
def read(path):
    out = []
    for line in open(path, encoding="utf-8"):
        m = re.match(r"E,([\d.]+),(TRUE|SEEN) (r\d+ p\d n\d+) (.*)", line)
        if m: out.append((float(m[1]), m[2], m[3], m[4].strip()))
    return out
host, guest = read(sys.argv[1]), read(sys.argv[2])
end = min(float(open(p, encoding="utf-8").read().rstrip().rsplit("\n", 1)[-1].split(",")[1]) for p in sys.argv[1:3])
truth = {k: (t, text) for t, kind, k, text in host if kind == "TRUE" and t < end - 1500}
def judge(name, rows):
    seen = {}
    for t, kind, k, text in rows:
        if kind == "SEEN": seen.setdefault(k, []).append((t, text))
    waits = sorted(seen[k][0][0] - truth[k][0] for k in truth if k in seen)
    missing = [k for k in truth if k not in seen]
    wrong = [(k, truth[k][1], seen[k][0][1]) for k in truth if k in seen and seen[k][0][1] != truth[k][1]]
    twice = [k for k in seen if len(seen[k]) > 1]
    early = sum(w < 0 for w in waits)
    invented = [k for k in seen if k not in truth and seen[k][0][0] < end - 1500]
    mid = waits[len(waits) // 2] if waits else float("nan")
    print(f"{name}: {len(truth)} hits, missing {len(missing)}, wrong text {len(wrong)}, twice {len(twice)}, before the host {early}, invented {len(invented)}, shown after ms median {mid:.0f} longest {waits[-1] if waits else 0:.0f}", *missing[:3], *wrong[:3], *invented[:3])
judge("host screen", host); judge("guest screen", guest)
