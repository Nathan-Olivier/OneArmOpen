using System; using System.Linq; using System.Reflection; using System.Collections.Generic; using UnityEngine; using System.Threading.Tasks; using System.Collections.Concurrent;
// Editor study for v0.11.0, not a pass or fail check: two cards of different places together, against no card.
// Looks for pairs that are far stronger or weaker than the cards alone. Same script as CardBalance.cs.
// HALF 0 and 1 are two halves of the pairs, so that one run takes about a minute.
const int HALF=0;
const int FIGHTS=24;
const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance|BindingFlags.Static;
var asm=typeof(OneArmOpen.RingGame).Assembly; var mt=asm.GetType("OneArmOpen.RingMatch"); var ft=mt.GetNestedType("Fighter",BindingFlags.NonPublic);
var moveType=mt.GetNestedType("Move",BindingFlags.NonPublic); var perk=asm.GetType("OneArmOpen.Perk");
var fields=new ConcurrentDictionary<string,FieldInfo>(); var props=new ConcurrentDictionary<string,PropertyInfo>();
object F(object o,string n){if(fields.TryGetValue(n,out var f))return f.GetValue(o);if(props.TryGetValue(n,out var q))return q.GetValue(o);f=ft.GetField(n,flags);if(f!=null){fields[n]=f;return f.GetValue(o);}q=ft.GetProperty(n,flags);props[n]=q;return q.GetValue(o);}
void Set(object o,string n,object v){var f=ft.GetField(n,flags);if(f!=null)f.SetValue(o,v);else ft.GetProperty(n,flags).SetValue(o,v);}
T Get<T>(object o,string n)=>(T)F(o,n);
var tick=mt.GetMethod("Tick",flags); var queue=mt.GetMethod("Queue",flags); var phase=mt.GetProperty("Phase",flags); var players=mt.GetField("Players",flags); var winner=mt.GetProperty("Winner",flags);
var moves=Enum.GetNames(moveType).ToDictionary(n=>n,n=>Enum.Parse(moveType,n));
int Id(string n)=>(int)Enum.Parse(perk,n);
var lines=new List<string>();
var names=Enum.GetNames(perk);var lo=asm.GetType("OneArmOpen.Loadout");var allCards=(Array)lo.GetField("Cards",flags).GetValue(null);int Place(int id){var o=allCards.GetValue(id);return (int)o.GetType().GetField("Slot",flags).GetValue(o);}
var CARDS=Enumerable.Range(0,400).Where(k=>k/20<k%20&&Place(k/20)!=Place(k%20)&&!(bool)lo.GetMethod("Banned",flags).Invoke(null,new object[]{k%20,1<<k/20})).Where((k,n)=>n%2==HALF).ToArray();
foreach(int which in CARDS)
{
    int won=0,lost=0,draws=0,outs=0;float time=0;var sum=new object();
    Parallel.For(0,FIGHTS,new ParallelOptions{MaxDegreeOfParallelism=6},fight=>
    {
        int card=which/20,card2=which%20;object m=null;void Act(int who,string move)=>queue.Invoke(m,new object[]{who,moves[move]});
        m=Activator.CreateInstance(mt,true);mt.GetMethod("Begin",flags).Invoke(m,null);while(phase.GetValue(m).ToString()!="Fighting")tick.Invoke(m,null);
        var p=(Array)players.GetValue(m);int side=fight%2;var dice=new System.Random(fight/2*31+7);
        if(card>=0){var f=p.GetValue(side);Set(f,"Cards",1<<card|1<<card2);ft.GetMethod("ResetCards",flags).Invoke(f,null);Set(f,"HP",Get<int>(f,"MaxHP"));Set(f,"Energy",Get<float>(f,"MaxStamina"));}
        var wait=new float[2];var guard=new float[2];var load=new float[2];var strafe=new[]{1f,-1f};var seen=new int[2];var hold=new float[2];var punchNow=new float[2];int n=0;
        for(;n<4500&&phase.GetValue(m).ToString()=="Fighting";n++)
        {
            for(int i=0;i<2;i++)
            {
                object me=p.GetValue(i),foe=p.GetValue(1-i);string mine=i==side?names[card]+" "+names[card2]:"";
                var to=Get<Vector3>(foe,"Position")-Get<Vector3>(me,"Position");to.y=0;float far=to.magnitude;
                wait[i]-=.02f;guard[i]-=.02f;bool floored=Get<bool>(foe,"Floored");
                Set(me,"SprintHeld",false);Set(me,"GuardHeld",false);
                if(Get<bool>(me,"Floored")){if(n%8==i)Act(i,"Recover");load[i]=0;continue;}
                if(far>.05f)Set(me,"Facing",Quaternion.Euler(0,(float)dice.NextDouble()*12-6,0)*to.normalized);
                if(dice.Next(50)==0)strafe[i]=-strafe[i];
                var at=Get<Vector3>(me,"Position");bool rim=Mathf.Max(Mathf.Abs(at.x),Mathf.Abs(at.z))>5.8f;
                Vector2 Way(Vector3 w){var fw=Get<Vector3>(me,"Facing");return new Vector2(Vector3.Dot(w.normalized,Vector3.Cross(Vector3.up,fw)),Vector3.Dot(w.normalized,fw));}
                Set(me,"Input",rim?Way(-at):Vector2.ClampMagnitude(new Vector2(strafe[i]*.5f,far>(mine.Contains("Spring")?2.1f:1.6f)?.9f:far<(mine.Contains("Spring")?1.9f:1.1f)?-.6f:.1f),1));
                if(Get<float>(me,"Teeter")>0){Act(i,"Grip");continue;}
                int grip=Get<int>(me,"Grip");punchNow[i]-=.02f;var fpos=Get<Vector3>(foe,"Position");bool nearRope=Mathf.Max(Mathf.Abs(fpos.x),Mathf.Abs(fpos.z))>4.8f;if(grip==0&&punchNow[i]>0&&Get<float>(me,"Swing")<=0&&far<1.9f){Act(i,"Hook");punchNow[i]=0;continue;}
                if(grip!=0){hold[i]+=.02f;if(grip==1&&mine.Contains("Hook")&&!nearRope){Set(me,"Input",Vector2.zero);if(far<1.6f||hold[i]>.5f){Act(i,"Release");hold[i]=0;wait[i]=0;punchNow[i]=.4f;}continue;}
                    if(grip==1&&mine.Contains("OpenHand")){Set(me,"Facing",Quaternion.Euler(0,strafe[i]*6,0)*Get<Vector3>(me,"LastFacing"));Set(me,"Input",Vector2.up);if(hold[i]>.12f){Act(i,"Release");hold[i]=0;wait[i]=0;}continue;}
                    if(grip==1&&hold[i]<.9f)
                    {
                        var fp=Get<Vector3>(foe,"Position");var edge=Mathf.Abs(fp.x)>Mathf.Abs(fp.z)?new Vector3(Mathf.Sign(fp.x),0,0):new Vector3(0,0,Mathf.Sign(fp.z));
                        float off=Vector3.SignedAngle(to,edge,Vector3.up);bool aimed=Mathf.Abs(off)<40;
                        if(aimed&&far<1.4f&&(Vector3.Dot(Get<Vector3>(me,"Velocity"),to.normalized)>1.8f||hold[i]>.6f)){Act(i,"Release");hold[i]=0;wait[i]=0;continue;}
                        if(!aimed)Set(me,"Facing",Quaternion.Euler(0,Mathf.Clamp(off,-5,5),0)*Get<Vector3>(me,"Facing"));Set(me,"Input",aimed?Vector2.up:new Vector2(-Mathf.Sign(off),.3f));
                    }
                    else{Act(i,"Release");hold[i]=0;}continue;}
                hold[i]=0;
                if(mine.Contains("Haymaker"))
                {
                    float charge=Get<float>(me,"Charge");
                    if(charge>0){bool ready=charge>1.4f;Set(me,"Input",floored?new Vector2(strafe[i]*.3f,far<1.7f?-.6f:far>2?.5f:0):new Vector2(strafe[i]*.6f,ready?1:-1));if(!floored&&far<1.9f&&(ready||charge>.45f&&Get<float>(foe,"Open")>.1f)||charge>2.5f){Act(i,"PowerUp");wait[i]=.3f;}continue;}
                    if((floored||far>2.3f||F(foe,"State").ToString()=="Staggered")&&Get<float>(me,"Swing")<=0&&Get<float>(me,"Energy")>50&&(floored||dice.Next(12)==0)){Act(i,"PowerDown");continue;}
                }
                if(floored){Set(me,"Input",new Vector2(strafe[i]*.4f,far<2.4f?-.6f:0));if(load[i]>0){Act(i,"Cancel");load[i]=0;}continue;}
                if(load[i]>0){load[i]-=.02f;if(Get<float>(me,"Charge")<=0)load[i]=0;else if(load[i]<=0&&far<2.1f||load[i]<-1){Act(i,"PowerUp");load[i]=0;wait[i]=.5f;}else if(load[i]<=0)load[i]=.001f;continue;}
                float energy=Get<float>(me,"Energy")/160;
                int swing=Get<int>(foe,"AttackId");
                if(Get<float>(foe,"Swing")>.1f&&swing!=seen[i]&&far<2.4f&&(float)Get<float>(foe,"Swing")<.8f)
                {
                    seen[i]=swing;double c=dice.NextDouble();bool shields=which==-2&&i==side||mine.Contains("PerfectBlock")||mine.Contains("Bouncy")||mine.Contains("Payback");
                    if(c<(shields?.45:.25))guard[i]=.3f;else if(c>(mine.Contains("SlipStep")?.6:.88)&&Get<float>(me,"Swing")<=0){Set(me,"Input",new Vector2(strafe[i],-.2f));Act(i,"Dash");continue;}
                }
                if(guard[i]>0){Set(me,"GuardHeld",true);continue;}
                if((far>3||mine.Contains("Bulldozer")&&far>1.9f&&dice.Next(3)>0)&&energy>.3f&&!rim){Set(me,"SprintHeld",true);Set(me,"Input",Vector2.up);if(!mine.Contains("Bulldozer")&&far<2.4f)Act(i,"Auto");continue;}
                if(Get<float>(me,"Swing")>0||Get<float>(me,"Link")>0)
                {
                    float link=Get<float>(me,"Link");if(link>0&&link<.3f&&F(me,"Outcome").ToString()=="Clean"&&dice.Next(6)==0&&energy>.15f)Act(i,"Auto");continue;
                }
                if(Get<float>(foe,"Open")>0&&far<1.9f&&dice.Next(8)==0){Act(i,"Punch");wait[i]=.5f;continue;}
                if(wait[i]>0||energy<.18f)continue;
                if(mine.Contains("Hook")&&far<3.6f&&far>1.8f&&dice.Next(4)==0){Act(i,"Grip");wait[i]=.8f;continue;}
                if(far>Get<float>(me,"Reach")+.05f)continue;
                double roll=dice.NextDouble();var there=Get<Vector3>(foe,"Position");bool nearEdge=Mathf.Max(Mathf.Abs(there.x),Mathf.Abs(there.z))>3.2f;float heavy=mine.Contains("Hammer")?.6f:mine.Contains("Haymaker")?.05f:F(foe,"State").ToString()=="Staggered"?.5f:.14f, grab=mine.Contains("Hammer")?0:mine.Contains("OpenHand")||mine.Contains("Hook")?.25f:.08f;if(nearEdge)grab*=2;
                if(roll<heavy){Act(i,"PowerDown");load[i]=.2f+(float)dice.NextDouble()*.4f;}
                else if(roll<heavy+grab&&far<1.5f){Act(i,"Grip");wait[i]=.7f;}
                else{Act(i,roll<.75?"Auto":roll<.9?"Punch":"Hook");wait[i]=.35f+(float)dice.NextDouble()*.5f;}
            }
            tick.Invoke(m,null);
        }
        lock(sum){time+=n*.02f;int w=phase.GetValue(m).ToString()=="Fighting"?-1:(int)winner.GetValue(m);if(w<0)draws++;else if(w==side)won++;else lost++;
        if(w>=0&&F(p.GetValue(1-w),"Cause").ToString()=="RingOut")outs++;}
    });
    lines.Add((names[which/20]+" + "+names[which%20]).PadRight(28)+" won "+won+" lost "+lost+" none "+draws+" | "+Mathf.RoundToInt(100f*won/Mathf.Max(1,won+lost))+"% | ring-outs "+outs+" | "+(time/FIGHTS).ToString("0")+" s a round");
}
return string.Join("\n",lines);
