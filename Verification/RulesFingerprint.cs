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

// Fingerprint of many random fights with every card. Every fourth fight has none. Same rules give the same fingerprint.
// It plays with the settings assets, as the game does, so a moved slider shows up as well.
// Run it before and after moving code that must not change a fight. After a wanted rule change, store the new value here.
var nowField=typeof(OneArmOpen.CombatRules).GetField("Now",flags);var inCode=nowField.GetValue(null);nowField.SetValue(null,Resources.Load<OneArmOpen.CombatSettings>("Impact").rules);
var falls=Resources.Load<OneArmOpen.KnockdownSettings>("DownButNotOut").rules;var drives=Resources.Load<OneArmOpen.RubberBonesSettings>("RubberBones").drives;
try{
// The second one is the same with sprints and quick steps.
// PLAIN true plays the same fights without any card, to show that cards alone make the difference.
const bool PLAIN=false;
var stored=new[]{"14ac3e57040292a9","a388e26f1afb4cfb"};var lines=new List<string>();
foreach(bool feet in new[]{false,true}){
ulong hash=14695981039346656037;void Mix(float v){unchecked{hash=(hash^(uint)BitConverter.SingleToInt32Bits(v))*1099511628211;}}
int hits=0,downs=0,ends=0,steps=0;var kinds=new Dictionary<string,int>();
for(int fight=0;fight<240;fight++)
{
    var dice=new System.Random(fight*7+1);var g=New();
    for(int i=0;i<2;i++){var f=g.p.GetValue(i);Set(f,"Rules",falls);Set(F(f,"Body"),"Tune",drives);int cards=0;if(!PLAIN&&fight%4!=0)foreach(var (from,to) in new[]{(0,6),(6,11),(11,15),(15,20)})if(dice.Next(3)>0)cards|=1<<dice.Next(from,to);Set(f,"Cards",cards);ft.GetMethod("ResetCards",flags).Invoke(f,null);Set(f,"HP",Get<int>(f,"MaxHP"));Set(f,"Energy",Get<float>(f,"MaxStamina"));Set(f,"Position",new Vector3(i==0?-.8f:.8f,0,(float)dice.NextDouble()));}
    var hp=new[]{0,0};
    for(int n=0;n<700&&Phase(g.m)=="Fighting";n++)
    {
        steps++;
        for(int i=0;i<2;i++)
        {
            var me=g.p.GetValue(i);var to=Vector3.ProjectOnPlane(Get<Vector3>(g.p.GetValue(1-i),"Position")-Get<Vector3>(me,"Position"),Vector3.up);
            if(to.sqrMagnitude>.01f)Set(me,"Facing",Quaternion.Euler(0,(float)dice.NextDouble()*30-15,0)*to.normalized);
            if(dice.Next(12)==0)Set(me,"Input",Vector2.ClampMagnitude(new Vector2((float)dice.NextDouble()*2-1,(float)dice.NextDouble()*2-.4f),1));
            if(dice.Next(40)==0)Set(me,"GuardHeld",dice.Next(4)==0);
            if(feet){if(dice.Next(25)==0)Set(me,"SprintHeld",dice.Next(2)==0);if(dice.Next(45)==0)Act(g.m,i,"Dash");}
            int r=dice.Next(50);if(r<9)Act(g.m,i,new[]{"Jab","Hook","Punch","Uppercut","Grip","Release","PowerDown","PowerUp","Jab"}[r]);if(r>40)Act(g.m,i,"Recover");
        }
        tick.Invoke(g.m,null);
        for(int i=0;i<2;i++){var f=g.p.GetValue(i);var at=Get<Vector3>(f,"Position");Mix(at.x);Mix(at.y);Mix(at.z);Mix(Get<float>(f,"Energy"));Mix(Get<int>(f,"HP"));Mix(Get<float>(f,"Stun"));Mix(Get<float>(f,"Swing"));if(Get<int>(f,"HP")<hp[i]){hits++;string k=F(g.p.GetValue(1-i),"Kind").ToString();kinds[k]=kinds.TryGetValue(k,out int c)?c+1:1;}hp[i]=Get<int>(f,"HP");}
    }
    ends+=Phase(g.m)=="Fighting"?0:1;for(int i=0;i<2;i++)downs+=Get<int>(g.p.GetValue(i),"Knockdowns");
}
lines.Add((hash.ToString("x")==stored[feet?1:0]?"SAME RULES ":"RULES CHANGED ")+hash.ToString("x")+" steps "+steps+" hits "+hits+" knockdowns "+downs+" rounds ended "+ends+" | "+string.Join(" ",kinds.Select(k=>k.Key+" "+k.Value)));}
return string.Join("\n",lines);
}finally{nowField.SetValue(null,inCode);}
