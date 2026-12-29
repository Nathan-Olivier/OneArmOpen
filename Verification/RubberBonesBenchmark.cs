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
// 50 Hz simulation only. No reflection, allocation from the harness or editor frame time in timed loop.
var advance=(Action)tick.CreateDelegate(typeof(Action),model);
var sw=new System.Diagnostics.Stopwatch();
var timings=new double[9];
Start();
for(int pass=-1;pass<timings.Length;pass++){
  Set(a,"Input",Vector2.zero);
  Set(a,"Velocity",Vector3.zero);
  Go(60);
  long allocated=GC.GetAllocatedBytesForCurrentThread();
  sw.Restart();
  for(int frame=0;frame<2000;frame++)advance();
  sw.Stop();
  allocated=GC.GetAllocatedBytesForCurrentThread()-allocated;
  if(!Live())throw new Exception("unexpected round transition");
  if(pass>=0)timings[pass]=sw.Elapsed.TotalMilliseconds/2;
  if(pass==8)results.Add("Idle allocated B/tick = "+allocated/2000.0);
}
Array.Sort(timings);
results.Add("2-player idle us/tick min,median,max = "+timings[0]+", "+timings[4]+", "+timings[8]);
for(int pass=-1;pass<9;pass++){
 Start();
 Set(a,"Input",Vector2.up);Set(b,"Input",Vector2.up);
 Set(a,"Facing",Vector3.forward);Set(b,"Facing",Vector3.back);
 var axes=new[]{ Vector3.forward,Vector3.right,Vector3.back,Vector3.left };
 // 4000 ticks. Only the Tick delegate is inside each timed interval.
 long elapsed=0,allocated=0;
 for(int block=0;block<200;block++){
    Set(a,"Facing",axes[block%4]);Set(b,"Facing",-axes[block%4]);
    long mem=GC.GetAllocatedBytesForCurrentThread();
    sw.Restart();for(int frame=0;frame<20;frame++)advance();sw.Stop();
    elapsed+=sw.ElapsedTicks;
    allocated+=GC.GetAllocatedBytesForCurrentThread()-mem;
    if(!Live())throw new Exception("unexpected motion transition");
 }
 if(pass>=0)timings[pass]=elapsed*250.0/System.Diagnostics.Stopwatch.Frequency;
 if(pass==8)results.Add("Moving allocated B/tick = "+allocated/4000.0);
}
Array.Sort(timings);
results.Add("2-player turns us/tick min,median,max = "+timings[0]+", "+timings[4]+", "+timings[8]);
Start(); Go(250);
var head=Points(a)[0];float sway=0;
for(int i=0;i<300;i++){advance();sway=Mathf.Max(sway,(Points(a)[0]-head).magnitude);}
results.Add("Idle head max delta m = "+sway+" root drift = "+(Pos(a)-new Vector3(-1.65f,0,0)).magnitude);
Set(a,"Facing",Vector3.forward);Set(a,"Input",Vector2.up);
float lift=0,roll=0;
for(int i=0;i<50;i++){
 advance();var j=Points(a);
 lift=Mathf.Max(lift,j[11].y,j[14].y);roll=Mathf.Max(roll,(j[0]-j[4]-Vector3.up*(j[0].y-j[4].y)).magnitude);
}
results.Add("Foot peak height m = "+lift+" head horizontal relative to hip m = "+roll);
Set(a,"Input",Vector2.zero);var brake=Pos(a);int n=0;
while(n<100 && Read<Vector3>(a,"Velocity").magnitude>.05f){advance();n++;}
results.Add("Release coast m = "+(Pos(a)-brake).magnitude+" time s = "+n*.02f);
Start();Set(a,"Input",Vector2.up);Go(20);Set(a,"Input",Vector2.down);n=0;
while(n<100 && Read<Vector3>(a,"Velocity").x>=0){advance();n++;}
results.Add("Reverse ms = "+n*20);
Near();var shoulder=Points(a)[5]-Points(a)[2];float wind=0;
Act(0,"Punch");
for(int i=0;i<11;i++){advance();wind=Mathf.Max(wind,Vector3.Angle(shoulder,Points(a)[5]-Points(a)[2]));}
results.Add("Shoulder travel through windup deg = "+wind);
return results.ToArray();
