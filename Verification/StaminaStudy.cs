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

// Compares stamina settings in simulated fights. Nothing here is a person: it shows tendencies, not fun.
var rt=asm.GetType("OneArmOpen.CombatRules");var nowField=rt.GetField("Now",flags);var saved=nowField.GetValue(null);
object Make(float cap,float rec,float back,int jab,int straight,int hook,int upper,int over,int charged,int run)
{
    var r=Activator.CreateInstance(rt,true);Set(r,"stamina",cap);Set(r,"recovery",rec);Set(r,"landedReturn",back);
    foreach(var (n,c) in new[]{("jab",jab),("straight",straight),("hook",hook),("uppercut",upper),("overhand",over),("charged",charged),("running",run)}){Set(F(r,n),"cost",c);}
    return r;
}
const int duels=120;
var options=new (string name,object rules)[]{
    ("A  today 140, 23/s",Make(140,23,0,11,22,25,24,32,43,29)),
    ("G  160, 28/s, 35% back, jab 9, heavies up",Make(160,28,.35f,9,20,28,26,36,50,31)),
    ("H  160, 28/s, 25% back, jab 9, heavies up",Make(160,28,.25f,9,20,28,26,36,50,31)),
};
try
{
foreach(var (name,rules) in options)
{
    nowField.SetValue(null,rules);float cap=Get<float>(rules,"stamina");var line=name+"\n   mash into thin air:";
    foreach(var kind in new[]{"Jab","Punch","Hook","Overhand","Charged"})
    {
        var g=New();var me=g.p.GetValue(1);var foe=g.p.GetValue(0);int first=-1,atEmpty=0,n=0,count=0;
        for(n=0;n<1000;n++)
        {
            Set(foe,"Position",new Vector3(-5,0,-5));Set(me,"Position",Vector3.zero);Set(me,"Velocity",Vector3.zero);
            int before=Get<int>(me,"AttackId");bool ready=Get<float>(me,"Swing")<=0&&Get<float>(me,"Recover")<=0;
            if(kind=="Overhand"||kind=="Charged"){float c=Get<float>(me,"Charge");if(ready&&c<=0)Act(g.m,1,"PowerDown");else if(c>(kind=="Charged"?.47f:.03f))Act(g.m,1,"PowerUp");}
            else if(ready)Act(g.m,1,kind);
            var price=(float)ft.GetMethod("Price",flags).Invoke(me,new object[]{Enum.Parse(asm.GetType("OneArmOpen.PunchKind"),kind=="Punch"?"Straight":kind)});
            if(ready&&Get<float>(me,"Energy")<price&&first<0)first=n;
            tick.Invoke(g.m,null);int d=Get<int>(me,"AttackId")-before;if(first<0)count+=d;else if(n>=500)atEmpty+=d;
        }
        line+="  "+kind+" "+count+" in "+(first*.02f).ToString("0.0")+"s then "+(atEmpty*6)+"/min;";
    }
    // Duels: who wins on health after 25 s.
    string Duel(string styleA,string styleB)
    {
        int winA=0,winB=0;float tiredA=0,tiredB=0,punchA=0,punchB=0;int all=0;
        for(int seed=0;seed<duels;seed++)
        {
            var dice=new System.Random(seed);var g=New();var styles=seed%2==0?new[]{styleA,styleB}:new[]{styleB,styleA};var resting=new bool[2];var combo=new int[2];
            for(int n=0;n<1250&&Phase(g.m)=="Fighting";n++)
            {
                all++;
                for(int i=0;i<2;i++)
                {
                    var me=g.p.GetValue(i);var foe=g.p.GetValue(1-i);var to=Vector3.ProjectOnPlane(Get<Vector3>(foe,"Position")-Get<Vector3>(me,"Position"),Vector3.up);float gap=to.magnitude;if(gap>.05f)Set(me,"Facing",to/gap);
                    float e=Get<float>(me,"Energy");string style=styles[i];if(F(me,"State").ToString()=="Downed"){if(n%10==0)Act(g.m,i,"Recover");continue;}
                    if(style=="wait"){if(e<cap*.3f)resting[i]=true;if(e>cap*.95f)resting[i]=false;}else if(style=="mix"){if(e<cap*.2f)resting[i]=true;if(e>cap*.5f)resting[i]=false;}
                    float side=Mathf.Sin(n*.05f+seed+i*2);Set(me,"Input",resting[i]?new Vector2(side*.7f,gap<2.6f?-1:0):new Vector2(side*.4f,gap>1.5f?1:gap<1.1f?-.4f:0));
                    bool ready=Get<float>(me,"Swing")<=0&&Get<float>(me,"Recover")<=0;if(resting[i]||gap>1.85f||dice.Next(5)!=0)continue;
                    if(style=="heavy"){if(Get<float>(me,"Charge")>0)Act(g.m,i,"PowerUp");else if(ready)Act(g.m,i,"PowerDown");}
                    else if(style=="jab")Act(g.m,i,"Jab");
                    else if(style=="hook")Act(g.m,i,"Hook");
                    else{var moves=new[]{"Jab","Punch","Jab","Hook","Uppercut"};if(Get<float>(me,"Link")>0){Act(g.m,i,F(me,"Kind").ToString()=="Jab"?(dice.Next(2)==0?"Punch":"Hook"):"Uppercut");}else if(ready)Act(g.m,i,moves[dice.Next(5)]);}
                }
                tick.Invoke(g.m,null);
                for(int i=0;i<2;i++){bool isA=styles[i]==styleA&&(styleA!=styleB||i==0);if(Get<float>(g.p.GetValue(i),"Energy")<11){if(isA)tiredA++;else tiredB++;}}
            }
            int a=styles[0]==styleA?0:1;var pa=g.p.GetValue(a);var pb=g.p.GetValue(1-a);punchA+=Get<int>(pa,"AttackId");punchB+=Get<int>(pb,"AttackId");
            int ha=Get<int>(pa,"HP"),hb=Get<int>(pb,"HP");if(ha>hb)winA++;else if(hb>ha)winB++;
        }
        return "  "+styleA+" "+winA+":"+winB+" "+styleB+" (punches "+(punchA/duels).ToString("0")+"/"+(punchB/duels).ToString("0")+", tired "+(100*tiredA/all).ToString("0")+"/"+(100*tiredB/all).ToString("0")+"%)";
    }
    line+="\n   empty to full "+(cap/Get<float>(rules,"recovery")).ToString("0.0")+" s\n   duels of 25 s:"+Duel("mix","heavy")+Duel("mix","jab")+Duel("mix","hook")+Duel("mix","wait");
    results.Add(line);
}
}
finally{nowField.SetValue(null,saved);}
return string.Join("\n",results);
