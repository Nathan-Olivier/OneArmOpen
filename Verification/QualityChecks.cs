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
int Rams(string mine,bool fresh,int steps=300){New(3.2f);if(mine!="")Deal(a,mine);if(fresh){Rise();}int n=0,seen=Get<int>(b,"HitCount");for(int i=0;i<steps&&Phase()=="Fighting";i++){var to=Pos(b)-Pos(a);to.y=0;Set(a,"Facing",to.normalized);Set(a,"Energy",160f);Run(a);Go(1);if(Get<int>(b,"HitCount")!=seen){seen=Get<int>(b,"HitCount");n++;}}return n;}
int light=Rams("Feather",false),newly=Rams("Feather",true,(int)(down.protection/.02f)-5);Check(light>0&&light<=6&&newly==0,"Featherweight: "+light+" rams in 6 s on a rival who stands still, none while they are protected ("+newly+")");
int thrown=0,rounds=0;foreach(string card in new[]{"Feather","Bulldozer",""})for(int k=0;k<40;k++){New(1.6f);if(card!="")Deal(a,card);Set(b,"Position",new Vector3(k%8*.4f-1.4f,0,1.2f+k/8*.5f));Rise();for(int i=0;i<(int)(down.protection/.02f);i++){var to=Pos(b)-Pos(a);to.y=0;Set(a,"Facing",to.normalized);Set(a,"Energy",160f);Run(a);Go(1);if(Phase()!="Fighting")break;}rounds++;if(Phase()!="Fighting")thrown++;}
Check(thrown==0,"sprinting into a rival who just got up: "+thrown+" of "+rounds+" pushed out");
int squeezed=0,cases=0;for(int side=0;side<4;side++)for(int k=0;k<20;k++){New();float along=side<2?1.9f+k*.2f:-1.2f+k*.12f;var spot=side%2==0?new Vector3(6.5f,0,along):new Vector3(along,0,-6.5f);Set(b,"Position",spot);Set(a,"Position",spot-spot.normalized*.05f);foreach(var p in new[]{a,b})Set(p,"Velocity",Vector3.zero);mt.GetMethod("Separate",flags).Invoke(m,null);cases++;var to=Pos(b);if(Mathf.Max(Mathf.Abs(to.x),Mathf.Abs(to.z))>6.6f)squeezed++;}
Check(squeezed==0,"two fighters in one place at the edge: "+squeezed+" of "+cases+" put outside the ring");
int holes=0,spots=0;var over=mt.GetMethod("OverVoid",flags);var roof=Enum.Parse(F(m,"Map").GetType(),"Roof");for(float x=-6;x<=6;x+=.5f)for(float z=-6;z<=6;z+=.25f){New();Arena("Roof");var spot=new Vector3(x,0,z);if((bool)over.Invoke(null,new object[]{roof,spot}))continue;foreach(var side in new[]{Vector3.right,Vector3.forward,Vector3.back,Vector3.left}){Set(b,"Position",spot);Set(a,"Position",spot-side*.05f);mt.GetMethod("Separate",flags).Invoke(m,null);spots++;if((bool)over.Invoke(null,new object[]{roof,Pos(b)}))holes++;}}
Check(spots>200&&holes==0,"Rooftop, two fighters in one place: "+holes+" of "+spots+" put over a hole");
foreach(string pair in new[]{"Spring","Spring,Feather"}){Fight(pair,pair,1.5f);foreach(var p in new[]{a,b})Set(p,"HP",60);Act(0,"PowerDown");Act(1,"PowerDown");Go(45);Act(0,"PowerUp");Act(1,"PowerUp");float x1=0,x2=0;for(int i=0;i<20;i++){Go(1);x1=Mathf.Max(x1,Vel(a).magnitude);x2=Mathf.Max(x2,Vel(b).magnitude);}Check(x1>3&&Mathf.Abs(x1-x2)<.02f,"two charged punches at once ("+pair+") send both off alike, "+N(x1)+" and "+N(x2)+" m/s");}
float fastest=0;foreach(string cards in new[]{"Spring","Spring,RopeRocket,Glass"}){Fight(cards,"Feather");Set(a,"Armed",1f);Charge(45);for(int i=0;i<20;i++){Go(1);fastest=Mathf.Max(fastest,Vector3.ProjectOnPlane(Vel(b),Vector3.up).magnitude);}}Check(fastest>3&&fastest<=now.mostFlight+.01f,"the Spring Glove sends nobody off faster than "+N(now.mostFlight)+" m/s ("+N(fastest)+")");
Fight("PerfectBlock","");Set(b,"Position",new Vector3(4,0,4));int up=0;for(int i=0;i<400;i++){bool g=Get<bool>(a,"Guard");Set(a,"GuardHeld",!(i%2==0&&!g));if(g&&i%5==0)Act(0,"Grip");Go(1);if(Get<int>(a,"Grip")!=0)Act(0,"Release");if(Get<bool>(a,"Guard"))up++;}Check(up<400*.45f,"a perfect guard always rests, also after a grab at nothing: up "+up*100/400+"% of the time");
Fight("Hammer","");Act(0,"Release");Go(2);bool dropped=F(a,"Gear").ToString()=="Glove";Set(b,"HP",0);for(int i=0;i<900&&(Phase()!="Fighting"||i<20);i++)Go(1);Check(dropped&&Phase()=="Fighting"&&F(a,"Gear").ToString()=="Hammer","a dropped hammer is back in the next round ("+dropped+" "+Phase()+" "+F(a,"Gear")+")");
results.Add(bad==0?"ALL PASS "+results.Count:"BAD "+bad);
return results.ToArray();
