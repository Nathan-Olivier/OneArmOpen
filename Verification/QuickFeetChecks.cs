using System; using System.Linq; using System.Reflection; using System.Collections.Generic; using UnityEngine;
// Editor check for v0.8.2: sprint, shoulder ram, quick step, remembered clicks, hits and falls. Simulated inputs.
const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance|BindingFlags.Static;
var results=new List<string>(); int bad=0;
void Check(bool ok,string text){if(!ok)bad++;results.Add((ok?"PASS ":"FAILED ")+text);}
var asm=typeof(OneArmOpen.RingGame).Assembly; var mt=asm.GetType("OneArmOpen.RingMatch"); var ft=mt.GetNestedType("Fighter",BindingFlags.NonPublic);
var moveType=mt.GetNestedType("Move",BindingFlags.NonPublic);
object F(object o,string n){var f=o.GetType().GetField(n,flags);return f!=null?f.GetValue(o):o.GetType().GetProperty(n,flags).GetValue(o);}
void Set(object o,string n,object v){var f=o.GetType().GetField(n,flags);if(f!=null)f.SetValue(o,v);else o.GetType().GetProperty(n,flags).SetValue(o,v);}
T Get<T>(object o,string n)=>(T)F(o,n);
var tick=mt.GetMethod("Tick",flags);
object m=null,a=null,b=null;
void Go(int n){for(int i=0;i<n;i++)tick.Invoke(m,null);}
string Phase()=>F(m,"Phase").ToString();
void Act(int who,string move)=>mt.GetMethod("Queue",flags).Invoke(m,new object[]{who,Enum.Parse(moveType,move)});
void New(float gap=1.38f)
{
    m=Activator.CreateInstance(mt,true);mt.GetMethod("Begin",flags).Invoke(m,null);
    while(Phase()!="Fighting")Go(1);
    var p=(Array)F(m,"Players");a=p.GetValue(0);b=p.GetValue(1);
    Set(a,"Position",new Vector3(-gap/2,0,0));Set(b,"Position",new Vector3(gap/2,0,0));
}
string Kind()=>F(a,"Kind").ToString();
Vector3 Pos(object p)=>Get<Vector3>(p,"Position");
Vector3 Vel(object p){var v=Get<Vector3>(p,"Velocity");v.y=0;return v;}
float En(object p)=>Get<float>(p,"Energy");
string St(object p)=>F(p,"State").ToString();
string N(float v)=>v.ToString("0.00",System.Globalization.CultureInfo.InvariantCulture);
Vector3[] Pts(object p)=>Get<Vector3[]>(F(p,"Body"),"Point");
void Run(object p,bool on=true){Set(p,"SprintHeld",on);Set(p,"Input",on?Vector2.up:Vector2.zero);}

// Walking and sprinting
New(9);Set(a,"Input",Vector2.up);Go(20);float walk=Vel(a).magnitude;float before=En(a);Go(10);
Check(walk>4.9f&&walk<5.9f&&En(a)==before,"walking pace "+N(walk)+" m/s and free");
var at=Pos(a);Set(a,"Input",Vector2.zero);int stop=0;while(Vel(a).magnitude>.15f&&stop<99){Go(1);stop++;}
Check(stop<=13&&(Pos(a)-at).magnitude<.6f,"stops in "+stop*20+" ms and "+N((Pos(a)-at).magnitude)+" m");
New(10);Run(a);Go(25);float sprint=Vel(a).magnitude;before=En(a);Go(10);float used=before-En(a);
Check(sprint>walk+1.5f&&used>2&&used<6,"sprint "+N(sprint)+" m/s, "+N(used*5)+" stamina a second");
New(9);Run(a);Set(a,"Input",Vector2.down);Go(20);Check(!Get<bool>(a,"Sprinting"),"no sprint backwards");
New(9);Run(a);Set(a,"GuardHeld",true);Go(20);Check(!Get<bool>(a,"Sprinting")&&Get<bool>(a,"Guard"),"the guard ends a sprint");
New(9);Set(a,"Energy",8f);Set(a,"RestDelay",9f);Run(a);Go(10);Check(!Get<bool>(a,"Sprinting"),"too tired to start a sprint");
New(12);Set(a,"Position",new Vector3(-6,0,3));Set(a,"Energy",13f);Set(a,"RestDelay",9f);Run(a);int ran=0;for(int i=0;i<80;i++){Go(1);if(Get<bool>(a,"Sprinting"))ran++;}
Check(ran>25&&ran<45&&En(a)>=0,"a sprint ends when the stamina is gone, after "+ran*20+" ms");

// Shoulder ram
New(5);Run(a);string was="";int n=0;while(Get<int>(b,"HitCount")==0&&n++<90)Go(1);
Check(Get<int>(b,"HP")==145&&St(b)=="Staggered"&&Vel(b).x>2&&Get<float>(a,"Recover")>0&&!Get<bool>(a,"Sprinting"),"a ram staggers and pushes the rival "+St(b)+" "+N(Vel(b).x));
Run(a,false);Go(60);Check(Get<int>(b,"HitCount")==1,"one ram, one hit");
New(5);Set(b,"GuardHeld",true);Run(a);n=0;while(Get<int>(b,"HitCount")==0&&n++<90)Go(1);
Check(Get<int>(b,"HP")==150&&St(b)=="Standing"&&Vel(a).x<0&&Get<float>(a,"Recover")>.3f,"a guard stops a ram and throws the runner back");
New(5);Set(a,"Input",Vector2.up);Go(60);Check(Get<int>(b,"HitCount")==0,"walking into the rival is no ram");
New(8);Run(a);Run(b);n=0;while(Get<int>(b,"HitCount")==0&&n++<90)Go(1);
Check(Get<int>(a,"HP")==Get<int>(b,"HP")&&St(a)==St(b)&&Mathf.Abs(Vel(a).x+Vel(b).x)<.01f&&Mathf.Abs(Pos(a).x+Pos(b).x)<.01f,"running into each other favours nobody: "+St(a)+" "+Get<int>(a,"HP")+" / "+St(b)+" "+Get<int>(b,"HP"));

// Quick step
New(6);Set(a,"Input",Vector2.right);Set(a,"Velocity",Vector3.zero);at=Pos(a);before=En(a);Act(0,"Dash");Go(8);
Check(Mathf.Abs(Pos(a).z-at.z)>1.1f&&Mathf.Abs(Pos(a).z-at.z)<1.7f&&Mathf.Abs(before-En(a)-18)<.01f,"a quick step goes "+N(Mathf.Abs(Pos(a).z-at.z))+" m sideways for 18 stamina");
Go(4);Act(0,"Dash");Go(1);Check(Get<float>(a,"Dash")==0,"no second step straight away");Go(24);Act(0,"Dash");Go(1);Check(Get<float>(a,"Dash")>0,"but soon after");
New(6);at=Pos(a);Act(0,"Dash");Go(8);Check(Pos(a).x<at.x-1,"without a direction it goes back");
New();Act(1,"Punch");Go(5);Set(a,"Input",Vector2.right);Act(0,"Dash");Go(12);Check(Get<int>(a,"HP")==150&&F(b,"Outcome").ToString()=="Miss","a step to the side at the right time avoids a punch");
New();Act(1,"Punch");Go(8);Set(a,"Input",Vector2.right);Act(0,"Dash");Go(12);Check(Get<int>(a,"HP")<150,"too late is too late");
New();Set(a,"State",Enum.Parse(F(a,"State").GetType(),"Downed"));Set(a,"Need",20);Set(a,"Down",6f);at=Pos(a);Act(0,"Dash");Go(5);Check(Get<float>(a,"Dash")==0,"no quick step from the floor");
New();Act(0,"Punch");Go(3);Act(0,"Dash");Go(1);Check(Get<float>(a,"Dash")==0,"no quick step out of a punch that is still on its way");
New();Act(0,"Punch");Go(12);Act(0,"Dash");Go(1);Check(F(a,"Outcome").ToString()=="Clean"&&Get<float>(a,"Dash")>0,"a landed punch can be cut short by a step");
New(9);Act(0,"Punch");Go(10);Act(0,"Dash");Go(1);Check(F(a,"Outcome").ToString()=="Miss"&&Get<float>(a,"Dash")==0,"a missed one cannot");

// Clicks
New();Set(a,"Recover",.3f);Act(0,"Auto");Go(5);int early=Get<int>(a,"AttackId");Go(14);Check(early==0&&Get<int>(a,"AttackId")==1,"a click while dazed comes out as soon as the arm is free");
New(3);Set(a,"Recover",.3f);Act(0,"Jab");Go(2);Act(0,"Hook");Go(18);Check(Get<int>(a,"AttackId")==1&&F(a,"Kind").ToString()=="Hook","the newest click counts");
New(3);Set(a,"Recover",1f);Act(0,"Jab");Go(90);Check(Get<int>(a,"AttackId")==0,"an old click is forgotten");
New();Set(a,"GuardHeld",true);Go(5);Set(a,"GuardHeld",false);Act(0,"Auto");Go(1);Check(Get<int>(a,"AttackId")==1,"the punch leaves in the step in which the guard drops");
New(3);Act(0,"Punch");Go(18);Check(Get<float>(a,"Recover")==0&&Get<float>(a,"Open")>0,"360 ms after starting a straight at thin air the feet obey again, and the opening is still there");
New(3);Act(0,"Punch");int free=0;Go(1);while(free<90&&!((bool)F(a,"ReadyHand")&&Get<float>(a,"Swing")<=0)){Go(1);free++;}
Check(free<=28,"and the arm after "+free*20+" ms");

// Hits: the body moves first, whoever walks in is stopped
New();Go(6);var rest=Pts(b)[0]-Pts(b)[4];Act(0,"Punch");Go(9);float ahead=0;for(int i=0;i<8;i++){Go(1);ahead=Mathf.Max(ahead,(Pts(b)[0]-Pts(b)[4]).x-rest.x);}
Check(ahead>.15f,"a hit throws the head "+N(ahead)+" m ahead of the hips");
New(1.6f);Set(b,"Input",Vector2.up);Set(b,"Velocity",Vector3.left*5);Act(0,"Punch");Go(10);Set(b,"Input",Vector2.zero);Check(Vel(b).x>1,"walking into a straight still throws you back "+N(Vel(b).x));
var drop=new List<int>();
foreach(int zone in new[]{0,3,10})
{
    New(3);Go(5);Set(F(b,"Body"),"LastZone",zone);ft.GetMethod("Unbalance",flags).Invoke(b,new object[]{Vector3.right,6.6f});
    int t=0;bool fine=true;while(Pts(b)[2].y>.4f&&t<100){Go(1);t++;foreach(var q in Pts(b))fine&=float.IsFinite(q.x)&&q.magnitude<3&&q.y>-.01f;}
    drop.Add(t);Check(fine&&t>8&&t<40,"hit on "+(zone==0?"the head":zone==3?"the belly":"a leg")+": on the floor after "+t*20+" ms");
    Set(b,"RecoverHeld",true);n=0;while(St(b)!="StandingAgain"&&n++<200)Go(1);Go(25);
    Check(St(b)=="StandingAgain"&&Pts(b)[0].y>1.35f,"and back on both feet, head at "+N(Pts(b)[0].y)+" m");
}
// v0.8.3: a rival on the floor, on guard or in your hand is not a sledge
void Floor(object p){ft.GetMethod("Topple",flags).Invoke(p,new object[]{Vector3.zero,0f});}
int[] Shoves(bool sprint,int dash,int fights)
{
    // Knocked down at a random place, the other one runs straight at it from a random side.
    var dice=new System.Random(83);int gone=0,moved=0;
    for(int f=0;f<fights;f++)
    {
        New(3);float bx=(float)dice.NextDouble()*11f-5.5f,bz=(float)dice.NextDouble()*11f-5.5f,turn=(float)dice.NextDouble()*6.283f;
        var spot=new Vector3(bx,0,bz);var from=spot+new Vector3(Mathf.Cos(turn),0,Mathf.Sin(turn))*2.2f;from.x=Mathf.Clamp(from.x,-6f,6f);from.z=Mathf.Clamp(from.z,-6f,6f);
        Set(a,"Position",from);Set(b,"Position",spot);Floor(b);var start=Pos(b);
        for(int i=0;i<150&&Phase()=="Fighting"&&(bool)F(b,"Floored");i++)
        {
            Set(a,"Facing",Vector3.ProjectOnPlane(Pos(b)-Pos(a),Vector3.up).normalized);Set(a,"Input",Vector2.up);Set(a,"SprintHeld",sprint);
            if(dash>0&&i%dash==10)Act(0,"Dash");Go(1);
        }
        var by=Pos(b)-start;by.y=0;if(by.magnitude>.8f)moved++;if(Phase()!="Fighting"&&F(b,"Cause").ToString()=="RingOut")gone++;
    }
    return new[]{gone,moved};
}
foreach(var way in new[]{("walking",false,0),("sprinting",true,0),("quick steps",false,30),("sprint and quick steps",true,30)})
{
    var r=Shoves(way.Item2,way.Item3,60);Check(r[0]==0&&r[1]<=3,way.Item1+" at a floored rival, 60 times: "+r[0]+" pushed out of the ring, "+r[1]+" moved more than 0.8 m");
}
foreach(bool guard in new[]{false,true})
{
    New(.9f);Set(b,"GuardHeld",guard);Go(5);at=Pos(b);Run(a);Go(75);float carried=(Pos(b)-at).magnitude;
    Check(carried<.35f,"sprinting from touching distance moves a "+(guard?"guarding":"standing")+" rival "+N(carried)+" m");
}
New(.95f);Go(5);at=Pos(b);Set(a,"Input",Vector2.up);Act(0,"Dash");Go(20);Check((Pos(b)-at).magnitude<.35f,"a quick step into somebody moves them "+N((Pos(b)-at).magnitude)+" m");

// Held: only being dragged or swung around takes the feet away
int Held(Action<int> each)
{
    New(1.1f);Act(0,"Grip");Go(3);if(Get<int>(a,"Grip")!=1)return -1;int t=0;
    while(t<90&&!(bool)F(b,"Floored")&&Get<int>(a,"Grip")==1){each(t);Go(1);t++;}return (bool)F(b,"Floored")?t:0;
}
int own=Held(t=>Set(b,"Input",Vector2.down));Check(own==0,"a held fighter who walks away does not fall by itself ("+own*20+" ms)");
foreach(float side in new[]{-1f,1f}){int round=Held(t=>{var d=Pos(b)-Pos(a);d.y=0;Set(a,"Facing",d.normalized);Set(b,"Facing",-d.normalized);Set(b,"Input",new Vector2(side,-1).normalized);});Check(round==0,"walking away to the "+(side<0?"left":"right")+" while the holder only looks, it stays up ("+round*20+" ms)");}
foreach(var (name,pull) in new (string,Action<int>)[]{
    ("dragged backwards while pulling the other way",t=>{Set(a,"Input",Vector2.down);Set(b,"Input",Vector2.down);}),
    ("swung around while pulling away",t=>{var d=Quaternion.Euler(0,t*4,0)*Vector3.right;Set(a,"Facing",d);Set(b,"Facing",-d);Set(b,"Input",Vector2.down);})})
{int hauled=Held(pull);Check(hauled>0,name+", it falls after "+hauled*20+" ms");}

// A quick step and a punch in the same step
foreach(bool first in new[]{true,false})
{
    New(3.4f);Set(a,"Input",Vector2.up);Go(2);if(first){Act(0,"Dash");Act(0,"Auto");}else{Act(0,"Auto");Act(0,"Dash");}Go(1);bool stepped=Get<float>(a,"Dash")>0;Go(14);
    Check(stepped&&Get<int>(a,"AttackId")==1,"quick step and punch together, "+(first?"step":"punch")+" first: both happen");
}

New(3.4f);Go(2);Act(0,"Dash");Act(0,"Auto");Act(0,"Grip");Go(60);Act(0,"Dash");Go(60);Check(Get<int>(a,"AttackId")==0,"a punch that was replaced by a grab does not come out at a later quick step");

// The look-ahead knows how the last punch ended
New(9);Act(0,"Punch");Go(11);var copy=Activator.CreateInstance(mt,true);mt.GetMethod("LoadMotion",flags).Invoke(copy,new object[]{F(m,"Map"),0f,F(m,"Players")});
var ghost=((Array)F(copy,"Players")).GetValue(0);Check(F(a,"Outcome").ToString()=="Miss"&&F(ghost,"Outcome").ToString()=="Miss","the look-ahead knows about a missed punch");

// The practice opponent
var game=System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(OneArmOpen.RingGame));
var think=typeof(OneArmOpen.RingGame).GetMethod("SparFight",flags);
int[] Spar(string map,float seconds)
{
    New(6);Set(m,"Map",Enum.Parse(F(m,"Map").GetType(),map));typeof(OneArmOpen.RingGame).GetField("match",flags).SetValue(game,m);
    int dazed=-999,thrown=0,out_=0,rams=0,runs=0,hits=0,fights=0;bool was=false;int seen=0;
    for(int i=0;i<seconds*50;i++)
    {
        if(Phase()!="Fighting"||i%600==599)
        {
            if(F(b,"Cause").ToString()=="RingOut"){if(i-dazed<90)thrown++;else out_++;}fights++;
            New(4);Set(m,"Map",Enum.Parse(F(m,"Map").GetType(),map));typeof(OneArmOpen.RingGame).GetField("match",flags).SetValue(game,m);
            if(map=="Roof"){Set(a,"Position",new Vector3(-3,0,.3f));Set(b,"Position",new Vector3(3,0,.9f));}seen=0;was=false;
        }
        var d=Pos(a)-Pos(b);d.y=0;Set(b,"Facing",d.normalized);Set(a,"Facing",-d.normalized);
        // The player backs away and stands still in turns, so that there is something to run at.
        Set(a,"Input",i%200<90?new Vector2(.5f,-1):Vector2.zero);
        if(Mathf.Max(Mathf.Abs(Pos(a).x),Mathf.Abs(Pos(a).z))>5.2f)Set(a,"Position",new Vector3(-Mathf.Sign(Pos(b).x)*3f,0,0));
        think.Invoke(game,new object[]{b,a,d});Go(1);
        if(St(b)=="Staggered")dazed=i;bool now=(bool)F(b,"Sprinting");if(now&&!was)runs++;was=now;
        int hit=Get<int>(a,"HitCount");if(hit!=seen){if(F(a,"HitKind").ToString()=="Running"){if(Get<float>(b,"Swing")<=0)rams++;else hits++;}seen=hit;}
    }
    return new[]{out_,runs,rams,hits,fights,thrown};
}
UnityEngine.Random.InitState(83);
var open=Spar("Ring",240);Check(open[2]>0&&open[3]>0,"practice opponent, 4 minutes: "+open[1]+" sprints, "+open[2]+" rams, "+open[3]+" running punches");
int stuck=0;for(int f=0;f<150;f++)
{
    // You back away and then stand still: it must not run on the spot.
    New(4+f%5*.3f);typeof(OneArmOpen.RingGame).GetField("match",flags).SetValue(game,m);typeof(OneArmOpen.RingGame).GetField("botRun",flags).SetValue(game,false);typeof(OneArmOpen.RingGame).GetField("botDelay",flags).SetValue(game,9f);int close=0,most=0;
    for(int i=0;i<220&&Phase()=="Fighting";i++){var d=Pos(a)-Pos(b);d.y=0;Set(b,"Facing",d.normalized);Set(a,"Facing",-d.normalized);Set(a,"Input",i<20+f%40?Vector2.down:Vector2.zero);think.Invoke(game,new object[]{b,a,d});Go(1);
        close=(bool)F(b,"Sprinting")&&Vel(b).magnitude<1&&(Pos(a)-Pos(b)).magnitude<1.3f?close+1:0;most=Mathf.Max(most,close);}
    if(most>25)stuck++;
}
Check(stuck==0,"it ran on the spot in "+stuck+" of 150 fights");
var roof=Spar("Roof",240);Check(roof[1]==0&&roof[0]==0,"on the rooftop it does not sprint and walks off the edge "+roof[0]+" times in "+roof[4]+" fights, and "+roof[5]+" times after its own missed heavy punch");
return (bad==0?"ALL PASS ":bad+" FAILED ")+results.Count+"\n"+string.Join("\n",results);
