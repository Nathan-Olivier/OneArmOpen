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
Near();
Act(1,"Punch");Go(8);
Verify(Read<int>(a,"HP")==150 && Read<float>(b,"Swing")>0,"windup before impact");
Go(8);
Verify(Read<int>(a,"HP")==135,"clean hit deals 15");
Near(); Set(a,"GuardHeld",true);
Act(1,"Punch");Go(16);
Verify(Read<int>(a,"HP")==147 && Read<float>(a,"Energy")<146.1f,"front guard reduces damage to 3 and costs energy");
Near(); Set(a,"GuardHeld",true);Set(a,"Facing",Vector3.left);
Act(1,"Punch");Go(16);
Verify(Read<int>(a,"HP")==135,"guard does not protect back");
Near(); Set(a,"Energy",12f);Act(0,"Punch");Go(2);
Verify(Read<float>(a,"Swing")==0,"low stamina rejects attack");Go(50);Act(0,"Punch");Step();
Verify(Read<float>(a,"Swing")>0,"rest restores attack");
Near();Set(a,"Facing",Vector3.left);Act(0,"Punch");Go(2);Set(a,"Facing",Vector3.right);Go(15);
Verify(Read<int>(b,"HP")==150 && Read<float>(a,"Recover")>0 && Pos(a).x<-.8f,"miss commits to original aim and stumbles");
Near();Set(a,"Facing",Vector3.left);Act(0,"Punch");Go(2);Act(1,"Punch");Go(15);
Verify(Read<int>(a,"HP")==128,"counter during miss deals 22");
Near();Set(a,"HP",12);Set(b,"HP",12);Act(0,"Punch");Act(1,"Punch");Go(15);
Verify(!Live() && (int)t.GetProperty("Winner",flags).GetValue(model)==-1,"simultaneous knockout draws");
void Edge(){
 Start();Set(a,"Position",new Vector3(-6.58f,0,0));Set(a,"Velocity",Vector3.left*3);Go(2);
 Verify(Read<float>(a,"Teeter")>0 && Live(),"edge recovery window");
}
Edge();Set(a,"Input",Vector2.up);Go(40);
Verify(Read<float>(a,"Teeter")==0 && Pos(a).x>-6.45f && Live(),"move back onto platform");
Edge();Act(0,"Grip");Go(18);
Verify(Read<int>(a,"Grip")==2 && Read<float>(a,"Teeter")==0 && Pos(a).x>-6.60f && Live(),"grab a handle to save a fall");
Edge();Go(73);
Verify(!Live() && (int)t.GetProperty("Winner",flags).GetValue(model)==1,"missed save awards fall point");
Go(160);
Verify(Live()&&Read<int>(a,"HP")==150 && Read<float>(a,"Energy")==160 && Read<float>(a,"Teeter")==0,"round reset clears damage, fatigue and edge state");
Near();Set(a,"Facing",Vector3.left);Act(0,"Grip");Step();
Verify(Read<int>(a,"Grip")==0,"cannot grab rival behind back");
Near();Act(0,"Grip");Act(1,"Grip");Step();
Verify(Read<int>(a,"Grip")==1 && Read<int>(b,"Grip")==1,"mutual grips");
Act(0,"Release");Act(1,"Release");Step();
Verify(Read<int>(a,"Grip")==0 && Read<int>(b,"Grip")==0,"both can release");
Near();Act(0,"Grip");Step();Set(b,"Position",new Vector3(2.1f,0,0));Step();
Verify(Read<int>(a,"Grip")==0,"overextended grip breaks");
Start();Set(a,"Position",new Vector3(-6.4f,0,3));Set(a,"Velocity",Vector3.left*5);
float peak=0;bool rebound=false;
for(int i=0;i<18;i++){Step();peak=Mathf.Max(peak,-Pos(a).x);rebound|=Read<Vector3>(a,"Velocity").x>.2f;}
Verify(peak>6.47f && peak<6.6f && rebound && Live(),"spring compression and rebound");
Go(250);
Verify(Live() && Read<Vector3>(a,"Velocity").sqrMagnitude<.001f,"stable after rebound");
Start();Go(250);
Verify((Pos(a)-new Vector3(-1.65f,0,0)).sqrMagnitude<.00001f,"idle feet stay planted");
Set(a,"Input",Vector2.up);Go(10);Set(a,"Input",Vector2.zero);Go(45);
Verify(Pos(a).x>-.99f && Read<Vector3>(a,"Velocity").sqrMagnitude<.01f,"step and stop");
Near();Act(0,"Punch");Go(14);Go(23);
Verify(Read<int>(b,"HP")==135,"one hit per committed swing");
Near();Act(0,"Grip");Step();Set(b,"HP",0);Step();
Verify(Read<int>(a,"Grip")==0,"death breaks hold");
var scores=(int[])t.GetField("Score",flags).GetValue(model);
for(int n=2;n<=9;n++){Go(160);Set(b,"HP",0);Step();Verify(scores[0]==n && scores[1]==0,"score "+n);}
Verify(phase.GetValue(model).ToString()=="MatchOver","nine wins end match");
Act(1,"Rematch");Verify(scores[0]==9,"one vote preserves score");
Act(0,"Rematch");Verify(phase.GetValue(model).ToString()=="Ready" && scores[0]==0 && scores[1]==0 && Read<int>(a,"HP")==150,"both votes reset match");
Near();Act(0,"Punch");Go(9);Set(a,"Velocity",Vector3.right*4f);Step();
var fast=Read<Vector3>(b,"Velocity").x;
Go(4);
Verify(Read<Vector3>(b,"Tilt").magnitude>.08f,"heavy hit moves torso off base");
Go(75);
Verify(Read<Vector3>(b,"Tilt").magnitude<.002f && Live(),"posture self-corrects without a death");
Near();Act(0,"Punch");Go(10);
var still=Read<Vector3>(b,"Velocity").x;
Near();Set(a,"Facing",new Vector3(.8f,0,.6f));Act(0,"Punch");Go(10);
var glance=Read<Vector3>(b,"Velocity").x/.8f;
Verify(fast>still && still>glance && glance>0,"closing, square and glancing impulse ordering");
Near();Act(0,"Punch");Act(1,"Punch");Go(12);
Verify(Read<int>(a,"HP")==135 && Read<int>(b,"HP")==135 && Mathf.Abs((Read<Vector3>(a,"Velocity")+Read<Vector3>(b,"Velocity")).x)<.001f,"symmetric simultaneous impacts");
Near();Act(0,"Grip");Step();Go(5);
Verify(Read<Vector3>(a,"Velocity").x>0 && Read<Vector3>(b,"Velocity").x<0,"tension moves both fighters");
// Mid-rope is in reach of the ropes since v0.4.0, so stand clear of both.
Near();Set(a,"Position",new Vector3(4.9f,0,3.6f));Act(0,"Grip");Step();
Verify(Read<int>(a,"Grip")==0,"outside handle range");
Set(a,"Position",new Vector3(5.92f,0,1.4f));Act(0,"Grip");Step();
Verify(Read<int>(a,"Grip")==2,"takes handle");Act(0,"Release");Step();
Verify(Read<int>(a,"Grip")==0,"release handle");
Start();
for(int i=0;i<300;i++){
 Set(a,"Position",new Vector3(6.27f,0,2.1f));Set(a,"Velocity",Vector3.right*(3+i%17));Go(15);
 VerifyBounds();
}
void VerifyBounds(){
 if(!Live() || !(Mathf.Abs(Pos(a).x)<6.6f) || !(Read<Vector3>(a,"Tilt").magnitude<.251f))
   throw new Exception("lost stability");
}
Verify(Live(),"300 repeated rope contacts at speeds 3 through 19");
return results.ToArray();
