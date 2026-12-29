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
// Checks for v0.6.0 Impact: stamina, the host's record of a hit, and what the match screen reads from it.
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
var dice=new System.Random(5);
void Random(object m,Array p)
{
    for(int i=0;i<2;i++)
    {
        var me=p.GetValue(i);var to=Vector3.ProjectOnPlane(Get<Vector3>(p.GetValue(1-i),"Position")-Get<Vector3>(me,"Position"),Vector3.up);
        if(to.sqrMagnitude>.01f)Set(me,"Facing",Quaternion.Euler(0,(float)dice.NextDouble()*40-20,0)*to.normalized);
        if(dice.Next(12)==0)Set(me,"Input",Vector2.ClampMagnitude(new Vector2((float)dice.NextDouble()*2-1,(float)dice.NextDouble()*2-.6f),1));
        if(dice.Next(30)==0)Set(me,"GuardHeld",dice.Next(3)==0);
        if(dice.Next(25)==0)Set(me,"Pitch",(float)dice.NextDouble()*75-15);
        int r=dice.Next(60);if(r<6)Act(m,i,new[]{"Jab","Hook","Punch","Uppercut","Grip","Release"}[r]);if(r>50)Act(m,i,"Recover");
    }
}


int[] wins=new int[3],hits=new int[2],punches=new int[2],hurt=new int[2];
var watch=System.Diagnostics.Stopwatch.StartNew();int rounds=0;
for(;watch.Elapsed.TotalSeconds<45&&rounds<1500;rounds++)
{
    var g=New();var A=g.p.GetValue(0);var B=g.p.GetValue(1);Set(A,"Position",new Vector3(-1,0,0));Set(B,"Position",new Vector3(1,0,0));
    if(true)foreach(var q in new[]{A,B})Set(q,"HP",45);
    int i=0;for(;i<3000&&Phase(g.m)=="Fighting";i++){Random(g.m,g.p);tick.Invoke(g.m,null);}
    int a=Get<int>(A,"HP"),b=Get<int>(B,"HP");var win=F(g.m,"Winner");int w=Convert.ToInt32(win);if(Phase(g.m)=="Fighting")w=-1;wins[w<0?2:w]++;
    punches[0]+=Get<int>(A,"AttackId");punches[1]+=Get<int>(B,"AttackId");hits[0]+=Get<int>(B,"HitCount");hits[1]+=Get<int>(A,"HitCount");
}
return "rounds "+rounds+" wins p0 "+wins[0]+" p1 "+wins[1]+" none "+wins[2]+" punches "+punches[0]+"/"+punches[1]+" hits landed "+hits[0]+"/"+hits[1];
