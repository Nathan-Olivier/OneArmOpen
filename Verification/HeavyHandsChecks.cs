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
void Press(string kind,int player=0){
 if(kind=="Charged" || kind=="Overhand"){
  Act(player,"PowerDown");
  Go(kind=="Charged"?48:3);
  Act(player,"PowerUp");
 }
 else{
  // Since v0.8.2 only a sprint or a quick step turns a straight into a running punch.
  if(kind=="Running"){var q=player==0?a:b;Set(q,"SprintHeld",true);Set(q,"Input",Vector2.up);Set(q,"Velocity",Vector3.right*(player==0?6:-6));}
  Act(player,kind=="Straight" || kind=="Running"?"Punch":kind);
 }
}
int Resolve(object p){
 int before=I(p,"ResolvedId");
 int ticks=0;
 do{Step();ticks++;}while(ticks<65 && I(p,"ResolvedId")==before);
 return ticks;
}
var forms=new[]{"Jab","Straight","Hook","Uppercut","Overhand","Charged","Running"};
var costs=new[]{9,20,28,26,36,50,34};
var times=new[]{5,9,10,10,14,10,8};
for(int z=0;z<forms.Length;z++){
 var form=forms[z];
 Near();Go(8);
 Press(form);
 Step();
 Set(a,"SprintHeld",false);Set(a,"Input",Vector2.zero);
 Verify(Name(a,"Kind")==form && I(a,"AttackId")==1 && Mathf.Abs(F(a,"Energy")-(160-costs[z]))<(form=="Running"?.5f:.01f),form+" stamina "+costs[z]);
 int frames=Resolve(a);
 var hp=I(b,"HP");
 var speed=V(b);
 string info=form+" windup "+frames*20+"ms dmg "+(150-hp)+" vel "+speed+" zone "+Last(b);
 Verify(Mathf.Abs(frames-times[z])<=1 && hp<150 && Last(b)>=0 && Name(a,"Outcome")=="Clean" && F(a,"Recoil")>0,info);
 if(form=="Hook")Verify(Mathf.Abs(speed.z)>.45f,"sideways torque");
 if(form=="Uppercut")Verify(speed.y>2,"vertical lift");
 if(form=="Charged")Verify(150-hp>25,"extra full charge damage");
 if(form=="Running")Verify(150-hp>18 && F(a,"Momentum")>2.65f,"forward drive");
 Go(60);
 Verify(I(b,"HP")==hp && I(a,"ResolvedId")==1 && I(a,"AttackId")==1 && F(a,"Recoil")==0,form+" one impact only");
}
void Close(){
 Near();
 Set(a,"Position",Vector3.left*.53f);Set(b,"Position",Vector3.right*.53f);
 Go(8);
}
void Link(string first,string second,Vector2 direction){
 Close();Press(first);Resolve(a);Go(7);
 Set(a,"Input",direction);
 int before=I(b,"HP");
 Press(second);Step();
 Verify(I(a,"Depth")==2 && Name(a,"Kind")==second,first+" -> "+second+" accepted");
 int frames=Resolve(a);
 Verify(I(b,"HP")<before,first+" -> "+second+" connected, "+frames*20+"ms, range "+Vector3.Distance(Pos(a),Pos(b))+" hp "+I(b,"HP"));
}
Link("Jab","Straight",Vector2.up);
Link("Jab","Hook",Vector2.right);
Link("Hook","Uppercut",Vector2.down);
// The receiver can still defend or move between hits.
Close();Press("Jab");Resolve(a);Go(7);
Set(b,"GuardHeld",true);Press("Hook");Resolve(a);
Verify(I(b,"HP")==139 && Name(a,"Outcome")=="Block" && F(a,"Link")==0,"guard breaks combo");
Close();Press("Jab");Resolve(a);Go(7);
Set(a,"Facing",Vector3.forward);Press("Hook");Step();
Verify(I(a,"AttackId")==1,"looking away cannot link");
Close();Press("Hook");Resolve(a);Go(35);Press("Uppercut");Step();
Verify(I(a,"Depth")==1 && I(a,"AttackId")==2,"late input is independent");
Close();Press("Jab");Resolve(a);Press("Hook");Step();
Verify(I(a,"AttackId")==1 && Mathf.Abs(F(a,"Energy")-154.6f)<.001f,"mashing too early cannot spend or cancel");
Close();Press("Jab");Resolve(a);Go(7);Press("Hook");Resolve(a);Go(7);Press("Uppercut");Resolve(a);
Verify(I(a,"Depth")==3 && F(a,"Link")==0 && Name(a,"Outcome")=="Clean","three-hit chain stops");
Close();Set(a,"Facing",Vector3.left);Press("Charged");Resolve(a);
Verify(Name(a,"Outcome")=="Miss" && F(a,"Open")>.42f && V(a).x< -3 && Read<Vector3>(a,"TiltRate").x< -.2f,"heavy miss carries forward and pitches torso "+Name(a,"Outcome")+" "+V(a)+" "+Read<Vector3>(a,"TiltRate"));
Set(b,"Input",Vector2.up);Press("Jab",1);Resolve(b);
Verify(Name(b,"Outcome")=="Counter" && I(a,"HP")==135,"timed counter jab gets bonus");
Near();Act(0,"PowerUp");Go(15);Verify(I(a,"AttackId")==0,"fake charge release rejected");
Near();Act(0,"PowerDown");Go(30);Act(0,"Cancel");Act(0,"PowerUp");Go(20);
Verify(I(a,"AttackId")==0 && F(a,"Charge")==0,"focus loss cancels without firing");
Near();Act(0,"PowerDown");Go(145);Act(0,"PowerUp");Go(20);
Verify(I(a,"AttackId")==0 && F(a,"Charge")==0,"stale charge expires");
Near();Act(0,"PowerDown");Go(10);Act(1,"Jab");Resolve(b);Act(0,"PowerUp");Go(20);
Verify(I(a,"AttackId")==0 && F(a,"Charge")==0,"taking hit interrupts charge");
Near();Set(a,"Energy",42f);Press("Charged");Step();
Verify(I(a,"AttackId")==0 && F(a,"Charge")==0,"cannot buy charge at tap price");
Near();Set(a,"GuardHeld",true);Act(0,"Jab");Go(12);
Verify(I(a,"AttackId")==0,"no guard punch");
Near();Act(0,"Grip");Step();Act(0,"Hook");Go(15);
Verify(I(a,"Grip")==1 && I(a,"AttackId")==0,"one hand cannot grab and punch");
Near();Set(a,"State",Enum.Parse(Get(a,"State").GetType(),"Downed"));Set(a,"Need",20);Set(a,"Down",6f);Act(0,"Jab");Go(10);
Verify(I(a,"AttackId")==0,"no punches from knockdown");
Near();for(int n=0;n<40;n++)Act(0,"Jab");Step();for(int n=0;n<8;n++){Act(0,"Jab");Step();}
Verify(I(a,"ResolvedId")==1 && I(b,"HP")==142 && I(a,"AttackId")==1,"duplicate inputs cannot double hit");
Near();Set(a,"Input",Vector2.right);Act(0,"Punch");Go(9);
Verify(Pos(a).z<-.08f && F(a,"Swing")>0,"can steer while punching");
for(int z=0;z<forms.Length;z++){
 string form=forms[z];
 Near();
 if(form=="Overhand" || form=="Charged"){
  Act(0,"PowerDown");Act(1,"PowerDown");Go(form=="Charged"?48:3);
  Act(0,"PowerUp");Act(1,"PowerUp");
 }else{ Press(form);Press(form,1); }
 Resolve(a);
 Verify(I(a,"HP")<150 && I(b,"HP")==I(a,"HP") && I(b,"ResolvedId")==1 && F(a,"Link")==0 && F(b,"Link")==0,"symmetric simultaneous "+form);
}
// Reproducible reticle positions relative to the other fighter at 1.38 m.
int[] pitches={-2,8,12,22,30,6,24,24,-2,40,46,40,30,38,38};
int[] angles={0,0,0,0,0,18,26,30,24,0,0,-4,10,8,6};
for(int i=0;i<15;i++)
{
 Near();
 Set(a,"Pitch",(float)pitches[i]);
 Set(a,"Facing",Quaternion.Euler(0,-angles[i],0)*Vector3.right);
 Act(0,"Punch");Go(13);
 int hp=I(b,"HP");
 Verify(Last(b)==i && Injury(b)[i]>0 && hp<150,"aimed injury "+i+" actual "+Last(b));
 if(i==0) Verify(((Vector3)Get(Get(b,"Body"),"Rotation")).magnitude>.2f,"disorientation rotates head");
 if(i==2) Verify(Prop(b,"Mass")<1 && Read<Vector3>(b,"Tilt").x>.02f,"torso hit compromises balance");
 if(i>=5 && i<=8)Verify(Prop(b,"Power")<1 && Prop(b,"Tempo")<1,"reduced punch force and speed "+i);
 if(i==11 || i==14)Verify(F(b,"SurfaceGrip")<1,"traction impaired "+i);
 else if(i>=9)Verify(Prop(b,"LegLoss")>0,"leg stability impaired "+i);
 Go(160);
 Verify(Last(b)==-1 && Array.TrueForAll(Injury(b),v=>v==0) && I(b,"HP")==hp &&
  Prop(b,"Power")==1 && Prop(b,"Tempo")==1 && Prop(b,"LegLoss")==0 &&
  F(b,"SurfaceGrip")==1 && Prop(b,"Mass")==1,"zone "+i+" recovered without healing HP");
}
Near();Set(a,"Pitch",-60f);Press("Charged");Resolve(a);
Verify(Last(b)==-1 && I(b,"HP")==150,"aiming high misses idle glove");
float Travel(bool recover)
{
 Near();Set(a,"Pitch",40f);Press("Straight");Resolve(a);
 Set(b,"Input",Vector2.down);
 if(recover) Array.Clear(Injury(b),0,15);
 Go(45);
 return Pos(b).x;
}
float normal=Travel(true),hurt=Travel(false);
Verify(normal>hurt+.03f,"reduced leg drive, matched healthy vs hurt "+normal+" / "+hurt);
Near();Act(0,"PowerDown");Go(19);Act(0,"PowerUp");Step();
Verify(Name(a,"Kind")=="Charged","charge threshold at 380 ms");
Near();Act(0,"PowerDown");Go(18);Act(0,"PowerUp");Step();
Verify(Name(a,"Kind")=="Overhand","tap below threshold");
Near();Set(a,"Energy",39f);Press("Jab");Resolve(a);Go(8);Set(b,"Input",Vector2.down);Set(b,"GuardHeld",true);Step();
Verify(Read<bool>(b,"Guard") && V(b).x>0,"defender has movement and guard between links");
var input=typeof(OneArmOpen.RingGame).GetMethod("PunchInput",BindingFlags.Static|BindingFlags.NonPublic);
string Punch(Vector2 direction)=>input.Invoke(null,new object[]{direction}).ToString();
Verify(Punch(Vector2.zero)=="Jab" && Punch(Vector2.up)=="Punch" && Punch(Vector2.right)=="Hook" &&
 Punch(Vector2.left)=="Hook" && Punch(Vector2.down)=="Uppercut","mouse directions");
// Observe the driven points, independent of the first-person glove offset.
foreach(string kind in forms){
 Near();Go(20);
 var pts=Points(a);
 var hip=pts[4];
 Vector3 right=Vector3.Cross(Vector3.up,Read<Vector3>(a,"Facing"));
 float wrist=pts[8].x,arm=0,angle=0,weight=0;
 Press(kind);
 for(int frame=0;frame<33;frame++){
  Step();
  arm=Mathf.Max(arm,pts[8].x-wrist);
  angle=Mathf.Max(angle,Vector3.Angle(pts[5]-pts[2],right));
  weight=Mathf.Max(weight,Vector3.Distance(hip,pts[4]));
 }
 Verify(arm>.14f && angle>3 && weight>.014f,kind+" max forward glove "+arm+" m, shoulder "+angle+" deg, hip "+weight+" m");
}
return results.ToArray();
