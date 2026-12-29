"""usage: case_aim.py HOST_CSV GUEST_CSV   Compares the direction of each click with the host's strike."""
import sys
def load(path,word,column):
    rows=[line.split(",")[2].split() for line in open(path) if line.startswith("E,")]
    return [float(r[column]) for r in rows if r[0]==word]
host=load(sys.argv[1],"strike",2);guest=load(sys.argv[2],"aim",1)
off=[abs((h-g+180)%360-180) for g,h in zip(guest,host)]
print(f"CASE aim {len(guest)} clicks; {len(host)} strikes; {sum(o>3 for o in off)} left in the wrong direction; worst {max(off or [0]):.0f} degrees")
