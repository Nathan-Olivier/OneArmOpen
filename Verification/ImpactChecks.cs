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
void Shot(float elevation)
{
 Near();
 Set(a,"Pitch",elevation);
 Act(0,"Punch");
 Go(12);
}
Shot(0);
Verify(Last(b)==0 && Injury(b)[0]>0 && Injury(b)[1]>0,"head and neck");
Go(3);
Verify(((Vector3)Get(Get(b,"Body"),"Rotation")).magnitude>1,"head angular recoil");
Go(100);
Verify(((Vector3)Get(Get(b,"Body"),"Rotation")).magnitude<1,"neck damping");
Shot(17);
Verify(Last(b)>=2 && Last(b)<=4,"body shot, id "+Last(b));
Shot(39);
Verify(Last(b)>=9,"leg shot, id "+Last(b));
Near();Set(b,"GuardHeld",true);Act(0,"Punch");Go(14);
Verify(Last(b)==8 && Injury(b)[8]>0 && Injury(b)[7]>0,"guard absorbs contact at glove");
Near();Set(a,"Pitch",-58f);Act(0,"Punch");Go(13);
Verify(Last(b)==-1 && Read<float>(a,"Recover")>0,"overhead miss");
Near();Act(0,"Punch");Go(18);Act(0,"Punch");Go(8);
Verify(Read<float>(a,"Swing")>.6f,"late punch buffers");
Near();Set(b,"HP",25);Set(b,"Tilt",Vector3.right*.2f);Act(0,"PowerDown");Go(3);Act(0,"PowerUp");Go(24);
Verify(Read<float>(b,"Down")>0 && Live(),"heavy hit knocks down without a point");
Go(16);Verify(Points(b)[0].y<1.25f,"body yields at knockdown");
// Since v0.4.0 a knockdown ends by pressing, not by waiting.
for(int n=0;n<40;n++){Act(1,"Recover");Go(6);}
Verify(Read<float>(b,"Down")==0 && Points(b)[0].y>1.3f && Live(),"active stand-up");
Near();Act(0,"Grip");Step();Set(a,"Facing",Vector3.forward);Act(0,"Release");Step();
Verify(Read<int>(a,"Grip")==0 && Mathf.Abs(Read<Vector3>(b,"Velocity").z)>1,"turn release has throw momentum");
Near();Gear(a,"Hammer");Act(0,"Grip");Step();Verify(Read<int>(a,"Grip")==0,"item occupies glove");
Act(0,"Release");Step();Act(0,"Grip");Step();Verify(Read<int>(a,"Grip")==1,"can drop hammer then grip");
Start();Gear(a,"Hook");Act(0,"Grip");Step();Verify(Read<int>(a,"Grip")==1 && Read<Vector3>(b,"Velocity").x<0,"hook pulls from spawn");
Near();Set(b,"Position",new Vector3(1.59f,0,0));Gear(a,"Spring");Act(0,"Punch");Go(14);Verify(Last(b)>=0,"spring reach");
Start();Set(a,"Velocity",Vector3.right*3);Go(8);float normal=Read<Vector3>(a,"Velocity").x;
Map("Ice");Start();Set(a,"Velocity",Vector3.right*3);Go(8);Verify(Read<Vector3>(a,"Velocity").x>normal+1,"ice slides farther");
Map("Gym");Start();Set(a,"Position",new Vector3(-3.3f,0,-2.7f));Step();Verify(Read<Vector3>(a,"Velocity").y>2,"timed launch pad");
Map("Roof");Start();Set(a,"Position",new Vector3(0,0,-4.65f));Go(30);Verify(Live(),"narrow bridge");
Set(a,"Position",new Vector3(0,0,3));Go(30);Verify(!Live() && Read<int>(a,"HP")==0,"roof void");
Map("Ring");SetModel("DraftEnabled",true);Near();Set(a,"HP",0);Set(b,"HP",0);Go(160);Verify(Live(),"no picks after draw");
for(int n=0;n<8;n++){
 Set(b,"Spared",true);Set(b,"HP",0);Go(110);
 Verify(Phase()=="Draft","draft after point "+(n+1));
 var offer=Read<int[]>(a,"Offers");
 bool both=Read<int>(a,"Choice")==-1;var own=(int[])Read<int[]>(b,"Offers").Clone();offer=(int[])offer.Clone();
 Verify(own[0]!=own[1] && own[1]!=own[2] && own[0]!=own[2] && Array.TrueForAll(own,o=>o>=0 && o<20),"three different cards");int expected=both?1<<offer[0]:0,before=Read<int>(a,"Cards");
 Act(0,"First");Act(0,"Second");Act(1,"Third");Act(1,"First");Go(98);
 Verify(Live() && both==(n%3==0) && (both?(Read<int>(a,"Cards")&expected)!=0:Read<int>(a,"Cards")==before) && (Read<int>(b,"Cards")&1<<own[2])!=0 && Last(b)<0,"the loser picks, the winner in the first and every third deal, the first choice counts, wounds reset ("+n+" "+both+" "+string.Join(",",own)+" cards "+Read<int>(b,"Cards")+" winner "+Read<int>(a,"Cards")+")");
}
Set(b,"Spared",true);Set(b,"HP",0);Step();Verify(Phase()=="MatchOver","no draft on win");
Act(0,"Rematch");Act(1,"Rematch");Go(50);Verify(Get(b,"Gear").ToString()=="Glove" && Read<int>(a,"Cards")==0,"new match empty");
Set(a,"HP",0);Go(880);Verify(Live() && Read<int>(a,"Cards")!=0 && Read<int>(b,"Cards")!=0,"AFK auto-pick");
SetModel("DraftEnabled",false);Start();
float high=0;
for(int frame=0;frame<1800;frame++){
 Set(a,"Facing",Quaternion.Euler(0,frame*8%360,0)*Vector3.forward);
 if(frame%52==0)Act(0,"Punch");
 if(!Live())Start();
 Step();
 foreach(var v in Points(a)){
  if(!float.IsFinite(v.sqrMagnitude))throw new Exception("nonfinite joint");
  high=Mathf.Max(high,v.magnitude);
 }
}
Verify(high<3.8f,"1800 rotating ticks, maximum joint radius "+high);
return results.ToArray();
