using System;
using UnityEngine;
using System.Reflection;
using System.Collections.Generic;
using System.Linq;
using Unity.Collections;
using Unity.Netcode;
const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance|BindingFlags.Static;
var game=typeof(OneArmOpen.RingGame); var asm=game.Assembly;
var mt=asm.GetType("OneArmOpen.RingMatch"); var ft=mt.GetNestedType("Fighter",BindingFlags.NonPublic); var bt=asm.GetType("OneArmOpen.RingBody");
var moveType=mt.GetNestedType("Move",BindingFlags.NonPublic);
object F(object o,string n){var f=o.GetType().GetField(n,flags);return f!=null?f.GetValue(o):o.GetType().GetProperty(n,flags).GetValue(o);}
void Set(object o,string n,object v)=>o.GetType().GetField(n,flags).SetValue(o,v);
T Get<T>(object o,string n)=>(T)F(o,n);
var results=new List<string>();
void Verify(bool ok,string label){if(!ok)throw new Exception("FAILED "+label);results.Add("PASS "+label);}
var tick=mt.GetMethod("Tick",flags);
(object m,Array p) New()
{
    var m=Activator.CreateInstance(mt,true); mt.GetMethod("Begin",flags).Invoke(m,null);
    for(int i=0;i<100&&mt.GetProperty("Phase",flags).GetValue(m).ToString()!="Fighting";i++)tick.Invoke(m,null);
    return (m,(Array)F(m,"Players"));
}
void Act(object m,int who,string move)=>mt.GetMethod("Queue",flags).Invoke(m,new object[]{who,Enum.Parse(moveType,move)});
string Phase(object m)=>mt.GetProperty("Phase",flags).GetValue(m).ToString();
// ---- Packing: what the guest reads equals what the host wrote ----
int stateBytes=(int)game.GetField("StateBytes",flags).GetRawConstantValue(), fighterBytes=(int)game.GetField("FighterBytes",flags).GetRawConstantValue();
var write=game.GetMethod("WriteFighter",flags); var read=game.GetMethod("ReadFighter",flags);
object copy=Activator.CreateInstance(ft,true);
int Trip(object from)
{
    var w=new FastBufferWriter(1024,Allocator.Temp);
    write.Invoke(null,new object[]{w,from}); int size=w.Length;
    var r=new FastBufferReader(w,Allocator.Temp); read.Invoke(null,new object[]{r,copy}); bool all=r.Position==size;
    r.Dispose();w.Dispose(); return all?size:-size;
}
var floats=new (string n,float tol)[]{("Stride",.001f),("Pitch",.01f),("Swing",.001f),("StrikePitch",.01f),("SwingSpeed",.001f),("Energy",.01f),("Teeter",.001f),("Recover",.001f),("Down",.001f),("DownDuration",.001f),("Charge",.001f),("Link",.001f),("Open",.001f),("Recoil",.001f),("Progress",.01f),("Stun",.01f)};// Buffer is sent as whole steps left, so it may read up to one step high.
var vectors=new (string n,float tol)[]{("Position",.001f),("Velocity",.002f),("HitSpot",.004f),("Facing",.001f),("StrikeDir",.001f),("Anchor",.001f),("Tilt",.001f),("TiltRate",.001f)};
var whole=new[]{"HP","Grip","Cards","Choice","AttackId","ResolvedId","Depth","Need","Click","BufferClick","HitCount","HitTotal","HitDepth","GuardCount","Worked"}; var enums=new[]{"Gear","Kind","Outcome","State","Cause","HitKind","HitResult"};
string Diff(object a)
{
    foreach(var (n,tol) in floats)if(Mathf.Abs(Get<float>(a,n)-Get<float>(copy,n))>tol)return n+" "+F(a,n)+" / "+F(copy,n);
    foreach(var (n,tol) in vectors)if((Get<Vector3>(a,n)-Get<Vector3>(copy,n)).magnitude>tol*2)return n+" "+F(a,n)+" / "+F(copy,n);
    foreach(var n in whole)if(!F(a,n).Equals(F(copy,n)))return n+" "+F(a,n)+" / "+F(copy,n);
    foreach(var n in enums)if(!F(a,n).Equals(F(copy,n)))return n+" "+F(a,n)+" / "+F(copy,n);
    if(!F(a,"Guard").Equals(F(copy,"Guard")))return "Guard";
    if(!F(a,"Sprinting").Equals(F(copy,"Sprinting")))return "Sprinting";
    if(!F(a,"Spared").Equals(F(copy,"Spared")))return "Spared";
    foreach(var n in new[]{"RestDelay","Armed","Slide","RamRest","Dash","DashWait"}){float x1=Get<float>(a,n),x2=Get<float>(copy,n);if(x2<x1-.001f||x2>x1+.0201f)return n+" "+x1+" / "+x2;}
    float wait=Get<float>(a,"Buffer"),waited=Get<float>(copy,"Buffer");if(waited<wait-.001f||waited>wait+.0201f||wait>0&&!F(a,"Buffered").Equals(F(copy,"Buffered")))return "Buffer "+wait+" "+F(a,"Buffered")+" / "+waited+" "+F(copy,"Buffered");
    var x=F(a,"Body");var y=F(copy,"Body");
    if((Get<Vector3>(x,"Rotation")-Get<Vector3>(y,"Rotation")).magnitude>.01f)return "Rotation";
    if(!F(x,"LastZone").Equals(F(y,"LastZone")))return "LastZone";
    if(Mathf.Abs(Get<float>(x,"Support")-Get<float>(y,"Support"))>.004f)return "Support";
    var p=Get<Vector3[]>(x,"Point");var q=Get<Vector3[]>(y,"Point");for(int i=0;i<p.Length;i++)if((p[i]-q[i]).magnitude>.0003f)return "Point"+i+" "+p[i]+" / "+q[i];
    var s=Get<byte[]>(x,"Injury");var t=Get<byte[]>(y,"Injury");for(int i=0;i<s.Length;i++)if(s[i]!=t[i])return "Injury"+i;
    var o=Get<int[]>(a,"Offers");var c=Get<int[]>(copy,"Offers");for(int i=0;i<3;i++)if(o[i]!=c[i])return "Offers";
    return null;
}
var dice=new System.Random(5);
void Random(object m,Array p)
{
    for(int i=0;i<2;i++)
    {
        var me=p.GetValue(i);var to=Vector3.ProjectOnPlane(Get<Vector3>(p.GetValue(1-i),"Position")-Get<Vector3>(me,"Position"),Vector3.up);
        if(to.sqrMagnitude>.01f)Set(me,"Facing",Quaternion.Euler(0,(float)dice.NextDouble()*40-20,0)*to.normalized);
        if(dice.Next(12)==0)Set(me,"Input",Vector2.ClampMagnitude(new Vector2((float)dice.NextDouble()*2-1,(float)dice.NextDouble()*2-.6f),1));
        if(dice.Next(30)==0)Set(me,"GuardHeld",dice.Next(3)==0);
        if(dice.Next(30)==0)Set(me,"SprintHeld",dice.Next(2)==0);
        if(dice.Next(80)==0)Act(m,i,"Dash");
        int r=dice.Next(60);if(r<6)Act(m,i,new[]{"Jab","Hook","Punch","Uppercut","Grip","Release"}[r]);if(r>50)Act(m,i,"Recover");
    }
}
int trips=0,rounds=0;string bad=null;
// Every round with other cards, one for each place.
(object m,Array p) NewCards(){var g=New();foreach(var p in g.p){int all=0;foreach(var (from,to) in new[]{(0,6),(6,11),(11,15),(15,20)})if(dice.Next(4)>0)all|=1<<dice.Next(from,to);Set(p,"Cards",all);ft.GetMethod("ResetCards",flags).Invoke(p,null);}return g;}
var live=NewCards();
for(int i=0;i<5000&&bad==null;i++)
{
    Random(live.m,live.p);tick.Invoke(live.m,null);
    if(i%5==0)for(int k=0;k<2&&bad==null;k++){int size=Trip(live.p.GetValue(k));trips++;if(size!=fighterBytes)bad="size "+size;else bad=Diff(live.p.GetValue(k));}
    if(Phase(live.m)!="Fighting"){rounds++;live=NewCards();}
}
Verify(bad==null,"packed state matches the host in "+trips+" samples of random fighting over "+(rounds+1)+" rounds"+(bad==null?"":" | "+bad));
Verify(stateBytes==470 && fighterBytes==218,"state message is "+stateBytes+" bytes, was 894");
var edge=New();var e=edge.p.GetValue(0);
Set(e,"Teeter",-1f);Set(e,"Position",new Vector3(-7.4f,-2.4f,6.9f));Set(e,"Energy",300f);Set(e,"Stun",100f);Set(e,"Cards",unchecked((int)0x7fffff));Set(e,"Choice",2);Set(e,"Need",30);Set(e,"Progress",29.5f);Set(e,"Velocity",new Vector3(14,-9,-14));
Trip(e);Verify(Diff(e)==null,"extreme values survive packing "+Diff(e));
// ---- Look-ahead: the guest's rerun against what the host really does ----
var load=mt.GetMethod("LoadMotion",flags);var see=mt.GetMethod("Foresee",flags);var clock=mt.GetField("Clock",flags);var order=ft.GetMethod("Order",flags);
var guess=Activator.CreateInstance(mt,true);var gp=(Array)F(guess,"Players");
var packed=Array.CreateInstance(ft,2);packed.SetValue(Activator.CreateInstance(ft,true),0);packed.SetValue(Activator.CreateInstance(ft,true),1);
void Send(Array p){for(int i=0;i<2;i++){var w=new FastBufferWriter(1024,Allocator.Temp);write.Invoke(null,new object[]{w,p.GetValue(i)});var r=new FastBufferReader(w,Allocator.Temp);read.Invoke(null,new object[]{r,packed.GetValue(i)});r.Dispose();w.Dispose();}}
// Returns the worst and mean error in cm when looking `ahead` steps into the future.
(float worst,float mean) Look(Vector3 start,Vector3 rival,int steps,int ahead,Func<int,(Vector2 move,float yaw,bool guard)> plan,bool sprint=false,int dash=0)
{
    var g=New();var a=g.p.GetValue(0);var me=g.p.GetValue(1);Set(me,"Position",start);Set(a,"Position",rival);Set(me,"Energy",140f);
    var truth=new List<Vector3>();var guesses=new Dictionary<int,Vector3>();
    for(int i=0;i<steps;i++)
    {
        var (move,yaw,guard)=plan(i);Set(me,"Input",move);Set(me,"GuardHeld",guard);Set(me,"SprintHeld",sprint);if(dash>0&&i%dash==dash-1)Act(g.m,1,"Dash");Set(me,"Facing",Quaternion.Euler(0,yaw,0)*Vector3.forward);
        tick.Invoke(g.m,null);truth.Add(Get<Vector3>(me,"Position"));
        Send(g.p);load.Invoke(guess,new object[]{F(g.m,"Map"),clock.GetValue(g.m),packed});
        for(int k=1;k<=ahead;k++){var n=plan(i+k);if(dash>0&&(i+k)%dash==dash-1)order.Invoke(gp.GetValue(1),new object[]{Enum.Parse(moveType,"Dash"),null,0});see.Invoke(guess,new object[]{1,n.move,n.yaw,0f,n.guard,sprint});}
        guesses[i+ahead]=Get<Vector3>(gp.GetValue(1),"Position");
    }
    float worst=0,sum=0;int c=0;foreach(var kv in guesses)if(kv.Key<steps){float d=(kv.Value-truth[kv.Key]).magnitude*100;worst=Mathf.Max(worst,d);sum+=d;c++;}
    return (worst,sum/c);
}
string R((float worst,float mean) v)=>" (worst "+v.worst.ToString("0.0")+" cm, mean "+v.mean.ToString("0.0")+" cm)";
var far=new Vector3(-4,0,-4);
Vector2 Zig(int i)=>new Vector2((i/20)%2==0?1:-1,0);
var open=Look(new Vector3(1.6f,0,0),far,200,10,i=>(Zig(i),-90,false));// Without look-ahead a fighter at full pace is about 79 cm behind after 200 ms.
Verify(open.worst<10,"200 ms look-ahead, sharp side to side"+R(open));
var run=Look(new Vector3(4,0,0),far,90,10,i=>(new Vector2(0,1),-90+i*.8f,false));Verify(run.worst<10,"200 ms look-ahead, running and turning"+R(run));
var block=Look(new Vector3(1.6f,0,0),far,120,10,i=>(Zig(i),-90,i%50>20));Verify(block.worst<10,"200 ms look-ahead, raising the guard"+R(block));
var rope=Look(new Vector3(4.5f,0,3.5f),far,120,10,i=>(new Vector2(0,i<70?1:-1),90,false));Verify(rope.worst<12,"200 ms look-ahead, into the ropes and back"+R(rope));
var push=Look(new Vector3(1.8f,0,0),new Vector3(.2f,0,0),100,10,i=>(new Vector2(0,1),-90,false));Verify(push.worst<10,"200 ms look-ahead, walking into the rival"+R(push));
var fast=Look(new Vector3(5,0,0),far,75,15,i=>(new Vector2(0,1),-90+i*.6f,false),true);Verify(fast.worst<10,"300 ms look-ahead, sprinting in a curve"+R(fast));
var hop=Look(new Vector3(1,0,0),far,150,15,i=>(Zig(i),-90,false),false,35);Verify(hop.worst<15,"300 ms look-ahead, quick steps"+R(hop));
var ram=Look(new Vector3(4.5f,0,0),new Vector3(.5f,0,0),60,8,i=>(new Vector2(0,1),-90,false),true);Verify(ram.worst<30,"160 ms look-ahead, sprinting into the rival"+R(ram));
// ---- The look-ahead never decides anything ----
var lone=New();var mine=lone.p.GetValue(1);Set(mine,"Position",new Vector3(6.3f,0,0));Set(mine,"Velocity",new Vector3(4,0,0));Set(mine,"HP",9);
Send(lone.p);load.Invoke(guess,new object[]{F(lone.m,"Map"),clock.GetValue(lone.m),packed});
for(int k=0;k<60;k++)see.Invoke(guess,new object[]{1,new Vector2(0,1),90f,0f,false,false});
var after=gp.GetValue(1);
Verify(Get<Vector3>(after,"Position").y>-.01f && Get<float>(after,"Teeter")>=0,"look-ahead cannot drop a fighter off the edge");
Verify(Get<int>(after,"HP")==9 && ((int[])F(guess,"Score"))[0]==0 && ((int[])F(guess,"Score"))[1]==0,"look-ahead cannot change health or score");
// Every field of both packed fighters, before and after. The look-ahead may only write to its own copy.
string Whole(object o,int deep=0)
{
    var t=new System.Text.StringBuilder();
    foreach(var f in o.GetType().GetFields(BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance).OrderBy(f=>f.Name))
    {
        var v=f.GetValue(o);t.Append(f.Name).Append('=');
        if(v is Array q)foreach(var x in q)t.Append(x is Vector3 w?w.ToString("R"):x).Append(',');
        else if(v is Vector3 w)t.Append(w.ToString("R"));else if(v!=null&&v.GetType()==bt&&deep==0)t.Append(Whole(v,1));else if(v!=null&&(v.GetType().IsValueType||v is string))t.Append(v);
        t.Append(';');
    }
    return t.ToString();
}
Set(packed.GetValue(1),"Swing",.7f);Set(packed.GetValue(1),"SwingSpeed",1f);Set(packed.GetValue(1),"AttackId",3);
string packedBefore=Whole(packed.GetValue(0))+Whole(packed.GetValue(1));load.Invoke(guess,new object[]{F(lone.m,"Map"),0f,packed});
for(int k=0;k<60;k++){if(k==30)order.Invoke(gp.GetValue(1),new object[]{Enum.Parse(moveType,"Hook"),null,0});see.Invoke(guess,new object[]{1,new Vector2(1,1),90f,0f,k>50,false});}
Verify(packedBefore.Length>500 && packedBefore==Whole(packed.GetValue(0))+Whole(packed.GetValue(1)),"look-ahead changes no field of the received state ("+packedBefore.Length+" characters compared)");
var free=ft.GetProperty("FreeToMove",flags);
foreach(var (n,v) in new (string,object)[]{("Grip",1),("Grip",2),("HP",0),("Teeter",-1f)}){var x=New().p.GetValue(1);Set(x,n,v);Verify(!(bool)free.GetValue(x),"no look-ahead with "+n+" "+v);}
foreach(var s in new[]{"Downed","Recovering","Eliminated"}){var x=New().p.GetValue(1);Set(x,"State",Enum.Parse(F(x,"State").GetType(),s));Verify(!(bool)free.GetValue(x),"no look-ahead while "+s);}
{var x=New().p.GetValue(1);Set(x,"Teeter",.5f);Verify((bool)free.GetValue(x),"look-ahead continues while a heel hangs over the rim");}
// ---- Own swings. 300 ms ahead, including the lunge after hitting thin air ----
(float worst,float moved) Swing(string kind,int ahead,Vector3 rival)
{
    var g=New();var a=g.p.GetValue(0);var me=g.p.GetValue(1);Set(me,"Position",new Vector3(1,0,0));Set(a,"Position",rival);
    var truth=new List<Vector3>();var guesses=new Dictionary<int,Vector3>();
    string At(int i)=>kind=="Charged"?(i==20?"PowerDown":i==55?"PowerUp":null):kind=="Overhand"?(i==20?"PowerDown":i==24?"PowerUp":null):i==20?kind:null;
    for(int i=0;i<140;i++)
    {
        Set(me,"Input",Vector2.zero);Set(me,"Facing",Vector3.right);Set(a,"Position",rival);Set(a,"Velocity",Vector3.zero);
        if(At(i)!=null)Act(g.m,1,At(i));
        tick.Invoke(g.m,null);truth.Add(Get<Vector3>(me,"Position"));
        Send(g.p);load.Invoke(guess,new object[]{F(g.m,"Map"),clock.GetValue(g.m),packed});
        for(int k=1;k<=ahead;k++){if(At(i+k)!=null)order.Invoke(gp.GetValue(1),new object[]{Enum.Parse(moveType,At(i+k)),null,0});see.Invoke(guess,new object[]{1,Vector2.zero,90f,0f,false,false});}
        guesses[i+ahead]=Get<Vector3>(gp.GetValue(1),"Position");
    }
    float worst=0;foreach(var kv in guesses)if(kv.Key<140)worst=Mathf.Max(worst,(kv.Value-truth[kv.Key]).magnitude*100);
    return (worst,(truth[139]-truth[0]).magnitude*100);
}
foreach(var kind in new[]{"Jab","Hook","Uppercut","Punch","Overhand","Charged"}){var v=Swing(kind,15,new Vector3(-5,0,-5));Verify(v.worst<12&&v.moved>(kind=="Jab"?3:5),"300 ms look-ahead, missed "+kind+" (worst "+v.worst.ToString("0.0")+" cm of "+v.moved.ToString("0")+" cm lunge)");}
// ---- Near misses. The rival stands or walks around the edge of the reach, 300 ms ahead ----
// missed: worst error in cm when the host says miss. wrong: the look-ahead saw a miss where the host saw a hit. late: a miss it did not see at all.
(float missed,float landed,int misses,int hits,int wrong,int late) Edge(string kind,float yaw,float pitch,Vector3 walk,float[] gaps,Action<object> before=null)
{
    float missed=0,landed=0;int misses=0,hits=0,wrong=0,late=0;string At(int i)=>kind=="Charged"?(i==5?"PowerDown":i==40?"PowerUp":null):kind=="Overhand"?(i==5?"PowerDown":i==9?"PowerUp":null):i==5?kind:null;
    foreach(float gap in gaps)
    {
        var g=New();var a=g.p.GetValue(0);var me=g.p.GetValue(1);var home=new Vector3(-1,0,0);Set(me,"Position",home);var foe=Vector3.zero;bool placed=false;
        var truth=new List<Vector3>();var guesses=new Dictionary<int,(Vector3 at,bool miss)>();int impact=-1;bool hit=false;const int span=100,ahead=15;
        for(int i=0;i<span;i++)
        {
            // Distances count from the reach of this very punch.
            float reach=Get<float>(me,"Swing")>0?(float)F(me,"Radius"):0;if(reach>0&&!placed){placed=true;foe=home+Vector3.right*(reach+gap);}
            Set(me,"Input",Vector2.zero);Set(me,"Facing",Quaternion.Euler(0,90+yaw,0)*Vector3.forward);Set(me,"Pitch",pitch);var pos=placed?foe+walk*(i*.02f):new Vector3(4,0,0);if(impact<0){Set(a,"Position",pos);Set(a,"Velocity",walk);}Set(a,"Stun",0f);Set(a,"HP",100);if(placed&&impact<0)before?.Invoke(a);
            if(At(i)!=null)Act(g.m,1,At(i));
            tick.Invoke(g.m,null);truth.Add(Get<Vector3>(me,"Position"));if(Get<bool>(me,"Impact")){impact=i;hit=F(me,"Outcome").ToString()!="Miss";}
            if(!placed)continue;
            if(impact<0){Set(a,"Position",pos+walk*.02f);Set(a,"Velocity",walk);}Send(g.p);load.Invoke(guess,new object[]{F(g.m,"Map"),clock.GetValue(g.m),packed});bool saw=false;
            for(int k=1;k<=ahead;k++){if(At(i+k)!=null)order.Invoke(gp.GetValue(1),new object[]{Enum.Parse(moveType,At(i+k)),null,0});see.Invoke(guess,new object[]{1,Vector2.zero,90f+yaw,pitch,false,false});if(Get<bool>(gp.GetValue(1),"Impact"))saw=Get<float>(gp.GetValue(1),"Recover")>0;}
            guesses[i+ahead]=(Get<Vector3>(gp.GetValue(1),"Position"),saw);
        }
        if(impact<0){late+=1000;continue;}
        float worst=0;foreach(var kv in guesses)if(kv.Key<span)worst=Mathf.Max(worst,(kv.Value.at-truth[kv.Key]).magnitude*100);
        var seenMiss=guesses.Where(kv=>kv.Key>=impact&&kv.Key-ahead<impact).Select(kv=>kv.Value.miss).ToArray();
        if(hit){hits++;landed=Mathf.Max(landed,worst);if(seenMiss.Any(x=>x))wrong++;}else{misses++;missed=Mathf.Max(missed,worst);if(seenMiss.Any(x=>!x))late++;}
    }
    return (missed,landed,misses,hits,wrong,late);
}
string E((float missed,float landed,int misses,int hits,int wrong,int late) v)=>" (missed "+v.misses+": worst "+v.missed.ToString("0")+" cm, "+v.late+" seen late; landed "+v.hits+": "+v.wrong+" wrongly seen as a miss)";
foreach(var kind in new[]{"Jab","Hook","Uppercut","Punch","Overhand","Charged"})
{
    var v=Edge(kind,0,0,Vector3.zero,Enumerable.Range(-2,14).Select(i=>i*.05f+.02f).ToArray());
    Verify(v.missed<20&&v.misses>3&&v.hits>0&&v.wrong==0,"near miss of a standing rival, "+kind+E(v));
}
{
    (float missed,float landed,int misses,int hits,int wrong,int late) all=default;
    foreach(float turn in new[]{20f,30,36,40,44,48,52,56,60}){var v=Edge("Hook",turn,0,Vector3.zero,new[]{-.3f});all=(Mathf.Max(all.missed,v.missed),0,all.misses+v.misses,all.hits+v.hits,all.wrong+v.wrong,all.late+v.late);}
    Verify(all.late<=1&&all.misses>2&&all.hits>1&&all.wrong==0,"punches past the side of a standing rival, at most one seen late"+E(all));all=default;
    foreach(float up in Enumerable.Range(-15,25).Select(i=>i*5f)){var v=Edge("Hook",0,up,Vector3.zero,new[]{-.3f});all=(Mathf.Max(all.missed,v.missed),0,all.misses+v.misses,all.hits+v.hits,all.wrong+v.wrong,all.late+v.late);}
    // Right at the edge of the head the lean of the swing decides, and the look-ahead does not know that.
    Verify(all.wrong+all.late<=2&&all.misses>5&&all.hits>5,"25 punches from far too high to far too low at a standing rival, at most two unclear"+E(all));all=default;
    foreach(var walk in new[]{Vector3.right*3,Vector3.left*3,Vector3.forward*3,Vector3.back*3}){var v=Edge("Hook",0,0,walk,Enumerable.Range(-6,16).Select(i=>i*.08f).ToArray());all=(Mathf.Max(all.missed,v.missed),0,all.misses+v.misses,all.hits+v.hits,all.wrong+v.wrong,all.late+v.late);}
    // The rival's next step is a guess, so some of these stay open until the host answers.
    Verify(all.wrong==0&&all.misses>10&&all.hits>5,"a walking rival is never wrongly seen as missed"+E(all));
}
{
    // Slow punches lean the head far from where the last host state had it.
    int wrong=0,hits=0,late=0,misses=0;string per="";
    foreach(var kind in new[]{"Hook","Overhand","Charged"}){int w0=wrong;foreach(float up in new[]{-46f,-42,-38,-34,-30,34,40,46,52,58,64})foreach(float turn in new[]{-20f,0,20,34}){var v=Edge(kind,turn,up,Vector3.zero,new[]{-.4f});wrong+=v.wrong;hits+=v.hits;late+=v.late;misses+=v.misses;}per+=" "+kind+" "+(wrong-w0);}
    Verify(wrong<=hits/50&&hits>40,"slow punches at the edge of the body are not wrongly seen as a miss ("+wrong+" of "+hits+" hits:"+per+"; "+late+" of "+misses+" misses seen late)");
    // A rival on the way up. The last host state still has the body on the floor.
    wrong=hits=0;
    foreach(var kind in new[]{"Jab","Punch","Hook","Overhand"})foreach(var fall in new[]{Vector3.right,Vector3.left,Vector3.forward,Vector3.back})foreach(float rise in new[]{.2f,.35f,.5f})
    {
        bool started=false;var v=Edge(kind,0,0,Vector3.zero,new[]{-.5f},a=>{if(started)return;started=true;ft.GetMethod("Unbalance",flags).Invoke(a,new object[]{fall,9f});Set(a,"State",Enum.Parse(F(a,"State").GetType(),"Recovering"));Set(a,"rise",rise);Set(a,"riseLength",.9f);Set(a,"Sprawl",1f);for(int s=0;s<14;s++)bt.GetMethod("Solve",flags).Invoke(F(a,"Body"),new[]{a});});
        wrong+=v.wrong;hits+=v.hits;
    }
    Verify(wrong==0&&hits>10,"hits on a rival who is getting up are not wrongly seen as a miss ("+wrong+" of "+hits+")");
}
{
    // A rival on the floor: lying still, just knocked down, or about to get up. Most misses at a still one are foreseen.
    // The rest pass so close to the body that only the host can tell.
    foreach(var moment in new[]{"lying still","just knocked down","about to get up"})
    {
        int wrong=0,hits=0,late=0,misses=0;float worst=0;
        foreach(var kind in new[]{"Jab","Punch","Hook"})foreach(var fall in new[]{Vector3.right,Vector3.left,Vector3.forward,Vector3.back})foreach(float up in new[]{-10f,0,6,15,45,60})
        {
            bool started=false;var v=Edge(kind,0,up,Vector3.zero,moment=="lying still"?new[]{-.5f,-.2f}:new[]{-.5f},a=>{
                if(!started){started=true;ft.GetMethod("Unbalance",flags).Invoke(a,new object[]{fall,9f});if(moment!="just knocked down"){Set(a,"Sprawl",1f);for(int s=0;s<60;s++)bt.GetMethod("Solve",flags).Invoke(F(a,"Body"),new[]{a});Set(a,"Down",Get<float>(a,"DownDuration")-2);}if(moment=="about to get up")Set(a,"Progress",Get<int>(a,"Need")-2f);}
                if(moment=="about to get up")ft.GetMethod("PressRecover",flags).Invoke(a,null);});
            wrong+=v.wrong;hits+=v.hits;late+=v.late;misses+=v.misses;worst=Mathf.Max(worst,v.missed);
        }
        Verify(wrong==0&&(moment!="lying still"||late<=misses/3&&misses>20&&hits>20),"punches at a rival "+moment+": "+wrong+" of "+hits+" hits wrongly seen as a miss, "+late+" of "+misses+" misses seen late, worst correction "+worst.ToString("0")+" cm");
    }
}
// ---- A click keeps its own aim ----
{
    var g=New();var me=g.p.GetValue(1);Set(g.p.GetValue(0),"Position",new Vector3(-5,0,-5));
    mt.GetMethod("QueueAimed",flags).Invoke(g.m,new object[]{1,Enum.Parse(moveType,"Jab"),new Vector2(-90,5),7});Set(me,"Facing",Quaternion.Euler(0,20,0)*Vector3.forward);Set(me,"Pitch",-30f);tick.Invoke(g.m,null);
    var dir=Get<Vector3>(me,"StrikeDir");Verify(Get<int>(me,"AttackId")==1&&Vector3.Angle(dir,Vector3.left)<.1f&&Mathf.Abs(Get<float>(me,"StrikePitch")-5)<.01f,"a late punch goes where it was clicked");
    Verify(Vector3.Angle(Get<Vector3>(me,"Facing"),Quaternion.Euler(0,20,0)*Vector3.forward)<.1f&&Get<float>(me,"Pitch")==-30f,"the aim of a click does not turn the fighter");
    g=New();me=g.p.GetValue(1);Set(g.p.GetValue(0),"Position",new Vector3(.4f,0,0));Set(me,"Position",new Vector3(1.6f,0,0));
    mt.GetMethod("QueueAimed",flags).Invoke(g.m,new object[]{1,Enum.Parse(moveType,"Grip"),new Vector2(-90,0),8});Set(me,"Facing",Vector3.right);tick.Invoke(g.m,null);
    Verify(Get<int>(me,"Grip")==1,"a late grab reaches where it was clicked");
}
// ---- Every swing carries the number of its click ----
{
    var g=New();var me=g.p.GetValue(1);Set(g.p.GetValue(0),"Position",new Vector3(-5,0,-5));var aimed=mt.GetMethod("QueueAimed",flags);
    void Click(string move,int id)=>aimed.Invoke(g.m,new object[]{1,Enum.Parse(moveType,move),new Vector2(90,0),id});
    Click("Jab",21);tick.Invoke(g.m,null);Verify(Get<int>(me,"Click")==21,"a swing knows its click");
    Click("Hook",22);tick.Invoke(g.m,null);Verify(Get<int>(me,"Click")==21&&Get<int>(me,"AttackId")==1,"a refused click leaves the running swing alone");
    for(int i=0;i<60&&Get<float>(me,"Swing")>.1f;i++){Set(me,"Recover",0f);tick.Invoke(g.m,null);}Set(me,"Recover",0f);Click("Jab",23);tick.Invoke(g.m,null);bool waits=Get<float>(me,"Buffer")>0&&Get<int>(me,"BufferClick")==23;
    Send(g.p);load.Invoke(guess,new object[]{F(g.m,"Map"),0f,packed});for(int i=0;i<10;i++)see.Invoke(guess,new object[]{1,Vector2.zero,90f,0f,false,false});
    for(int i=0;i<10;i++){Set(me,"Recover",0f);tick.Invoke(g.m,null);}
    Verify(waits&&Get<int>(me,"Click")==23&&Get<int>(gp.GetValue(1),"Click")==23,"a click that waits for the arm keeps its number, on the host and in the look-ahead");
}
// ---- Playback delay of the rival ----
{
    var pt=asm.GetType("OneArmOpen.PlaybackClock");var hear=pt.GetMethod("Hear",flags);var advance=pt.GetMethod("Advance",flags);
    // 60 fps screen, 50 updates per second. Everything sent during the stall arrives at its end.
    (float peak,float slow,float back,float usual) Line(double stallAt,double stall,double slower,double drain=0,double again=0)
    {
        var line=Activator.CreateInstance(pt,true);var rng=new System.Random(3);var queue=new List<(double at,double time)>();
        for(int i=0;i<1500;i++){double t=i*.02,at=t+.05+rng.NextDouble()*.005+(t>8?slower:0);if(at>stallAt&&at<stallAt+stall)at=Math.Max(at,stallAt+stall+(at-stallAt)/stall*drain);if(again>0&&at>stallAt+stall+.3&&at<stallAt+stall+.3+again)at=stallAt+stall+.3+again;queue.Add((at,t));}
        double last=0;float peak=0,slow=0,back=0,usual=0;int next=0;
        for(int f=0;f<1740;f++)
        {
            double now=f/60d;while(next<queue.Count&&queue[next].at<=now){hear.Invoke(line,new object[]{now,queue[next].time,f});next++;}
            if(next==0)continue;
            double shownAt=(double)advance.Invoke(line,new object[]{now,1/60f});float delay=(float)(double)F(line,"Delay");
            if(f==400)usual=delay;
            if(f>400){back=Mathf.Max(back,(float)(last-shownAt));peak=Mathf.Max(peak,delay-usual);if(delay-usual>.1f)slow+=1/60f;}
            last=shownAt;
        }
        return (peak,slow,back,usual);
    }
    // Share of frames in which the screen has run past the newest update, with a host that draws slowly.
    float Dry(double hostFps)
    {
        var line=Activator.CreateInstance(pt,true);var queue=new List<(double at,double time)>();
        for(int i=0;i<1500;i++){double t=i*.02;queue.Add((Math.Ceiling(t*hostFps)/hostFps+.05,t));}
        int next=0,dry=0,all=0;double newest=0;
        for(int f=0;f<1700;f++){double now=f/60d+.003;while(next<queue.Count&&queue[next].at<=now){newest=queue[next].time;hear.Invoke(line,new object[]{now,newest,f});next++;}
            if(next==0)continue;double at=(double)advance.Invoke(line,new object[]{now,1/60f});if(f>300){all++;if(at>newest)dry++;}}
        return 100f*dry/all;
    }
    float d30=Dry(30),d24=Dry(24),d60=Dry(60);Verify(d30<25&&d24<25&&d60<25,"a host drawing slowly still leaves the rival smooth (past the newest update in "+d60.ToString("0")+"% of frames at 60 fps, "+d30.ToString("0")+"% at 30, "+d24.ToString("0")+"% at 24)");
    float b150=Dry(1/.15),b120=Dry(1/.12);Verify(b150<25&&b120<25,"a line that always delivers in bunches still leaves the rival smooth (past the newest update in "+b120.ToString("0")+"% of frames at 120 ms, "+b150.ToString("0")+"% at 150 ms)");
    string Q((float peak,float slow,float back,float usual) v)=>" (at most "+(v.peak*1000).ToString("0")+" ms extra, above 100 ms for "+v.slow.ToString("0.0")+" s)";
    var one=Line(12,.8,0);Verify(one.peak<.1f&&one.back<=0,"a 0.8 s stall adds no lasting delay to the rival"+Q(one));
    var two=Line(12,.3,0);Verify(two.peak<.1f&&two.back<=0,"a 0.3 s stall adds no lasting delay to the rival"+Q(two));
    foreach(var (stall,drain) in new[]{(.3,.017),(.5,.034),(.8,.017),(.8,.05),(1.2,.034),(1.2,.1),(2.0,.05),(2.0,.4)}){var v=Line(12,stall,0,drain);Verify(v.peak<.1f&&v.back<=0,"a "+stall+" s stall whose backlog arrives over "+(drain*1000).ToString("0")+" ms adds no lasting delay"+Q(v));}
    foreach(double again in new[]{.7,.9}){var v=Line(12,.5,0,0,again);Verify(v.peak<.1f&&v.back<=0,"a second pause of "+again+" s right after a first adds no lasting delay"+Q(v));}
    // Backlogs that come in unevenly, as one queue in order. Each number is a share of the pile that has arrived after that frame.
    (float peak,float back) Pile(double stall,double[] cuts,double drain,double slower,int seed)
    {
        var line=Activator.CreateInstance(pt,true);var rng=new System.Random(seed);var queue=new List<(double at,double time)>();double end=6+stall+drain;
        for(int i=0;i<600;i++){double t=i*.02,at=t+.05+rng.NextDouble()*.005+(t>6?slower:0);if(at>6&&at<end){double u=(at-6)/(end-6);int g=0;while(g<cuts.Length&&u>cuts[g])g++;at=Math.Max(at,6+stall+g*drain/cuts.Length);}if(queue.Count>0)at=Math.Max(at,queue[queue.Count-1].at);queue.Add((at,t));}
        double last=0,peak=0,back=0,usual=0;int next=0;
        for(int f=0;f<700;f++){double now=f/60d;while(next<queue.Count&&queue[next].at<=now){hear.Invoke(line,new object[]{now,queue[next].time,f});next++;}if(next==0)continue;
            double shownAt=(double)advance.Invoke(line,new object[]{now,1/60f}),delay=(double)F(line,"Delay");if(f==330)usual=delay;if(f>330){peak=Math.Max(peak,delay-usual);back=Math.Max(back,last-shownAt);}last=shownAt;}
        return ((float)(peak-slower),(float)back);
    }
    var known=Pile(1.2,new[]{1/63d,2/63d,36/63d},.05,0,3);Verify(known.peak<.05f&&known.back<=0,"a backlog of 1, 1, 34 and 27 updates per frame after 1.2 s adds no lasting delay ("+(known.peak*1000).ToString("0")+" ms extra)");
    foreach(double drain in new[]{.05,.1,.2,.4,.6})
    {
        int bad=0;float worst=0;var rng=new System.Random(77);const int tries=60;
        for(int z=0;z<tries;z++){var cuts=new double[Math.Max(2,(int)Math.Round(drain*60))];for(int c=0;c<cuts.Length;c++){double u=rng.NextDouble();cuts[c]=z%3==0?u:z%3==1?u*u*u:1-u*u*u;}Array.Sort(cuts);
            var v=Pile(new[]{.3,.5,.8,1.2,2.0}[z%5],cuts,drain,z%4==3?.15:0,z);if(v.peak>.05f||v.back>0)bad++;worst=Mathf.Max(worst,v.peak);}
        Verify(bad==0,tries+" uneven backlogs over "+(drain*1000).ToString("0")+" ms add no lasting delay ("+bad+" did, at most "+(worst*1000).ToString("0")+" ms extra)");
    }
    var fall=Line(99,0,-.04);Verify(fall.peak<.02f&&fall.back<=0,"a line that gets faster never makes the rival jump back"+Q(fall));
    var line2=Line(99,0,.15);Verify(line2.peak>.12f&&line2.peak<.2f&&line2.back<=0,"a line that really gets 150 ms slower is followed without going back in time"+Q(line2));
}
// ---- Practice after an online match starts clean ----
{
    var holder=new GameObject("check"){hideFlags=HideFlags.HideAndDontSave};
    try
    {
        var g=holder.AddComponent(game);object future=F(g,"future");var ahead=((Array)F(future,"Players")).GetValue(1);var seenFighter=((Array)F(g,"view")).GetValue(0);
        Set(ahead,"Guard",true);Set(ahead,"Velocity",Vector3.right*3);Set(g,"foreseeing",true);Set(g,"hosting",true);
        Verify(!(bool)F(g,"OwnGuard")&&((Vector3)F(g,"OwnVelocity"))==Get<Vector3>(seenFighter,"Velocity"),"a host never uses the guest's look-ahead");
        Set(g,"hosting",false);Verify((bool)F(g,"OwnGuard"),"a guest does use it");
        game.GetMethod("ResetSync",flags).Invoke(g,null);Verify(!(bool)F(g,"foreseeing")&&!(bool)F(g,"OwnGuard"),"a new session forgets the old look-ahead");
    }
    finally{UnityEngine.Object.DestroyImmediate(holder);}
}
// ---- Cost ----
Send(live.p);var sw=System.Diagnostics.Stopwatch.StartNew();
var loadArgs=new object[]{F(live.m,"Map"),0f,packed};var seeArgs=new object[]{1,new Vector2(1,0),-90f,0f,false,false};
for(int i=0;i<2000;i++){load.Invoke(guess,loadArgs);for(int k=0;k<12;k++)see.Invoke(guess,seeArgs);}
results.Add("INFO look-ahead of 12 steps costs "+(sw.Elapsed.TotalMilliseconds*1000/2000).ToString("0")+" µs including reflection");
return results.Count(r=>r.StartsWith("PASS"))+" passed\n"+string.Join("\n",results);
