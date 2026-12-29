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
// Host physics regression checks. The test owns these instances, never the scene or tuning asset.
var settings=Resources.Load<OneArmOpen.RubberBonesSettings>("RubberBones");
Verify(settings && settings.drives!=null,"tuning asset loads");
foreach(var fighter in ps)
{
    var rig=Get(fighter,"Body");
    rig.GetType().GetField("Tune",flags).SetValue(rig,settings.drives);
}
Vector3 Head(object who)=>Points(who)[0];
Vector3 Shoulder(object who)=>Points(who)[5]-Points(who)[2];
Vector3 Flat(Vector3 v)=>new Vector3(v.x,0,v.z);
bool Catching(object who)=>(bool)Get(who,"Body").GetType().GetProperty("Catching",flags).GetValue(Get(who,"Body"));
void Bounds(object who)
{
    foreach(var v in Points(who))
        if(!float.IsFinite(v.sqrMagnitude) || v.sqrMagnitude>13)throw new Exception("joint escaped "+v);
}
Start();
var spawn=Pos(a);
var rest=Head(a);
float idle=0;
for(int i=0;i<3000;i++){
    Step();Bounds(a);Bounds(b);
    idle=Mathf.Max(idle,(Head(a)-rest).magnitude);
}
Verify(Live() && (Pos(a)-spawn).sqrMagnitude<.000001f && idle>.02f && idle<.18f,"60 seconds idle, bounded sway and no root drift");
Verify(!Catching(a) && Head(a).y>1.44f,"stable upright idle");
Start();
var previous=Shoulder(a);
Set(a,"Facing",Vector3.forward);Set(a,"Input",Vector2.up);
Step();
Verify(Read<Vector3>(a,"Velocity").z>.3f && Vector3.Angle(previous,Shoulder(a))<24,"steer in one tick before the torso finishes its pivot");
int left=0,right=0,held=0;
float roll=0;
for(int i=0;i<50;i++){
    var l=Pos(a)+Points(a)[11];var r=Pos(a)+Points(a)[14];
    Step();Bounds(a);
    var j=Points(a);
    if(j[11].y>.21f)left++;
    if(j[14].y>.21f)right++;
    if((l-Pos(a)-j[11]).sqrMagnitude<.000001f || (r-Pos(a)-j[14]).sqrMagnitude<.000001f)held++;
    roll=Mathf.Max(roll,Flat(j[0]-j[4]).magnitude);
}
Verify(left>3 && right>3 && held>=28,"alternating lifted feet and planted support, held ticks "+held);
Verify(roll>.08f && roll<.41f && Pos(a).z>3.2f,"walking lean and forward drive");
Set(a,"Input",Vector2.zero);
var brake=Pos(a);Go(30);
float coast=(Pos(a)-brake).magnitude;
Verify(coast>.25f && coast<.6f && Read<Vector3>(a,"Velocity").magnitude<.05f,"coast and settle "+coast);
Go(65);
Verify(Vector3.Angle(Shoulder(a),Vector3.right)<12,"chest follows yaw after settling");
Set(a,"Input",Vector2.down);Go(20);Set(a,"Input",Vector2.up);Go(9);
Verify(Read<Vector3>(a,"Velocity").z>0,"reverse within 180 ms");
Start();Go(20);Set(a,"Velocity",new Vector3(0,0,4.1f));Step();
Verify(Catching(a),"external impulse triggers catch step");
Go(7);Verify(Flat(Head(a)-Points(a)[4]).magnitude>.045f,"head and hip separate during stumble");
Go(120);
Verify(!Catching(a)&&Read<float>(a,"Down")==0 && Read<Vector3>(a,"Velocity").magnitude<.01f && Head(a).y>1.47f,"recovers without losing control");
Start();
Set(a,"Position",new Vector3(-.43f,0,0));Set(b,"Position",new Vector3(.43f,0,0));
Go(42);
Set(a,"Velocity",Vector3.right*4);Set(b,"Velocity",Vector3.left*4);
Go(2);
Verify((Pos(a)-Pos(b)).magnitude>=.819f && Catching(a) && Catching(b),"body collision separates both and loads the stance");
Go(120);Verify(Live() && !Catching(a) && !Catching(b),"both recover after collision");
Near();Go(32);
var axis=Shoulder(a);var hip=Points(a)[4];
Act(0,"Punch");float angle=0,shift=0;
for(int i=0;i<8;i++){
    Step();
    angle=Mathf.Max(angle,Vector3.Angle(axis,Shoulder(a)));
    shift=Mathf.Max(shift,(hip-Points(a)[4]).magnitude);
}
Verify(angle>10 && shift>.01f && Read<int>(b,"HP")==150,"punch transfers weight before impact");
Go(8);Verify(Read<int>(b,"HP")==135 && Last(b)>=0,"contact inflicts one clean hit");
Go(48);Verify(Read<int>(b,"HP")==135,"no extra damage from follow-through");
Near();Go(35);Act(0,"Grip");Go(6);
Verify(Read<int>(a,"Grip")==1 && Read<Vector3>(b,"Velocity").x<0,"grip transfers momentum");
Act(0,"Release");Step();Verify(Read<int>(a,"Grip")==0,"release restores hand");
Start();Set(a,"Position",new Vector3(-6.57f,0,0));Set(a,"Velocity",Vector3.left*4);
Go(2);Verify(Read<float>(a,"Teeter")>0,"heel recovery grace");
Go(75);
Verify(Phase()=="RoundOver" && Pos(a).y < -2.3f && Read<int>(a,"HP")==0,"ring-out below death plane");
Go(145);
Verify(Live() && Pos(a)==spawn && !Catching(a) && Read<int>(a,"Grip")==0 && Last(a)==-1 && Read<int>(a,"HP")==150 && Read<Vector3>(a,"Velocity")==Vector3.zero,"reset body, wounds, grip and momentum");
Verify(Mathf.Abs(Points(a)[11].y-.12f)<.005f && Mathf.Abs(Points(a)[14].y-.12f)<.005f,"both feet reset on floor");
Start();
for(int i=0;i<1800;i++){
    Set(a,"Facing",Quaternion.Euler(0,(i%31<15?179f:-179f)+i*8,0)*Vector3.forward);
    Set(a,"Input",new Vector2(0,(i/9)%2==0?1:-1));
    Step();Bounds(a);Bounds(b);
    if(!Live())throw new Exception("unexpected death in pivot stress test");
}
Verify(Live(),"1800 moving pivot ticks with sign changes");
return results.ToArray();
