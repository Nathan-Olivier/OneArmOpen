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
// Each card against seven others on each arena, both attacking from close range.
int pairs=0,contacts=0;
float largest=0;
foreach (var map in new string[]{"Ring","Ice","Gym","Roof"}) {
    Map(map);
    int prior=contacts;
    for (int k=0;k<7;k++)for(int id=0;id<20;id++){
        Near();
        Set(a,"Cards",1 << id);
        Set(b,"Cards",1 << (id+k*3+1)%20);
        foreach(var fighter in ps){fighter.GetType().GetMethod("ResetCards",flags).Invoke(fighter,null);Set(fighter,"HP",(int)fighter.GetType().GetProperty("MaxHP",flags).GetValue(fighter));Set(fighter,"Energy",(float)fighter.GetType().GetProperty("MaxStamina",flags).GetValue(fighter));}
        Set(b,"GuardHeld",(id%3)==0);
        Act(0,"Punch");
        if(id%3!=0)Act(1,"Punch");
        for(int frame=0;frame<83 && Live();frame++){
            if(frame==25)Set(b,"GuardHeld",false);
            if(frame==45)Act(1,"Punch");
            Step();
            foreach(var fighter in ps) {
                if(!float.IsFinite(Pos(fighter).sqrMagnitude)||!float.IsFinite(Read<float>(fighter,"Energy")))throw new Exception("nonfinite root");
                if(Read<int>(fighter,"HP")<0||Read<int>(fighter,"HP")>150||Read<float>(fighter,"Energy")<0||Read<float>(fighter,"Energy")>160)throw new Exception("invalid resource");
                foreach(var v in Points(fighter)) {
                    if(!float.IsFinite(v.sqrMagnitude))throw new Exception("nonfinite pose");
                    largest=Mathf.Max(largest,v.magnitude);
                }
                foreach(byte value in Injury(fighter))if(value>100)throw new Exception("injury overflow");
            }
        }
        pairs++;
        if(Last(a)>=0||Last(b)>=0)contacts++;
    }
    Verify(contacts-prior==140,map+" all 140 pairings reached contact");
}
Verify(largest<3.8f,"bounded pose throughout "+pairs+" setups, max radius "+largest);
return results.ToArray();
