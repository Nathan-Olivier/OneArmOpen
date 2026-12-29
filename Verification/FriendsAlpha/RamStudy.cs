// Editor study for v0.12.0, not a pass or fail check: sprinting at a rival who just got up, or at one who stands ready, for 5 seconds.
using System; using System.Linq; using System.Reflection; using System.Collections.Generic; using UnityEngine;
// Editor check for v0.11.0: throws that lead to something, two throws at once, and the ways out of the ring. Simulated inputs.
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

New(9);Set(a,"Input",Vector2.up);Go(20);float walk=Vel(a).magnitude;
New(10);Run(a);Go(25);float sprint=Vel(a).magnitude;
var perk=asm.GetType("OneArmOpen.Perk"); var slotType=asm.GetType("OneArmOpen.Slot"); var loadout=asm.GetType("OneArmOpen.Loadout"); var now=(OneArmOpen.CombatRules)typeof(OneArmOpen.CombatRules).GetField("Now",flags).GetValue(null); var deck=now.cards;
object L(string n,params object[] with)=>loadout.GetMethod(n,flags).Invoke(null,with);
int Id(string n)=>(int)Enum.Parse(perk,n);
void Deal(object p,params string[] cards){int all=0;foreach(var c in cards)all|=1<<Id(c);Set(p,"Cards",all);ft.GetMethod("ResetCards",flags).Invoke(p,null);Set(p,"HP",Get<int>(p,"MaxHP"));Set(p,"Energy",Get<float>(p,"MaxStamina"));}
int HP(object p)=>Get<int>(p,"HP");
void Fight(string mine,string theirs,float gap=1.38f){New(gap);if(mine!="")Deal(a,mine.Split(','));if(theirs!="")Deal(b,theirs.Split(','));}
int Hurt(string mine,string theirs,string move,int steps=16){Fight(mine,theirs);int hp=HP(b);Act(0,move);Go(steps);return hp-HP(b);}
void Charge(int steps){Act(0,"PowerDown");Go(steps);Act(0,"PowerUp");}
void Miss(string move){Set(b,"Position",new Vector3(4,0,4));Act(0,move);Go(20);}
float Flight(string mine,string theirs,string move){Fight(mine,theirs);Act(0,move);float top=0;for(int i=0;i<24;i++){Go(1);top=Mathf.Max(top,Vel(b).x);}return top;}
void Arena(string map)=>Set(m,"Map",Enum.Parse(F(m,"Map").GetType(),map));
var down=(OneArmOpen.KnockdownRules)F(a,"Rules");
// Throws
void Throw(string mine,string theirs,float turn){Fight(mine,theirs);Act(0,"Grip");Go(3);Set(a,"TurnRate",turn);Act(0,"Release");Go(1);}
Throw("","",300);float open=Get<float>(b,"Open"),daze=Get<float>(b,"Recover");Check(open>.3f&&open<=down.heavyThrowOpen&&daze>0&&daze<open&&St(b)!="Downed"&&HP(b)==150,"a throw leaves the rival open for "+N(open)+" s and unable to act for "+N(daze)+" s, without damage");
int hp=HP(b);for(int i=0;i<40&&HP(b)==hp;i++){var to=(Pos(b)-Pos(a));to.y=0;Set(a,"Facing",to.normalized);Set(a,"Input",Vector2.up);if(to.magnitude<1.9f)Act(0,"Punch");Go(1);}Check(hp-HP(b)>now.straight.damage,"a punch right after it counts as a counter, "+(hp-HP(b))+" damage");
Throw("","",0);Check(Get<float>(b,"Open")<=0&&Get<float>(b,"Recover")<=0,"just letting go opens nobody");
Throw("","Concrete",300);Check(Get<float>(b,"Open")<=0,"Concrete Shoes keep their balance");
Fight("","");Act(0,"Grip");Go(3);Set(a,"TurnRate",300f);Set(b,"Immune",1f);Act(0,"Release");Go(1);Check(Get<float>(b,"Recover")<=0,"a rival who just got up is not dazed");
Fight("","");int locked=0,most=0,throws=0;for(int i=0;i<900;i++){if(Get<int>(a,"Grip")==1){Set(a,"TurnRate",300f);Act(0,"Release");throws++;}else Act(0,"Grip");Set(a,"Energy",160f);Set(a,"Position",Pos(b)+Vector3.left*1.3f);Set(a,"Facing",Vector3.right);if(St(b)=="Downed")Set(b,"State",Enum.ToObject(F(b,"State").GetType(),0));Go(1);if(Get<float>(b,"Recover")>0)locked++;else locked=0;most=Mathf.Max(most,locked);}
Check(most*.02f<.7f&&throws>5,"throwing again and again for 18 s: "+throws+" throws, never helpless for more than "+N(most*.02f)+" s");
foreach(string cards in new[]{"","Jack","OpenHand"}){Fight(cards,cards);Act(0,"Grip");Act(1,"Grip");Go(3);foreach(var p in new[]{a,b}){Set(p,"TurnRate",400f);Set(p,"Stun",60f);}Act(0,"Release");Act(1,"Release");Go(1);
Check(St(a)==St(b)&&HP(a)==HP(b)&&Mathf.Abs(Vel(a).magnitude-Vel(b).magnitude)<.02f&&Mathf.Abs(Get<float>(a,"Open")-Get<float>(b,"Open"))<.001f&&Vel(a).magnitude>.5f,"two throws at once, "+(cards==""?"no cards":cards)+": both "+St(a)+", "+N(Vel(a).magnitude)+" and "+N(Vel(b).magnitude)+" m/s");}
// Out of the ring
New();Arena("Roof");Set(a,"Position",new Vector3(1.2f,0,6));Set(a,"Facing",Vector3.forward);Set(b,"Position",new Vector3(-3,0,-3));Act(0,"Grip");Go(2);bool held=Get<int>(a,"Grip")==2;Set(a,"Position",new Vector3(.6f,0,6));int fell=0;while(Phase()=="Fighting"&&fell++<300)Go(1);
Check(held&&Phase()!="Fighting"&&F(a,"Cause").ToString()=="RingOut","Rooftop: over the gap on a rail ends the round after "+N(fell*.02f)+" s");
bool Lands(float x,float speed,float lift){New();Set(b,"Position",new Vector3(-3,0,0));Set(a,"Position",new Vector3(x,.02f,0));Set(a,"Facing",Vector3.left);Set(a,"Velocity",new Vector3(speed,lift,0));Set(a,"Grounded",false);float jump=0;var was=Pos(a);for(int i=0;i<120&&Phase()=="Fighting";i++){Go(1);jump=Mathf.Max(jump,was.x-Pos(a).x);was=Pos(a);}back=jump;return Phase()!="Fighting";}
float back=0;Check(Lands(6.5f,3,2.85f)&&back<.1f,"knocked far out through the gap is a ring-out, never put back on the rim");
bool caught=!Lands(6.45f,.6f,.4f);Go(0);New();Set(b,"Position",new Vector3(-3,0,0));Set(a,"Position",new Vector3(6.55f,0,0));Set(a,"Facing",Vector3.right);Set(a,"Input",Vector2.up);bool rim=false;for(int i=0;i<20;i++){Go(1);rim|=Get<float>(a,"Teeter")>0;}Check(rim,"walking over the edge still catches on the rim");
New();Set(a,"Position",new Vector3(5.5f,0,0));Set(a,"Facing",Vector3.right);Set(b,"Position",new Vector3(6.62f,0,0));Set(b,"Teeter",.6f);Act(0,"Grip");Go(2);bool holds=Get<int>(a,"Grip")==1;Set(a,"TurnRate",0f);Set(a,"Velocity",new Vector3(3.5f,0,0));Act(0,"Release");int g=0;while(Phase()=="Fighting"&&g++<200)Go(1);
Check(!holds||Phase()!="Fighting"&&F(b,"Cause").ToString()=="RingOut","throwing a rival who tips over the rim takes them out"+(holds?"":" (could not take hold)"));
// From the review of v0.10.0
void Rise(){ft.GetMethod("Knock",flags).Invoke(b,new object[]{Vector3.right,0f});var spot=Pos(b);for(int i=0;i<250&&St(b)!="StandingAgain";i++){if(i%6==0)Act(1,"Recover");Set(a,"Input",Vector2.zero);Set(a,"SprintHeld",false);Go(1);}Set(b,"Position",spot);Set(b,"Velocity",Vector3.zero);if(St(b)!="StandingAgain")throw new Exception("not up "+St(b));}

foreach(bool fresh in new[]{true,false})foreach(string card in new[]{"Feather","Bulldozer",""})foreach(string way in new[]{"still","forward","back","forward late"})
{int outs=0,ram=0,n=60;for(int k=0;k<n;k++){New(1.6f);if(card!="")Deal(a,card);float turn=k*37%360;var spot=new Vector3((k*7%30-15)*.27f,0,(k*11%30-15)*.27f);Set(b,"Position",spot);if(fresh)Rise();Set(a,"Position",spot-Quaternion.Euler(0,turn,0)*Vector3.forward*(fresh?1.8f:3.2f));var pa=Pos(a);if(Mathf.Max(Mathf.Abs(pa.x),Mathf.Abs(pa.z))>6)Set(a,"Position",pa*.8f);
Set(a,"Velocity",Vector3.zero);Set(b,"Facing",(Pos(a)-Pos(b)).normalized);int seen=Get<int>(b,"HitCount"),hitAt=-1;
for(int i=0;i<250&&Phase()=="Fighting";i++){var to=Pos(b)-Pos(a);to.y=0;Set(a,"Facing",to.normalized);Set(a,"Energy",160f);Run(a);
if(Get<int>(b,"HitCount")!=seen){seen=Get<int>(b,"HitCount");ram++;if(hitAt<0)hitAt=i;}
bool acts=way!="still"&&(way!="forward late"||hitAt>=0&&i>hitAt+12);Set(b,"Input",acts?(way=="back"?Vector2.down:Vector2.up):Vector2.zero);if(acts&&!Get<bool>(b,"Floored"))Set(b,"Facing",(-to).normalized);if(St(b)=="Downed"&&i%9==0)Act(1,"Recover");Go(1);}
if(Phase()!="Fighting"&&F(b,"Cause").ToString()=="RingOut")outs++;}
results.Add((fresh?"just got up, ":"standing, ")+(card==""?"no card":card)+", rival "+way+": "+outs+" of "+n+" pushed out in 5 s, "+ram+" rams");}
return results.Where(r=>r.Contains("rival ")&&r.Contains(" rams")&&!r.Contains("PASS")).ToArray();
