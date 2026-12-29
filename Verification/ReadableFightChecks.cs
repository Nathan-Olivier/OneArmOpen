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

var rules=asm.GetType("OneArmOpen.CombatRules");var now=rules.GetField("Now",flags);var tune=now.GetValue(null);var kindType=asm.GetType("OneArmOpen.PunchKind");
float Rule(string n)=>Convert.ToSingle(F(tune,n));int Cost(string n)=>(int)F(F(tune,n),"cost");int Damage(string n)=>(int)F(F(tune,n),"damage");
(object m,object a,object b) Close(float gap=1.2f){var g=New();var a=g.p.GetValue(0);var b=g.p.GetValue(1);Set(a,"Position",new Vector3(-gap/2,0,0));Set(b,"Position",new Vector3(gap/2,0,0));return (g.m,a,b);}
void Go(object m,int n){for(int i=0;i<n;i++)tick.Invoke(m,null);}
void Until(object m,object who,int most=60){int id=Get<int>(who,"ResolvedId");for(int i=0;i<most&&Get<int>(who,"ResolvedId")==id;i++)tick.Invoke(m,null);}
// ---- Stamina ----
foreach(var (move,name) in new[]{("Jab","jab"),("Punch","straight"),("Hook","hook"),("Uppercut","uppercut")})
{
    var (m,a,b)=Close();Act(m,0,move);Until(m,a);float full=Rule("stamina"),cost=Cost(name),back=cost*Rule("landedReturn");
    Verify(F(a,"Outcome").ToString()=="Clean"&&Mathf.Abs(Get<float>(a,"Energy")-(full-cost+back))<.01f,move+" that lands costs "+cost+" and gives "+back+" back");
    (m,a,b)=Close();Set(b,"GuardHeld",true);Go(m,2);Act(m,0,move);Until(m,a);
    Verify(F(a,"Outcome").ToString()=="Block"&&Mathf.Abs(Get<float>(a,"Energy")-(full-cost))<.01f,move+" into a guard gives nothing back");
    (m,a,b)=Close(6);Act(m,0,move);Until(m,a);
    Verify(F(a,"Outcome").ToString()=="Miss"&&Mathf.Abs(Get<float>(a,"Energy")-(full-cost))<.01f,move+" into thin air gives nothing back");
}
{
    var (m,a,b)=Close();ft.GetMethod("Unbalance",flags).Invoke(b,new object[]{Vector3.right,9f});Set(b,"Position",new Vector3(.45f,0,0));Set(a,"Pitch",48f);Go(m,12);Set(b,"Position",new Vector3(.45f,0,0));Set(b,"Velocity",Vector3.zero);Act(m,0,"Jab");Until(m,a);
    Verify(F(a,"Outcome").ToString()=="Clean"&&Get<float>(a,"Energy")<=Rule("stamina")-Cost("jab")+.01f,"hitting a rival on the floor gives nothing back");
    (m,a,b)=Close(6);Set(a,"Energy",0f);Go(m,50);Verify(Mathf.Abs(Get<float>(a,"Energy")-Rule("recovery"))<.5f,"a rested second gives "+Rule("recovery")+" stamina");
    (m,a,b)=Close(6);Set(a,"Energy",Cost("jab")-2f);Act(m,0,"Jab");Go(m,1);Verify(Get<int>(a,"AttackId")==0,"too tired for a jab: nothing starts and nothing is spent");
    int Count(string kind){var (mm,p,q)=Close(8);int n=0;for(int i=0;i<900;i++){Set(p,"Position",new Vector3(-4,0,0));Set(p,"Velocity",Vector3.zero);bool ready=Get<float>(p,"Swing")<=0&&Get<float>(p,"Recover")<=0;var price=(float)ft.GetMethod("Price",flags).Invoke(p,new object[]{Enum.Parse(kindType,kind=="PowerDown"?"Overhand":kind=="Punch"?"Straight":kind)});if(ready&&Get<float>(p,"Energy")<price)break;if(kind=="PowerDown"){if(ready&&Get<float>(p,"Charge")<=0)Act(mm,0,"PowerDown");else if(Get<float>(p,"Charge")>.03f)Act(mm,0,"PowerUp");}else if(ready)Act(mm,0,kind);tick.Invoke(mm,null);}return Get<int>(p,"AttackId");}
    int jabs=Count("Jab"),straights=Count("Punch"),overhands=Count("PowerDown");
    Verify(jabs>=15&&straights>=6&&straights<=9&&overhands>=3&&overhands<=5,"from full, without a single hit: "+jabs+" jabs, "+straights+" straights or "+overhands+" overhands in a row");
}
// ---- Holding, dragging, throwing ----
{
    float Held(bool down,int cards=0){var (m,a,b)=Close(1.1f);if(down){ft.GetMethod("Unbalance",flags).Invoke(b,new object[]{Vector3.right,9f});Go(m,2);}Set(a,"Cards",cards);Act(m,0,"Grip");Go(m,2);Verify(Get<int>(a,"Grip")==1,"setup: holding");float e=Get<float>(a,"Energy");for(int i=0;i<25;i++){Set(a,"Position",new Vector3(-.55f,0,0));Set(b,"Position",new Vector3(.55f,0,0));Set(a,"Velocity",Vector3.zero);Set(b,"Velocity",Vector3.zero);tick.Invoke(m,null);}Verify(Get<int>(a,"Grip")==1,"setup: still holding");return (e-Get<float>(a,"Energy"))*2;}
    float hold=Held(false),drag=Held(true);Verify(Mathf.Abs(hold-9)<.05f&&Mathf.Abs(drag-14)<.05f,"a second of holding costs "+hold.ToString("0.0")+" and of dragging "+drag.ToString("0.0")+" stamina");
    float Thrown(float run,float turn){var (m,a,b)=Close(1.1f);Act(m,0,"Grip");Go(m,2);Set(a,"Energy",100f);Set(a,"Velocity",Vector3.right*run);Set(a,"TurnRate",turn);mt.GetMethod("Throw",flags).Invoke(null,new object[]{a,b});return 100-Get<float>(a,"Energy");}
    float light=Thrown(1.7f,0),heavy=Thrown(4,420);Verify(light>=14&&light<24&&Mathf.Abs(heavy-44)<.1f,"throws cost "+light.ToString("0.0")+" (light) to "+heavy.ToString("0.0")+" (heavy) stamina");
}
// ---- Trades and odd slider positions ----
{
    (float a,float b,int ha,int hb) Trade(float ea,float eb){var (m,a,b)=Close();foreach(var (f,e) in new[]{(a,ea),(b,eb)}){Set(f,"Cards",1<<19);Set(f,"Energy",e);Set(f,"HP",100);}Act(m,0,"Punch");Act(m,1,"Punch");Until(m,a);return (Get<float>(a,"Energy"),Get<float>(b,"Energy"),Get<int>(a,"HP"),Get<int>(b,"HP"));}
    var t=Trade(34,34);Verify(Mathf.Abs(t.a-t.b)<.001f&&t.ha==t.hb&&t.ha<100,"two vampires landing together treat both sides alike ("+t.a+" and "+t.b+" stamina, "+t.ha+" and "+t.hb+" health)");
    var odd=Activator.CreateInstance(tune.GetType(),true);Set(F(odd,"jab"),"windup",.8f);Set(odd,"guardKeep",40f);Set(odd,"guardStart",18f);Set(F(odd,"cards"),"glassPower",1.8f);Set(odd,"health",200);
    var describe=asm.GetType("OneArmOpen.Loadout").GetMethod("Describe",flags);string Card(int id){var (gain,price)=((string,string))describe.Invoke(null,new object[]{id});return gain+" "+price;}
    Verify(Card(4)=="Keep charging for up to 70 damage. All quick punches do half damage."&&Card(15)=="All punches do 50% more damage. Only 95 health instead of 150."&&Card(6).EndsWith("Only 110 stamina instead of 160.")&&Card(17).StartsWith("Below 50 health"),"cards state the real numbers: "+Card(4)+" | "+Card(15)+" | "+Card(6)+" | "+Card(17));
    Verify(Enumerable.Range(0,20).All(i=>!Card(i).Contains("{")),"no card shows a placeholder");
    try{now.SetValue(null,odd);Verify(Card(15).Contains("80% more")&&Card(15).EndsWith("instead of 200."),"cards follow changed settings");
        var (m,a,b)=Close();Act(m,0,"Jab");Until(m,a);Verify(F(a,"Outcome").ToString()=="Clean","a punch still lands when its windup is set longer than the punch");
        (m,a,b)=Close(6);Set(a,"Energy",30f);Set(a,"GuardHeld",true);int up=0;for(int i=0;i<10;i++){tick.Invoke(m,null);if(Get<bool>(a,"Guard"))up++;}Verify(up==10,"the guard stays up when its two limits are swapped");}
    finally{now.SetValue(null,tune);}
    var (m3,a3,b3)=Close();Act(m3,0,"Jab");Until(m3,a3);int counted=Get<int>(b3,"HitCount");mt.GetMethod("Wait",flags).Invoke(m3,null);Verify(counted==1&&Get<int>(b3,"HitCount")==0,"a new match starts without old hits");
}
// ---- The host's record of a hit ----
Vector3 Line(object who)=>Quaternion.LookRotation(Get<Vector3>(who,"StrikeDir"))*Quaternion.Euler(Get<float>(who,"StrikePitch"),0,0)*Vector3.forward; // the punch's real direction, sloping up or down
// The first point of the struck part that the punch line meets, found by walking along it in 1 mm steps. If the line passes
// beside the part, the nearest point of its surface. This does not use the game's own formula.
var pointField=bt.GetField("Point",flags);var before=new (Vector3 at,Vector3 head,Vector3[] points)[2];float furthest=0;
Vector3 Expected(int struck,object puncher,int part)
{
    var ray=Line(puncher); // walks past the reach of the arm too: a sliding rival can be a little further away than the glove went
   var from=before[1-struck].at+before[1-struck].head;var middle=before[struck].at+before[struck].points[part];float r=((float[])bt.GetField("Radius",flags).GetValue(null))[part];float near=9;var best=Vector3.zero;
    for(float t=0;t<=4;t+=.001f){var off=from+ray*t-middle;float d=off.magnitude;if(d<=r)return off;if(d<near){near=d;best=off;}}
    return best.normalized*r;
}
float Get2(object f)=>(float)ft.GetProperty("Radius",flags).GetValue(f);
int seen=0,lastHits=0,wrongDamage=0,wrongSpot=0,silent=0,blocks=0,counters=0,combos=0,rounds=0;var radius=(float[])bt.GetField("Radius",flags).GetValue(null);var live=New();var parts=new HashSet<int>();
object other=Activator.CreateInstance(ft,true);var text=game.GetMethod("HitText",flags);var note=game.GetMethod("HitNote",flags);var status=game.GetNestedType("Status",flags);var list=game.GetMethod("Statuses",flags);int same=0,different=0;var labels=new HashSet<string>();
string Screen(object f)
{
    // Everything the match screen writes about the local fighter, as text.
    var into=Array.CreateInstance(status,6);int n=(int)list.Invoke(null,new object[]{f,into});string t=Get<int>(f,"HP")+" "+Mathf.FloorToInt(Get<float>(f,"Energy")+.006f)+" "+(int)Mathf.Round(Get<float>(f,"Progress"))+"/"+Get<int>(f,"Need")+" "+F(f,"State")+" "+F(f,"Gear");
    for(int i=0;i<n;i++){t+=" | "+F(into.GetValue(i),"Text");labels.Add((string)F(into.GetValue(i),"Text"));}
    return t+" # "+text.Invoke(null,new object[]{f,Get<int>(f,"HitTotal")})+" "+note.Invoke(null,new[]{f});
}
for(int i=0;i<16000;i++)
{
    var hp=new[]{Get<int>(live.p.GetValue(0),"HP"),Get<int>(live.p.GetValue(1),"HP")};var total=new[]{Get<int>(live.p.GetValue(0),"HitTotal"),Get<int>(live.p.GetValue(1),"HitTotal")};var count=new[]{Get<int>(live.p.GetValue(0),"HitCount"),Get<int>(live.p.GetValue(1),"HitCount")};
    Random(live.m,live.p);
    for(int k=0;k<2;k++){var f=live.p.GetValue(k);var body=F(f,"Body");before[k]=(Get<Vector3>(f,"Position"),((Vector3[])pointField.GetValue(body))[0],(Vector3[])((Vector3[])pointField.GetValue(body)).Clone());}
    tick.Invoke(live.m,null);
    for(int k=0;k<2;k++)
    {
        var f=live.p.GetValue(k);int lost=hp[k]-Get<int>(f,"HP");bool counted=Get<int>(f,"HitCount")!=count[k];
        if(counted)
        {
            seen++;int part=Get<int>(F(f,"Body"),"LastZone");parts.Add(part);int dealt=Get<int>(f,"HitTotal")-total[k]&255;string cause=F(f,"Cause").ToString();if(cause=="Health")lastHits++;if(dealt!=lost&&cause!="RingOut"&&cause!="Technical")wrongDamage++;
            var spot=Get<Vector3>(f,"HitSpot");if(F(f,"HitResult").ToString()!="Block"){float off=(spot-Expected(k,live.p.GetValue(1-k),part)).magnitude;furthest=Mathf.Max(furthest,off);if(off>.03f)wrongSpot++;}
            string r=F(f,"HitResult").ToString();if(r=="Block")blocks++;if(r=="Counter")counters++;if(Get<int>(f,"HitDepth")>1)combos++;
        }
        else if(lost>0&&Phase(live.m)=="Fighting")silent++;
        if(i%3==0||counted)
        {
            var w=new FastBufferWriter(1024,Allocator.Temp);write.Invoke(null,new object[]{w,f});var rd=new FastBufferReader(w,Allocator.Temp);read.Invoke(null,new object[]{rd,copy});rd.Dispose();w.Dispose();
            string mine=Screen(f),theirs=Screen(copy);if(mine==theirs)same++;else{different++;if(different<4)results.Add("INFO differs: "+mine+"  <>  "+theirs);}
        }
    }
    if(Phase(live.m)!="Fighting"){rounds++;live=New();}
}
Verify(seen>100&&wrongDamage==0&&silent==0,"every hit in random fights is recorded once with the health it took ("+seen+" hits, "+blocks+" blocked, "+counters+" counters, "+combos+" in combos, "+lastHits+" ended the round)");
Verify(wrongSpot==0&&parts.Count>5,"every point of contact is where the punch line first meets the struck part, worked out a second way ("+parts.Count+" different parts, largest difference "+(furthest*100).ToString("0.0")+" cm, "+wrongSpot+" wrong)");
Verify(different<=same/200,"host and guest screens say the same about a fighter ("+same+" equal, "+different+" differ by rounding)");
// ---- Words on the screen ----
{
    var (m,a,b)=Close();Act(m,0,"Hook");Until(m,a);string said=(string)text.Invoke(null,new object[]{b,Get<int>(b,"HitTotal")});int dealt=(int)Rule("health")-Get<int>(b,"HP");
    Verify(said.EndsWith(" \u2014 "+dealt+" DAMAGE")&&!said.StartsWith("BLOCKED"),"a hit names the part and the damage: "+said);
    (m,a,b)=Close();Set(b,"GuardHeld",true);Go(m,2);Act(m,0,"Hook");Until(m,a);Verify((string)text.Invoke(null,new object[]{b,Get<int>(b,"HitTotal")})=="BLOCKED \u2014 "+Rule("blockDamage")+" DAMAGE","a blocked hit says so");
    string One(Action<object> change){var x=New().p.GetValue(0);change(x);var into=Array.CreateInstance(status,6);int n=(int)list.Invoke(null,new object[]{x,into});return string.Join(",",Enumerable.Range(0,n).Select(i=>(string)F(into.GetValue(i),"Text")));}
    Verify(One(x=>{})=="","a fresh fighter has no status labels");
    foreach(var (want,change) in new (string,Action<object>)[]{("STAGGERED",x=>Set(x,"State",Enum.Parse(F(x,"State").GetType(),"Staggered"))),("PROTECTED",x=>Set(x,"State",Enum.Parse(F(x,"State").GetType(),"StandingAgain"))),("STUN",x=>Set(x,"Stun",40f)),("OFF BALANCE",x=>Set(x,"Open",.3f)),("WINDED",x=>Set(x,"Energy",3f)),("GUARD UP",x=>Set(x,"Guard",true)),("HEAD HURT",x=>Get<byte[]>(F(x,"Body"),"Injury")[1]=40),("BODY HURT",x=>Get<byte[]>(F(x,"Body"),"Injury")[3]=40),("WEAK ARM",x=>Get<byte[]>(F(x,"Body"),"Injury")[6]=40),("SORE LEGS",x=>Get<byte[]>(F(x,"Body"),"Injury")[13]=40)})
    {string got=One(change);Verify(got==want,"status label "+want+(got==want?"":" got "+got));}
}
// ---- The look-ahead of a guest never shows damage ----
{
    var guess=Activator.CreateInstance(mt,true);var gp=(Array)F(guess,"Players");var load=mt.GetMethod("LoadMotion",flags);var see=mt.GetMethod("Foresee",flags);var order=ft.GetMethod("Order",flags);
    var (m,a,b)=Close();load.Invoke(guess,new object[]{F(m,"Map"),0f,(Array)F(m,"Players")});order.Invoke(gp.GetValue(1),new object[]{Enum.Parse(moveType,"Hook"),null,5});bool landed=false;
    for(int i=0;i<40;i++){see.Invoke(guess,new object[]{1,Vector2.zero,-90f,0f,false,false});landed|=Get<bool>(gp.GetValue(1),"Impact");}
    Verify(landed&&Get<int>(gp.GetValue(0),"HitCount")==0&&Get<int>(gp.GetValue(0),"HP")==Get<int>(a,"HP"),"a punch that reaches the rival in the look-ahead takes no health and records no hit");
}
// ---- What the last hit of a round shows ----
{
    var (m,a,b)=Close();Set(b,"HP",5);int t0=Get<int>(b,"HitTotal");Act(m,0,"PowerDown");Go(m,4);Act(m,0,"PowerUp");Until(m,a);int took=Get<int>(b,"HitTotal")-t0&255;
    Verify(Get<int>(b,"HP")==0&&took==5&&((string)text.Invoke(null,new object[]{b,took})).EndsWith("5 DAMAGE"),"an overhand that ends the round shows the 5 health it took");
    (m,a,b)=Close();t0=Get<int>(b,"HitTotal");Act(m,0,"Jab");Until(m,a);took=Get<int>(b,"HitTotal")-t0&255;int left=Get<int>(b,"HP");Set(b,"Position",new Vector3(0,-30,0));Go(m,1);
    Verify(took==150-left&&left>100&&Get<int>(b,"HP")==0&&(Get<int>(b,"HitTotal")-t0&255)==took,"falling out of the ring adds nothing to the damage of the hits before it ("+took+")");
    (m,a,b)=Close();Set(b,"HitTotal",250);Act(m,0,"Jab");Until(m,a);Verify((Get<int>(b,"HitTotal")-250&255)==150-Get<int>(b,"HP"),"the running total keeps working when it starts again at zero");
}
// ---- Host and guest must follow the same settings ----
{
    var print=asm.GetType("OneArmOpen.SettingsPrint").GetMethod("Of",flags);ulong Of(params object[] s)=>(ulong)print.Invoke(null,new object[]{s});
    object Tune()=>new OneArmOpen.RubberDrives();object Fall()=>new OneArmOpen.KnockdownRules();object Combat()=>new OneArmOpen.CombatRules();
    ulong same=Of(Combat(),Fall(),Tune());Verify(same==Of(Combat(),Fall(),Tune())&&same!=0,"equal settings give the same number");
    int fields=0,missed=0;void Try(Func<object> make,Func<object,object> part)
    {
        foreach(var field in part(make()).GetType().GetFields(BindingFlags.Public|BindingFlags.Instance))
        {
            if(field.FieldType.IsClass)continue;var whole=make();var o=part(whole);var v=field.GetValue(o);field.SetValue(o,v is float x?x+.01f:v is int n?n+1:(object)!(bool)v);fields++;
            if(Of(whole is OneArmOpen.CombatRules?whole:Combat(),whole is OneArmOpen.KnockdownRules?whole:Fall(),whole is OneArmOpen.RubberDrives?whole:Tune())==same)missed++;
        }
    }
    Try(Combat,o=>o);Try(Fall,o=>o);Try(Tune,o=>o);foreach(var f in typeof(OneArmOpen.CombatRules).GetFields(BindingFlags.Public|BindingFlags.Instance).Where(f=>f.FieldType.IsClass))Try(Combat,o=>f.GetValue(o));
    Verify(missed==0&&fields>200,"changing any one of "+fields+" settings changes the number");
}
// ---- Settings ----
{
    var changed=Activator.CreateInstance(rules,true);var jab=F(changed,"jab");Set(jab,"damage",20);Set(jab,"cost",1);Set(changed,"health",80);
    try{now.SetValue(null,changed);var (m,a,b)=Close();int before=Get<int>(b,"HP");Act(m,0,"Jab");Until(m,a);Verify(before==80&&before-Get<int>(b,"HP")>=14&&Get<float>(a,"Energy")>Rule("stamina")-1.1f,"changed settings take effect at once (health 80, jab damage 20: took "+(before-Get<int>(b,"HP"))+")");}
    finally{now.SetValue(null,tune);}
    var asset=Resources.Load<OneArmOpen.CombatSettings>("Impact");Verify(asset&&!asset.feedback.soundEffects,"sound effects are off and the settings asset loads");
    // The checks play with the numbers in code and the game with the assets, so the two must agree. After moving a slider for good, copy it into the code.
    string Apart(object file,object code){var l=new List<string>();foreach(var f in file.GetType().GetFields(BindingFlags.Public|BindingFlags.Instance)){object x=f.GetValue(file),y=f.GetValue(code);if(f.FieldType.IsClass){string deep=Apart(x,y);if(deep.Length>0)l.Add(f.Name+"."+deep);}else if(!x.Equals(y))l.Add(f.Name+" "+x+" in the asset, "+y+" in code");}return string.Join("; ",l);}
    string apart=Apart(asset.rules,new OneArmOpen.CombatRules())+Apart(asset.feedback,new OneArmOpen.FeedbackRules())+Apart(Resources.Load<OneArmOpen.KnockdownSettings>("DownButNotOut").rules,new OneArmOpen.KnockdownRules())+Apart(Resources.Load<OneArmOpen.RubberBonesSettings>("RubberBones").drives,new OneArmOpen.RubberDrives());
    Verify(apart.Length==0,"the settings assets equal the numbers in code"+(apart.Length>0?": "+apart:""));
}
results.Add("INFO status labels met in random fights: "+string.Join(", ",labels.OrderBy(x=>x)));
return results.Count(r=>r.StartsWith("PASS"))+" passed\n"+string.Join("\n",results);
