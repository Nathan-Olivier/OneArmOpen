"""UDP relay that adds delay, jitter and loss between two local copies of the game.
usage: lag_proxy.py LISTEN_PORT HOST_PORT ROUND_TRIP_MS JITTER_MS LOSS_PERCENT SECONDS OUT_JSON
Half the round trip is added each way. Jitter adds 0..JITTER_MS more to each packet
and may reorder packets, as the internet does. Loss applies to each direction."""
import os,sys,socket,select,time,heapq,random,json
# LAG_STALLS="12:0.8,20:0.5" holds everything sent to the guest for 0.8 s, 12 s after the first packet.
stalls=[tuple(map(float,s.split(":"))) for s in os.environ.get("LAG_STALLS","").split(",") if s]
listen,host,rtt,jit,loss,secs=int(sys.argv[1]),int(sys.argv[2]),*map(float,sys.argv[3:7])
random.seed(listen*7919+int(rtt)*31+int(jit)*7+int(loss))
a=socket.socket(socket.AF_INET,socket.SOCK_DGRAM);a.bind(("127.0.0.1",listen))
b=socket.socket(socket.AF_INET,socket.SOCK_DGRAM);b.bind(("127.0.0.1",0))
for s in(a,b):s.setblocking(False)
q=[];n=0;guest=None;t0=time.monotonic();first=None;last=None
st={k:dict(packets=0,bytes=0,lost=0,largest=0) for k in("to_host","to_guest")}
while time.monotonic()-t0<secs:
    now=time.monotonic()
    while q and q[0][0]<=now:
        _,_,up,data=heapq.heappop(q)
        try:
            if up:b.sendto(data,("127.0.0.1",host))
            elif guest:a.sendto(data,guest)
        except OSError:pass
    wait=min(.05,max(0,q[0][0]-time.monotonic())) if q else .05
    for s in select.select([a,b],[],[],wait)[0]:
        while True:
            try:data,src=s.recvfrom(65536)
            except (BlockingIOError,ConnectionError):break
            up=s is a
            if up:guest=src
            t=time.monotonic();first=first or t;last=t
            d=st["to_host" if up else "to_guest"]
            d["packets"]+=1;d["bytes"]+=len(data);d["largest"]=max(d["largest"],len(data))
            if random.random()*100<loss:d["lost"]+=1;continue
            due=t+rtt/2000+random.random()*jit/1000
            if not up:
                for at,hold in stalls:
                    if at<=due-first<at+hold:due=first+at+hold
            n+=1;heapq.heappush(q,(due,n,up,data))
span=max(.001,(last or 1)-(first or 0))
for d in st.values():d["kB_per_s_udp_payload"]=round(d["bytes"]/span/1000,2);d["packets_per_s"]=round(d["packets"]/span,1)
json.dump(dict(rtt=rtt,jitter=jit,loss=loss,seconds=round(span,1),**st),open(sys.argv[7],"w"),indent=1)
