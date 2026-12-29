using System;
using UnityEngine;
using System.Reflection;
using System.Collections.Generic;
const BindingFlags flags = BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance;
var t = typeof(OneArmOpen.RingGame).Assembly.GetType("OneArmOpen.RingMatch");
var model=Activator.CreateInstance(t,true);
var phase=t.GetProperty("Phase",flags);
var ps=(Array)t.GetField("Players",flags).GetValue(model);
var a=ps.GetValue(0); var b=ps.GetValue(1);
var ft=a.GetType();
T Read<T>(object obj,string field)=>(T)ft.GetField(field,flags).GetValue(obj);
void Set(object obj,string field,object val)=>ft.GetField(field,flags).SetValue(obj,val);
var tick=t.GetMethod("Tick",flags);
void Step()=>tick.Invoke(model,null);
void Start(){
    t.GetMethod("Begin",flags).Invoke(model,null);
    for(int q=0;q<100 && phase.GetValue(model).ToString()!="Fighting";q++)Step();
}
void Act(int p,string action){
    var v=Enum.Parse(t.GetNestedType("Move",BindingFlags.NonPublic),action);
    t.GetMethod("Queue",flags).Invoke(model,new object[]{p,v});
}
Vector3 Pos(object player)=>Read<Vector3>(player,"Position");
bool Live()=>phase.GetValue(model).ToString()=="Fighting";
var results=new List<string>();
void Go(int count){for(int i=0;i<count;i++)Step();}
void Verify(bool valid,string label){
 if(!valid)throw new Exception(label+" | "+phase.GetValue(model).ToString()+" hp="+Read<int>(a,"HP")+" pos="+Pos(a)+" swing="+Read<float>(b,"Swing")+" energy="+Read<float>(a,"Energy"));
 results.Add("PASS "+label);
}
void Near(){
 Start();Set(a,"Position",new Vector3(-.69f,0,0));Set(b,"Position",new Vector3(.69f,0,0));
}

object Get(object obj,string name)=>obj.GetType().GetField(name,flags).GetValue(obj);
void SetModel(string name,object value)=>t.GetField(name,flags).SetValue(model,value);
void Map(string value)=>SetModel("Map",Enum.Parse(Get(model,"Map").GetType(),value));
void Gear(object p,string value)=>Set(p,"Gear",Enum.Parse(Get(p,"Gear").GetType(),value));
byte[] Injury(object p)=>(byte[])Get(Get(p,"Body"),"Injury");
int Last(object p)=>(int)Get(Get(p,"Body"),"LastZone");
Vector3[] Points(object p)=>(Vector3[])Get(Get(p,"Body"),"Point");
string Phase()=>phase.GetValue(model).ToString();
int I(object p,string k)=>Read<int>(p,k);
float F(object p,string k)=>Read<float>(p,k);
string Name(object p,string k)=>Get(p,k).ToString();
Vector3 V(object p)=>Read<Vector3>(p,"Velocity");
float Prop(object p,string k)=>(float)ft.GetProperty(k,flags).GetValue(p);

// v0.4.0. Every case drives the real host simulation with staged positions and inputs.
var rules=Get(a,"Rules");
float R(string k)=>Convert.ToSingle(rules.GetType().GetField(k).GetValue(rules));
string State(object p)=>Name(p,"State");
int Winner()=>(int)t.GetProperty("Winner",flags).GetValue(model);
var score=(int[])t.GetField("Score",flags).GetValue(model);
void Hit(object p,Vector3 dir,float force)=>ft.GetMethod("Unbalance",flags).Invoke(p,new object[]{dir,force});
void Stun(object p,int part,int damage)=>ft.GetMethod("AddStun",flags).Invoke(p,new object[]{part,damage});
void Far(){Start();Go(5);}
// Presses every n ticks until the fighter leaves the floor. Returns the ticks used.
int Mash(int player,int every,int limit=420){
 var p=player==0?a:b;int n=0;
 while(n<limit && Live() && State(p)=="Downed"){ if(n%every==0)Act(player,"Recover"); Step(); n++; }
 return n;
}
// Falls and knockdowns
Far();Hit(b,Vector3.right,2.5f);Verify(State(b)=="Standing","light hit does nothing");
Far();Hit(b,Vector3.right,4.2f);Verify(State(b)=="Staggered" && F(b,"Down")==0,"moderate hit staggers without a prompt");
Act(1,"Jab");Step();Verify(I(b,"AttackId")==1,"staggered fighter can still fight");
Go(45);Verify(State(b)=="Standing","balance returns after a stagger");
Far();Hit(b,Vector3.right,5.1f);bool alone=State(b)=="Staggered";Hit(b,Vector3.right,5.1f);
Verify(alone && State(b)=="Downed","a second hit while staggered makes the fall");
Far();Hit(b,Vector3.right,5.5f);int minor=I(b,"Need");
Verify(State(b)=="Downed" && F(b,"Down")==6,"ordinary fall starts a 6 s count, presses "+minor);
Far();Set(b,"Stun",60f);Hit(b,Vector3.right,6.6f);int standard=I(b,"Need");
Far();Set(b,"Stun",100f);Hit(b,Vector3.right,9f);int severe=I(b,"Need");
Verify(minor>=5 && minor<=7 && standard>=9 && standard<=12 && severe>standard && severe<=15,"presses scale "+minor+" / "+standard+" / "+severe);
Go(40);
Verify(Points(b)[0].y<.6f && Points(b)[4].y<.5f && Live(),"body lies on the floor, head "+Points(b)[0].y+" hips "+Points(b)[4].y);
Set(b,"Input",Vector2.up);Act(1,"Jab");var lying=Pos(b);Go(30);
Verify(I(b,"AttackId")==0 && (Pos(b)-lying).magnitude<.02f && !Read<bool>(b,"Guard"),"no walking or punching from the floor");
// Recovery
Far();Set(b,"Stun",60f);Hit(b,Vector3.right,6.6f);int need=I(b,"Need");
int human=Mash(1,9);
Verify(State(b)=="Recovering" && human<400,"5.6 presses a second gets up in "+human*.02f+" s for "+need);
float low=Points(b)[0].y;Go(20);float mid=Points(b)[0].y;Go(40);
Verify(low<mid && Points(b)[0].y>1.35f && State(b)=="StandingAgain","stands up through the body, head "+low+" "+mid+" "+Points(b)[0].y);
Verify(F(b,"Stun")<=25,"stun limited after standing");
Hit(b,Vector3.right,12);Stun(b,0,34);Verify(State(b)=="StandingAgain" && F(b,"Stun")<=25,"protected after standing");
Go(110);Verify(State(b)=="Standing","protection ends");
Far();Hit(b,Vector3.right,6.6f);need=I(b,"Need");
int fast=0;while(State(b)=="Downed"){for(int k=0;k<25;k++)Act(1,"Recover");Step();fast++;}
Verify(fast>=(need-1)*6,"macro limited to "+need/(fast*.02f)+" presses a second");
Far();Hit(b,Vector3.right,6.6f);need=I(b,"Need");Go(20);
for(int k=0;k<3;k++)Act(1,"Recover");Go(20);Verify(F(b,"Progress")==3,"three bunched presses all count");
Far();Set(b,"Stun",100f);Set(b,"Knockdowns",6);Hit(b,Vector3.right,12);need=I(b,"Need");Set(b,"RecoverHeld",true);
int held=0;while(State(b)=="Downed" && Live()){Step();held++;}
Verify(need==15 && State(b)=="Recovering" && held<400,"hold to recover beats the hardest count in "+held*.02f+" s");
Far();Hit(b,Vector3.right,6.6f);need=I(b,"Need");Set(b,"RecoverHeld",true);int both=0;
while(State(b)=="Downed"){Act(1,"Recover");Step();both++;}
Verify(both>=(int)(need/4.4f*50)-1,"holding and pressing do not add up");
Far();Hit(b,Vector3.right,6.6f);Mash(1,8);Go(34);Act(1,"PowerDown");Step();
Verify(F(b,"Charge")==0 && State(b)=="StandingAgain","last press cannot start an overhand");
Go(20);Act(1,"PowerDown");Step();Verify(F(b,"Charge")>0,"overhand works again after the pause");
// Failed recovery
Far();int before=score[0];Hit(b,Vector3.right,6.6f);Go(295);Verify(Live(),"still counting at 5.9 s");Go(8);
Verify(!Live() && Winner()==0 && score[0]==before+1 && Name(b,"Cause")=="Technical" && State(b)=="Eliminated","failed recovery is a technical knockout for one point");
Go(165);
Verify(Live() && State(b)=="Standing" && F(b,"Stun")==0 && F(b,"Down")==0 && F(b,"Progress")==0 && I(b,"Need")==0 && I(b,"Knockdowns")==0 && F(b,"Hold")==0 && F(b,"Immune")==0 && Name(b,"Cause")=="None" && F(b,"Sprawl")==0 && I(b,"HP")==150,"everything resets between rounds");
// Both out
Far();Hit(a,Vector3.left,6.6f);Hit(b,Vector3.right,6.6f);Go(305);
Verify(!Live() && Winner()==-1 && score[0]==0 && score[1]==0,"double technical knockout replays");
Far();Hit(b,Vector3.right,6.6f);while(F(b,"Down")>.021f)Step();Set(a,"HP",0);Step();
Verify(!Live() && Winner()==-1 && Name(a,"Cause")=="Health" && Name(b,"Cause")=="Technical","health and technical knockout together replay");
Far();Hit(b,Vector3.right,6.6f);while(F(b,"Down")>.021f)Step();Set(a,"Position",new Vector3(0,-3,9));Step();
Verify(!Live() && Winner()==-1 && Name(a,"Cause")=="RingOut","ring-out and technical knockout together replay");
Far();Set(b,"HP",0);Step();Verify(Winner()==0 && Name(b,"Cause")=="Health","health knockout");
Far();Set(b,"Position",new Vector3(7.4f,-1f,0));Go(40);Verify(Winner()==0 && Name(b,"Cause")=="RingOut","ring-out");
// Stun
Far();Stun(b,0,6);Verify(F(b,"Stun")==0,"small hits add no stun");
Far();Stun(b,0,22);float head=F(b,"Stun");Far();Stun(b,3,22);float body=F(b,"Stun");Far();Stun(b,10,22);float leg=F(b,"Stun");
Verify(head>body && body>leg && leg>0,"head stun is highest "+head+" / "+body+" / "+leg);
Far();Stun(b,0,22);Go(40);Verify(F(b,"Stun")==head,"stun waits");Go(200);Verify(F(b,"Stun")==0,"stun fades");
Near();Set(b,"Stun",95f);Set(b,"HP",150);Act(0,"Punch");Go(14);
Verify(State(b)=="Downed","full stun causes a knockdown");
// Damage on the floor
int hp=I(b,"HP");need=I(b,"Need");float stun=F(b,"Stun");Go(35);
Set(a,"Position",Pos(b)-Vector3.right*1.1f);Set(a,"Facing",Vector3.right);Set(a,"Pitch",46f);Set(a,"Velocity",Vector3.zero);Set(a,"Recover",0f);
Act(0,"Punch");Go(14);
Verify(I(b,"HP")<hp && hp-I(b,"HP")<=7 && I(b,"Need")==need && F(b,"Stun")<=stun,"floor hit does "+(hp-I(b,"HP"))+" and does not extend the count");
// Permanent knockdown attempt: a relentless attacker against a player who always gets up
Near();int downs=0,longest=0,run=0;bool wasDown=false;float upTime=0;
for(int n=0;n<3000 && Live();n++){
 Set(b,"HP",150);Set(a,"Energy",140f);
 var gap=Pos(b)-Pos(a);gap.y=0;Set(a,"Facing",gap.normalized);Set(a,"Input",Vector2.up);Set(b,"Facing",-gap.normalized);
 if(Pos(b).magnitude>4){Set(b,"Position",Vector3.right*.69f);Set(a,"Position",Vector3.left*.69f);}
 if(n%8==0)Act(0,n%16==0?"Hook":"Punch");
 if(n%9==0)Act(1,"Recover");
 Step();
 bool down=State(b)=="Downed"||State(b)=="Recovering";
 if(down){run++;longest=Mathf.Max(longest,run);if(!wasDown)downs++;}else{run=0;upTime+=.02f;}
 wasDown=down;
}
Verify(Live() && longest<400 && upTime/Mathf.Max(1,downs)>2.1f,"no knockdown lock: "+downs+" knockdowns in 60 s, "+upTime+" s standing, longest down "+longest*.02f);
// Rails and ropes
Start();Set(a,"Position",new Vector3(5.9f,0,3.6f));Act(0,"Grip");Step();
Verify(I(a,"Grip")==2 && Mathf.Abs(Read<Vector3>(a,"Anchor").z-3.6f)<.05f,"grabs the rope between handles");
Hit(a,Vector3.left,6f);Verify(State(a)!="Downed" && I(a,"Grip")==2,"holding on survives an ordinary hit");
Hit(a,Vector3.left,9f);Verify(State(a)=="Downed" && I(a,"Grip")==0,"severe hit knocks a holder down");
Act(0,"Grip");Step();Verify(I(a,"Grip")==2 && State(a)=="Downed","downed fighter can catch a rope");
Near();Hit(a,Vector3.left,6.6f);Go(15);Act(0,"Grip");Step();Verify(I(a,"Grip")==0,"downed fighter cannot hold the rival");
Start();Set(b,"Position",new Vector3(5.5f,0,0));Hit(b,Vector3.right,6.6f);Set(b,"Velocity",Vector3.right*3.4f);Go(80);
Verify(Live() && Pos(b).x<=6.6f,"limp body slides to rest at the rim, x "+Pos(b).x);
Start();Set(b,"Position",new Vector3(5.9f,0,0));Hit(b,Vector3.right,6.6f);Set(b,"Velocity",Vector3.right*7);Go(8);
bool rim=F(b,"Teeter")>0;Act(1,"Grip");Go(40);
Verify(rim && Live() && I(b,"Grip")==2 && Pos(b).x<6.65f,"downed fighter saves a fall with a rail");
Start();Set(b,"Position",new Vector3(5.9f,0,0));Hit(b,Vector3.right,6.6f);Set(b,"Velocity",Vector3.right*7);Go(120);
Verify(!Live() && Name(b,"Cause")=="RingOut","a hard shove still carries a limp body out");
// Wrestling
Near();Act(0,"Grip");Step();float energy=F(a,"Energy");Go(50);
Verify(I(a,"Grip")==1 && F(a,"Energy")<energy-6,"holding costs stamina "+(energy-F(a,"Energy")));
int hold=51;while(I(a,"Grip")==1 && hold<400){Step();hold++;}
Verify(hold*.02f<3.4f,"hold ends after "+hold*.02f+" s");
Go(12);Act(0,"Grip");Step();Verify(I(a,"Grip")==0,"no instant second hold");
Go(110);Set(a,"Position",Vector3.left*.69f);Set(b,"Position",Vector3.right*.69f);Act(0,"Grip");Step();Verify(I(a,"Grip")==1,"can hold again after a rest");
Near();Act(0,"Grip");Step();
for(int n=0;n<30;n++){Set(a,"Facing",Quaternion.Euler(0,n*3,0)*Vector3.right);Step();}
Verify(I(a,"Grip")==1 && Pos(b).z-Pos(a).z<-.45f,"turning swings the rival around "+(Pos(b)-Pos(a)));
float ThrowSpeed(float stamina,float turn,Vector3 run,out float spent,bool limp=false){
 Near();if(limp){Hit(b,Vector3.right,6.6f);Go(20);Set(b,"Position",Vector3.right*.69f);Set(a,"Position",Vector3.left*.69f);}
 Act(0,"Grip");Step();
 if(I(a,"Grip")!=1)throw new Exception("throw setup");
 Set(a,"Energy",stamina);Set(a,"Velocity",run);Set(b,"Velocity",Vector3.zero);
 Set(a,"LastFacing",Quaternion.Euler(0,-turn*.02f,0)*Read<Vector3>(a,"Facing"));Set(a,"TurnRate",turn);
 float had=F(a,"Energy");Act(0,"Release");Step();spent=had-F(a,"Energy");
 return new Vector2(V(b).x,V(b).z).magnitude;
}
float light=ThrowSpeed(140,90,Vector3.zero,out float c1),strong=ThrowSpeed(140,410,Vector3.right*3,out float c2),
 tired=ThrowSpeed(20,410,Vector3.right*3,out float c3),none=ThrowSpeed(140,0,Vector3.zero,out float c4);
Verify(strong>light*1.8f && tired<strong*.75f && c2>28 && c1<18 && c4<1,"throws scale: light "+light+" for "+c1+", heavy "+strong+" for "+c2+", tired "+tired+" for "+c3+", plain release "+none+" for "+c4);
float limpSpeed=ThrowSpeed(140,410,Vector3.right*3,out float c5,true);
float count=F(b,"Down");
Verify(limpSpeed>2 && State(b)=="Downed" && count<7.7f,"downed rival can be thrown at "+limpSpeed+" without restarting the count");
Near();Hit(b,Vector3.right,6.6f);Go(20);Set(b,"Position",Vector3.right*.69f);Set(a,"Position",Vector3.left*.69f);Act(0,"Grip");Step();
Verify(I(a,"Grip")==1,"downed rival can be grabbed");
var from=Pos(b);Set(a,"Input",Vector2.down);Go(60);
Verify((Pos(b)-from).x<-.6f,"downed rival can be dragged "+(from-Pos(b)).x+" m");
Set(a,"Hold",0f);Mash(1,7);
Verify(State(b)=="Recovering" && I(a,"Grip")==0 && F(a,"Hold")>=3,"recovering breaks the hold");
Act(0,"Grip");Go(3);Verify(I(a,"Grip")==0,"no immediate second pin");
// Several knockdowns in one round
Far();var needs=new List<int>();
for(int n=0;n<3;n++){Hit(b,Vector3.right,6f);needs.Add(I(b,"Need"));Mash(1,8);Go(170);Set(b,"Position",Vector3.right*2);}
Verify(Live() && needs[1]>needs[0] && needs[2]>needs[1],"repeat knockdowns get harder "+string.Join(" / ",needs));
// Stability while wrestling, falling and getting up at random
var random=new System.Random(4);float reach=0;int rounds=0;var causes=new Dictionary<string,int>();
var acts=new[]{"Jab","Hook","Uppercut","Punch","Grip","Release","Recover","Recover","PowerDown","PowerUp"};
Start();
for(int n=0;n<30000;n++){
 if(!Live()){ if(Phase()=="MatchOver")Start(); Step(); continue; }
 for(int p=0;p<2;p++){
  var me=p==0?a:b;var foe=p==0?b:a;
  if(n%5==0)Act(p,acts[random.Next(acts.Length)]);
  if(n%25==p*7){Set(me,"Input",new Vector2(random.Next(-1,2),random.Next(0,2)));}
  var look=Pos(foe)-Pos(me);look.y=0;if(look.sqrMagnitude>.01f)Set(me,"Facing",Vector3.Slerp(Read<Vector3>(me,"Facing"),Quaternion.Euler(0,random.Next(-50,50),0)*look.normalized,.2f).normalized);
 }
 Step();
 foreach(var p in new[]{a,b}){
  if(!float.IsFinite(Pos(p).sqrMagnitude)||F(p,"Stun")<0||F(p,"Stun")>100||F(p,"Energy")<0)throw new Exception("invalid state at "+n);
  foreach(var v in Points(p)){if(!float.IsFinite(v.sqrMagnitude))throw new Exception("nonfinite at "+n);reach=Mathf.Max(reach,v.magnitude);}
 }
 if(!Live()){rounds++;foreach(var p in new[]{a,b}){var c=Name(p,"Cause");if(c!="None")causes[c]=causes.GetValueOrDefault(c)+1;}}
}
Verify(reach<3.8f && rounds>3,"600 s of random fighting stays stable, reach "+reach+", rounds "+rounds+" "+string.Join(" ",System.Linq.Enumerable.Select(causes,k=>k.Key+"="+k.Value)));
return results.ToArray();
