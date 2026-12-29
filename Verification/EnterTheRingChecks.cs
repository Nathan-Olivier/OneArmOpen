using System; using System.Linq; using System.Reflection; using System.Collections.Generic; using UnityEngine;
// Editor check for v0.8.0: the one-button punch, the held start and the key settings. Simulated inputs.
const BindingFlags flags=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance|BindingFlags.Static;
var results=new List<string>(); int bad=0;
void Check(bool ok,string text){if(!ok)bad++;results.Add((ok?"PASS ":"FAILED ")+text);}
var asm=typeof(OneArmOpen.RingGame).Assembly; var mt=asm.GetType("OneArmOpen.RingMatch"); var ft=mt.GetNestedType("Fighter",BindingFlags.NonPublic);
var moveType=mt.GetNestedType("Move",BindingFlags.NonPublic);
object F(object o,string n){var f=o.GetType().GetField(n,flags);return f!=null?f.GetValue(o):o.GetType().GetProperty(n,flags).GetValue(o);}
void Set(object o,string n,object v){var f=o.GetType().GetField(n,flags);if(f!=null)f.SetValue(o,v);else o.GetType().GetProperty(n,flags).SetValue(o,v);}
T Get<T>(object o,string n)=>(T)F(o,n);
var tick=mt.GetMethod("Tick",flags);
object m=null,a=null,b=null;
void Go(int n){for(int i=0;i<n;i++)tick.Invoke(m,null);}
string Phase()=>F(m,"Phase").ToString();
void Act(int who,string move)=>mt.GetMethod("Queue",flags).Invoke(m,new object[]{who,Enum.Parse(moveType,move)});
void New(float gap=1.38f)
{
    m=Activator.CreateInstance(mt,true);mt.GetMethod("Begin",flags).Invoke(m,null);
    while(Phase()!="Fighting")Go(1);
    var p=(Array)F(m,"Players");a=p.GetValue(0);b=p.GetValue(1);
    Set(a,"Position",new Vector3(-gap/2,0,0));Set(b,"Position",new Vector3(gap/2,0,0));
}
string Kind()=>F(a,"Kind").ToString();
// Click every few steps, like somebody who hammers the button. Returns the punches that came out.
List<string> Mash(int steps,int every,Vector2 walk,bool aim=true)
{
    var list=new List<string>();int id=Get<int>(a,"AttackId");
    for(int i=0;i<steps;i++)
    {
        if(aim){var to=Get<Vector3>(b,"Position")-Get<Vector3>(a,"Position");to.y=0;Set(a,"Facing",to.normalized);}
        Set(a,"Input",walk);if(i%every==0)Act(0,"Auto");Go(1);
        if(Get<int>(a,"AttackId")!=id){id=Get<int>(a,"AttackId");list.Add(Kind()+Get<int>(a,"Depth"));}
    }
    return list;
}
New();Act(0,"Auto");Go(1);Check(Kind()=="Jab"&&Get<int>(a,"AttackId")==1,"the first click is a jab");
foreach(int every in new[]{1,2,3,5,8,11})
{
    New();var got=Mash(60,every,Vector2.zero);
    Check(got.Take(3).SequenceEqual(new[]{"Jab1","Hook2","Uppercut3"}),"clicking every "+every*20+" ms gives jab, hook, uppercut: "+string.Join(" ",got));
}
New();var forward=Mash(40,4,Vector2.up);Check(forward.Count>1&&forward[0]=="Jab1"&&(forward[1]=="Straight2"||forward[1]=="Running2"),"pressing forward continues with a straight: "+string.Join(" ",forward));
New(9);Set(a,"Input",Vector2.up);for(int i=0;i<40;i++){Set(a,"Input",Vector2.up);Go(1);}Act(0,"Auto");Go(1);Check(Kind()=="Jab","while walking the click stays a quick jab");
New(9);Set(a,"SprintHeld",true);for(int i=0;i<30;i++){Set(a,"Input",Vector2.up);Go(1);}Act(0,"Auto");Go(1);Check(Kind()=="Running","in a sprint the click is a running punch");
New();Set(a,"Energy",30f);Set(a,"RestDelay",3f);var tired=Mash(30,3,Vector2.zero);Check(tired.Count>=2&&tired.All(k=>k.StartsWith("Jab")),"too tired for a hook it stays with jabs: "+string.Join(" ",tired));
New();Set(a,"Energy",5f);Set(a,"RestDelay",3f);Check(Mash(20,3,Vector2.zero).Count==0,"without stamina nothing happens");
New(4);var air=Mash(60,3,Vector2.zero);Check(air.Count>1&&air.All(k=>k=="Jab1"),"in thin air it never becomes a combo: "+string.Join(" ",air));
New();Set(a,"GuardHeld",true);Go(3);Act(0,"Auto");Go(3);Check(Get<int>(a,"AttackId")==0,"no punch from behind the guard");
New();Act(0,"Auto");Go(3);Act(0,"Auto");Go(3);Check(Get<int>(a,"AttackId")==1&&Get<float>(a,"Buffer")>0,"an early click waits");Go(30);Check(Get<int>(a,"AttackId")==2&&Kind()=="Hook","and becomes the next punch of the combo");
New();Act(0,"Jab");Go(3);Act(0,"Hook");Go(30);Check(Get<int>(a,"AttackId")==2&&Kind()=="Hook","an early click of a classic punch waits its turn too");
Check((int)Enum.Parse(moveType,"Auto")<=15,"the waiting punch still fits into the message");
// Same punches, same prices as with the classic buttons: 9 + 28, and 40% back for two hits.
New();Set(a,"RestDelay",3f);float before=Get<float>(a,"Energy");Mash(26,3,Vector2.zero);Check(Mathf.Abs(before-Get<float>(a,"Energy")-37*.6f)<.01f,"a jab and a hook cost what they always cost: "+(before-Get<float>(a,"Energy")));

// The easy click while holding: it throws or lets go, and never takes hold.
foreach(bool rope in new[]{false,true})foreach(int apart in new[]{1,3,6,12})
{
    New(1.2f);if(rope){Set(a,"Position",new Vector3(-5.6f,0,5.6f));Set(b,"Position",new Vector3(-4.4f,0,5.6f));}
    Act(0,"Grip");Go(1);bool held=Get<int>(a,"Grip")==1;Go(6);
    Act(0,"Auto");Go(1);bool free=Get<int>(a,"Grip")==0&&Get<int>(a,"AttackId")==0;Go(apart-1);
    Act(0,"Auto");Go(1);int grip=Get<int>(a,"Grip"),punches=Get<int>(a,"AttackId");Go(20);
    Check(held&&free&&grip==0&&punches==1&&Get<int>(a,"Grip")==0,(rope?"at the ropes":"in the open")+", two easy clicks "+apart*20+" ms apart let go and punch: "+held+" "+free+" "+grip+" "+punches);
}
New(1.2f);Act(0,"Grip");Go(4);for(int i=0;i<8;i++){Set(a,"Facing",Quaternion.Euler(0,9,0)*Get<Vector3>(a,"Facing"));Go(1);}float held0=Get<float>(a,"Energy");Act(0,"Auto");Go(1);
Check(Get<int>(a,"Grip")==0&&Get<float>(a,"Energy")<held0-3&&Get<Vector3>(b,"Velocity").magnitude>1,"an easy click while turning is a real throw");
New(1.2f);Set(a,"Position",new Vector3(-5.6f,0,5.6f));Set(b,"Position",new Vector3(3,0,0));Act(0,"Grip");Go(3);Check(Get<int>(a,"Grip")==2,"holding the ropes");Act(0,"Auto");Go(2);Check(Get<int>(a,"Grip")==2&&Get<int>(a,"AttackId")==0,"an easy click does not let go of the ropes");
New(1.2f);Act(0,"Grip");Go(4);Act(0,"Jab");Go(3);Check(Get<int>(a,"Grip")==1&&Get<int>(a,"AttackId")==0,"the classic punches still do nothing while holding");

// The guest's look-ahead: after a sure hit the next click is the same linked punch as on the host.
{
    var load=mt.GetMethod("LoadMotion",flags);var see=mt.GetMethod("Foresee",flags);var order=ft.GetMethod("Order",flags);var auto=Enum.Parse(moveType,"Auto");
    foreach(float gap in new[]{1.3f,1.38f,3f})foreach(bool block in new[]{false,true})
    {
        New(gap);Set(b,"GuardHeld",block);Go(3);
        var ahead=Activator.CreateInstance(mt,true);load.Invoke(ahead,new object[]{F(m,"Map"),0f,F(m,"Players")});var me=((Array)F(ahead,"Players")).GetValue(0);
        string own="",real="";int ownId=0,realId=0;
        for(int i=0;i<26;i++)
        {
            if(i==0||i==10){order.Invoke(me,new object[]{auto,null,i+1});Act(0,"Auto");}
            see.Invoke(ahead,new object[]{0,Vector2.zero,90f,0f,false,false});Go(1);
            if(Get<int>(me,"AttackId")!=ownId){ownId=Get<int>(me,"AttackId");own+=F(me,"Kind")+" ";}
            if(Get<int>(a,"AttackId")!=realId){realId=Get<int>(a,"AttackId");real+=Kind()+" ";}
        }
        Check(own==real&&own.Length>0,"500 ms ahead, "+gap+" m"+(block?", rival guards":"")+": the guest draws "+own+"and the host throws "+real);
    }
}

// The start.
m=Activator.CreateInstance(mt,true);Check(Get<float>(m,"Opening")==0,"a match on its own has no long way in");
Set(m,"Opening",3.4f);mt.GetMethod("Begin",flags).Invoke(m,null);Check(Mathf.Approximately(Get<float>(m,"Timer"),3.4f),"the first round begins with the way in");
Set(m,"Hold",true);Go(500);Check(Phase()=="Ready"&&Mathf.Approximately(Get<float>(m,"Timer"),3.4f),"while held the clock stands still, for as long as it takes");
Act(0,"Jab");Act(1,"Jab");Go(5);Check(((Array)F(m,"Players")).Cast<object>().All(p=>Get<int>(p,"AttackId")==0),"nobody can punch before the bell");
Set(m,"Hold",false);Go(169);Check(Phase()=="Ready","3.4 s after the release it is not over yet");Go(2);Check(Phase()=="Fighting","then the fight begins");
Set(m,"Hold",true);Go(3);Check(Phase()=="Fighting","a hold during the fight does nothing");Set(m,"Hold",false);
Set(((Array)F(m,"Players")).GetValue(1),"HP",0);Go(1);while(Phase()!="Ready")Go(1);Check(Get<float>(m,"Timer")<1,"later rounds start quickly");
mt.GetMethod("Wait",flags).Invoke(m,null);Check(Phase()=="Waiting"&&Get<int>(m,"Round")==0,"a start can be called off");

// Keys. The component is made by hand, so its Awake never runs in the editor.
var gt=typeof(OneArmOpen.RingGame);var saved=new[]{"controls.easy","controls.classic"}.ToDictionary(k=>k,k=>PlayerPrefs.GetString(k,null));bool hadStyle=PlayerPrefs.HasKey("controls.style");int style=PlayerPrefs.GetInt("controls.style",0);
var holder=new GameObject("Key check"){hideFlags=HideFlags.HideAndDontSave};
try
{
    foreach(var k in saved.Keys)PlayerPrefs.DeleteKey(k);
    var g=holder.AddComponent<OneArmOpen.RingGame>();var act=asm.GetType("OneArmOpen.Act");
    void Style(bool easy)=>gt.GetMethod("SetStyle",flags).Invoke(g,new object[]{easy});
    void Key(string what,int code)=>gt.GetMethod("SetKey",flags).Invoke(g,new object[]{Enum.Parse(act,what),code});
    int Main(string what)=>((int[])gt.GetField("keys",flags).GetValue(g))[(int)Enum.Parse(act,what)*2];
    int K(string n)=>(int)Enum.Parse(typeof(UnityEngine.InputSystem.Key),n);
    var names=Enum.GetNames(act);
    foreach(bool easy in new[]{true,false}){Style(easy);Check(names.All(n=>Main(n)>0),(easy?"easy":"classic")+" style has a key for everything");}
    Check(Main("Grab")==K("E")&&Main("Heavy")==K("F"),"classic keeps the old keys");
    Style(true);Check(Main("Punch")==1000&&Main("Heavy")==1001&&Main("Guard")==K("C")&&Main("Sprint")==K("LeftShift")&&Main("Dodge")==K("Space"),"easy: left punches, right hits hard, C guards, shift sprints, space steps aside");
    Key("Guard",K("V"));Check(Main("Guard")==K("V"),"a key can be changed");
    Style(false);Check(Main("Guard")==K("C"),"the other style keeps its own keys");Style(true);Check(Main("Guard")==K("V"),"the change is remembered");
    Key("Grab",K("V"));Check(Main("Grab")==K("V")&&Main("Guard")!=K("V")&&Main("Guard")>0,"a key taken from another action leaves that one with a key");
    Key("Punch",1001);Check(Main("Punch")==1001&&Main("Heavy")!=1001&&Main("Heavy")>0,"mouse buttons can be swapped");
    foreach(var n in names){Key(n,K("Escape"));}Check(names.All(n=>Main(n)!=K("Escape")),"escape stays the way out");
    var random=new System.Random(4);var pool=new[]{1000,1001,1002,K("A"),K("B"),K("C"),K("Space"),K("LeftShift"),K("E"),K("Q")};bool all=true;
    for(int i=0;i<400;i++){Key(names[random.Next(names.Length)],pool[random.Next(pool.Length)]);var fight=names.Where(n=>n!="GetUp").Select(Main).ToArray();all&=fight.All(c=>c>0)&&fight.Distinct().Count()==fight.Length&&Main("GetUp")>0&&Main("GetUp")!=Main("Grab")&&Main("GetUp")!=Main("Drop");}
    Check(all,"400 random changes never leave an action without a key or one key with two jobs");
    gt.GetMethod("ResetKeys",flags).Invoke(g,null);Check(Main("Punch")==1000&&Main("Guard")==K("C"),"the usual keys come back");
    PlayerPrefs.SetString("controls.easy","1,2,bad");Style(true);Check(Main("Forward")==K("W"),"a damaged setting falls back to the usual keys");
    gt.GetField("startedRound",flags).SetValue(g,1);gt.GetField("holdSince",flags).SetValue(g,5f);gt.GetField("guestReady",flags).SetValue(g,true);gt.GetMethod("ResetSync",flags).Invoke(g,null);
    Check((int)gt.GetField("startedRound",flags).GetValue(g)==-1&&(float)gt.GetField("holdSince",flags).GetValue(g)<0&&!(bool)gt.GetField("guestReady",flags).GetValue(g),"a new session remembers nothing of the last start");
    gt.GetField("wideView",flags).SetValue(g,108f);float tall=(float)gt.GetProperty("TallView",flags).GetValue(g);Check(Mathf.Abs(tall-75.5f)<.3f,"108 degrees across keep the old picture (76 up and down): "+tall);
}
finally
{
    UnityEngine.Object.DestroyImmediate(holder);
    foreach(var k in saved){if(string.IsNullOrEmpty(k.Value))PlayerPrefs.DeleteKey(k.Key);else PlayerPrefs.SetString(k.Key,k.Value);}
    if(hadStyle)PlayerPrefs.SetInt("controls.style",style);else PlayerPrefs.DeleteKey("controls.style");
}
return (bad==0?"ALL PASS ":bad+" FAILED ")+results.Count+"\n"+string.Join("\n",results);
