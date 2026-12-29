using System; using System.Linq; using System.Reflection; using System.Collections.Generic; using UnityEngine;
// Editor check for v0.10.0: what every card gives and takes, slots, offers, choosing and running out of time. Simulated inputs.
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
Vector3 Pos(object p)=>Get<Vector3>(p,"Position");
Vector3 Vel(object p){var v=Get<Vector3>(p,"Velocity");v.y=0;return v;}
float En(object p)=>Get<float>(p,"Energy");
string St(object p)=>F(p,"State").ToString();
string N(float v)=>v.ToString("0.00",System.Globalization.CultureInfo.InvariantCulture);
Vector3[] Pts(object p)=>Get<Vector3[]>(F(p,"Body"),"Point");
void Run(object p,bool on=true){Set(p,"SprintHeld",on);Set(p,"Input",on?Vector2.up:Vector2.zero);}

New(9);Set(a,"Input",Vector2.up);Go(20);float walk=Vel(a).magnitude;
New(10);Run(a);Go(25);float sprint=Vel(a).magnitude;
var perk=asm.GetType("OneArmOpen.Perk"); var slotType=asm.GetType("OneArmOpen.Slot"); var loadout=asm.GetType("OneArmOpen.Loadout"); var now=(OneArmOpen.CombatRules)typeof(OneArmOpen.CombatRules).GetField("Now",flags).GetValue(null); var deck=now.cards;
object L(string n,params object[] with)=>loadout.GetMethod(n,flags).Invoke(null,with);
int Id(string n)=>(int)Enum.Parse(perk,n);
void Deal(object p,params string[] cards){int all=0;foreach(var c in cards)all|=1<<Id(c);Set(p,"Cards",all);ft.GetMethod("ResetCards",flags).Invoke(p,null);Set(p,"HP",Get<int>(p,"MaxHP"));Set(p,"Energy",Get<float>(p,"MaxStamina"));}
int HP(object p)=>Get<int>(p,"HP");
void Fight(string mine,string theirs,float gap=1.38f){New(gap);if(mine!="")Deal(a,mine.Split(','));if(theirs!="")Deal(b,theirs.Split(','));}
int Hurt(string mine,string theirs,string move,int steps=16){Fight(mine,theirs);int hp=HP(b);Act(0,move);Go(steps);return hp-HP(b);}
void Charge(int steps){Act(0,"PowerDown");Go(steps);Act(0,"PowerUp");}
void Miss(string move){Set(b,"Position",new Vector3(4,0,4));Act(0,move);Go(20);}
float Flight(string mine,string theirs,string move){Fight(mine,theirs);Act(0,move);float top=0;for(int i=0;i<24;i++){Go(1);top=Mathf.Max(top,Vel(b).x);}return top;}
int plain=Hurt("","","Punch"), jab=Hurt("","","Jab");
float shove=Flight("","","Punch");

// HAND
Fight("Hammer","");Act(0,"PowerDown");Go(3);Act(0,"PowerUp");Go(25);Check(St(b)=="Downed","Sledgehammer: a clean overhand floors");
Fight("","");Act(0,"PowerDown");Go(3);Act(0,"PowerUp");Go(25);Check(St(b)!="Downed","without it the same overhand does not");
Fight("Hammer","");Set(b,"Position",new Vector3(4,0,4));Act(0,"PowerDown");Go(3);Act(0,"PowerUp");Go(24);Check(St(a)=="Downed","missing it floors yourself");
Fight("Hammer","");Miss("Jab");Check(St(a)!="Downed","a missed jab does not");
Fight("Hammer","");Act(0,"Grip");Go(2);bool held=Get<int>(a,"Grip")!=0;Act(0,"Release");Go(2);Act(0,"Grip");Go(2);Check(!held&&Get<int>(a,"Grip")==1,"no grabbing until it is dropped");
float spring=Flight("Spring","","Punch");Check(spring>shove*1.6f&&Hurt("Spring","","Punch")<=plain*.55f,"Spring Glove: rival leaves at "+N(spring)+" instead of "+N(shove)+" m/s, damage "+Hurt("Spring","","Punch")+" instead of "+plain);
Fight("Spring","");Act(0,"Punch");Go(14);float back=Vel(a).x;Fight("","");Act(0,"Punch");Go(14);Check(back<Vel(a).x-1.2f,"it throws the puncher back too, "+N(back)+" against "+N(Vel(a).x)+" m/s");
Fight("Spring","",2.2f);Act(0,"Punch");Go(14);bool far=HP(b)<150;Fight("","",2.2f);Act(0,"Punch");Go(14);Check(far&&HP(b)==150,"and reaches further");
Fight("Hook","",3.2f);Act(0,"Grip");Go(2);Check(Get<int>(a,"Grip")==1,"Fishing Hook: grabs from 3.2 m");
Fight("Hook","",5);Act(0,"Grip");Go(2);Check(Get<int>(a,"Grip")==0&&Get<float>(a,"Recover")>.3f&&Get<float>(a,"Open")>.3f,"a missed grab leaves you open");
Fight("","",5);Act(0,"Grip");Go(2);Check(Get<float>(a,"Recover")==0,"without the hook it does not");
float Thrown(string mine,string theirs){Fight(mine,theirs);Act(0,"Grip");Go(3);Set(a,"TurnRate",300f);Set(b,"Velocity",Vector3.zero);Act(0,"Release");Go(1);return Vel(b).magnitude;}
float normal=Thrown("",""),open=Thrown("OpenHand","");Check(open>normal*1.3f&&Hurt("OpenHand","","Punch")<plain,"Open Hand: throw "+N(open)+" instead of "+N(normal)+" m/s, straight "+Hurt("OpenHand","","Punch")+" damage");
float Holding(string mine){Fight(mine,"");Act(0,"Grip");Go(2);float e=En(a);Go(20);return e-En(a);}
Check(Holding("OpenHand")<Holding("")*.65f,"holding costs "+N(Holding("OpenHand"))+" instead of "+N(Holding("")));
Thrown("OpenHand","");Check(St(b)=="Downed"&&HP(b)==150-deck.openHandSlam,"a throw slams the rival down for "+(150-HP(b))+" damage");
Thrown("","");Check(St(b)!="Downed"&&HP(b)==150,"without the card it does neither");
Fight("OpenHand","");Set(b,"HP",5);Act(0,"Grip");Go(3);Set(a,"TurnRate",300f);Act(0,"Release");Go(1);Check(HP(b)==1,"a throw alone never knocks out");
Thrown("OpenHand","Concrete");Check(St(b)!="Downed"&&HP(b)==150,"Concrete Shoes stay up");
Fight("OpenHand","");Act(0,"Grip");Go(3);Set(a,"TurnRate",0f);Set(a,"Velocity",Vector3.zero);Act(0,"Release");Go(1);Check(St(b)!="Downed"&&HP(b)==150,"just letting go is no throw");
Fight("OpenHand","OpenHand");Act(0,"Grip");Act(1,"Grip");Go(3);Set(a,"TurnRate",300f);Set(b,"TurnRate",300f);Act(0,"Release");Act(1,"Release");Go(1);Check(St(a)==St(b)&&HP(a)==HP(b)&&HP(a)<150,"two throws at once hit both the same, "+HP(a)+" and "+HP(b)+" health");
Fight("Hook","",3.2f);Act(0,"Grip");Go(2);Check(St(b)=="Staggered"&&Get<float>(b,"Recover")>.25f&&HP(b)==150,"a hooked rival staggers and cannot act for a moment");
Fight("Hook","Hook",3);Act(0,"Grip");Act(1,"Grip");Go(2);Check(Get<int>(a,"Grip")==Get<int>(b,"Grip")&&St(a)==St(b)&&Mathf.Abs(Get<float>(a,"Recover")-Get<float>(b,"Recover"))<.001f,"two hooks at once treat both the same");
Fight("Haymaker","");Charge(84);Go(16);int big=150-HP(b);string fell=St(b);Fight("","");Charge(44);Go(16);int small=150-HP(b);Check(big>=55&&big<=75&&fell=="Downed"&&small<45,"Haymaker: full charge "+big+" damage and a fall, normal charge "+small);
Check(Hurt("Haymaker","","Punch")<=plain/2+1&&Hurt("Haymaker","","Jab")<=jab/2+1,"quick punches do half: straight "+Hurt("Haymaker","","Punch")+", jab "+Hurt("Haymaker","","Jab"));
int Longest(string mine){Fight(mine,"");int top=0;for(int i=0;i<260;i++){Set(b,"Stun",0f);Set(b,"State",Enum.ToObject(F(b,"State").GetType(),0));Set(a,"Energy",100f);Set(b,"HP",150);if(i%3==0)Act(0,"Auto");Go(1);var d=Pos(b)-Pos(a);d.y=0;Set(a,"Facing",d.normalized);Set(a,"Input",d.magnitude>1.3f?new Vector2(0,.45f):Vector2.zero);if(Mathf.Abs(Pos(b).x)>4||Mathf.Abs(Pos(b).z)>4){Set(b,"Position",Pos(b)-Pos(a));Set(a,"Position",Vector3.zero);}top=Mathf.Max(top,Get<int>(a,"Depth"));}return top;}
int longer=Longest("DrumRoll"),usual=Longest("");Check(usual==3&&longer>=6,"Drum Roll: combo of "+longer+" instead of "+usual);
float MissCost(string mine){Fight(mine,"");float e=En(a);Miss("Jab");return e-En(a);}
Check(MissCost("DrumRoll")>MissCost("")+30,"a missed jab costs "+N(MissCost("DrumRoll"))+" stamina instead of "+N(MissCost("")));

// FEET
Fight("","SlipStep");Act(0,"Punch");Go(7);Set(b,"Input",Vector2.right*.01f);Act(1,"Dash");Set(b,"Input",Vector2.zero);Go(1);Set(b,"Velocity",Vector3.zero);Go(5);Check(HP(b)==150&&F(a,"Outcome").ToString()=="Miss","Slip Step: the punch goes through");
Fight("","");Act(0,"Punch");Go(7);Act(1,"Dash");Go(1);Set(b,"Velocity",Vector3.zero);Go(5);Check(HP(b)<150,"a normal quick step does not protect");
Fight("SlipStep","");Check(En(a)==now.stamina-deck.slipLess,"stamina "+En(a));
Go(100);Check(En(a)<=Get<float>(a,"MaxStamina"),"and it never grows past that");
int[] Over(string mine)
{
    // Sprinting at a rival who lies on the floor, from a random side at a random place.
    var dice=new System.Random(101);int gone=0,passed=0,shoved=0;
    for(int f=0;f<60;f++)
    {
        Fight(mine,"",3);var spot=new Vector3((float)dice.NextDouble()*9-4.5f,0,(float)dice.NextDouble()*9-4.5f);float turn=(float)dice.NextDouble()*6.283f;var from=spot+new Vector3(Mathf.Cos(turn),0,Mathf.Sin(turn))*2.4f;
        from.x=Mathf.Clamp(from.x,-5.5f,5.5f);from.z=Mathf.Clamp(from.z,-5.5f,5.5f);Set(a,"Position",from);Set(b,"Position",spot);ft.GetMethod("Topple",flags).Invoke(b,new object[]{Vector3.zero,0f});
        var way=(spot-from).normalized;var start=Pos(b);for(int i=0;i<30&&(bool)F(b,"Floored");i++){Set(a,"Facing",way);Run(a);Go(1);}
        if((Pos(b)-start).magnitude>.3f)shoved++;if(Vector3.Dot(Pos(a)-spot,way)>.6f)passed++;if(F(b,"Cause").ToString()=="RingOut")gone++;
    }
    return new[]{gone,shoved,passed};
}
var dozer=Over("Bulldozer");var feet=Over("");Check(dozer[0]==0&&dozer[1]==0&&dozer[2]>50&&feet[2]==0,"Bulldozer rolls over a floored rival "+dozer[2]+" times of 60 (without it "+feet[2]+") and moves them "+dozer[1]+" times");
Fight("Bulldozer","");ft.GetMethod("Topple",flags).Invoke(b,new object[]{Vector3.zero,0f});Set(a,"Position",Pos(b)+Vector3.right*.1f);float jump=0;for(int i=0;i<60;i++){var p0=Pos(a);Go(1);jump=Mathf.Max(jump,(Pos(a)-p0).magnitude);}
Check(jump<.12f&&(Pos(a)-Pos(b)).magnitude>.7f,"standing on top it climbs off, largest step "+N(jump)+" m");
string Rammed(string mine,string theirs,bool guard=false){Fight(mine,theirs,6);Run(a);Set(b,"GuardHeld",guard);for(int i=0;i<60&&HP(b)==Get<int>(b,"MaxHP")&&Get<int>(b,"HitCount")==0;i++)Go(1);Go(1);return St(b);}
Check(Rammed("Bulldozer","")=="Downed","Bulldozer: a sprint floors the rival");Check(Vel(a).magnitude>2.5f,"and rolls on at "+N(Vel(a).magnitude)+" m/s");
Check(Rammed("Bulldozer","",true)!="Downed","a guard facing it holds");
Check(Rammed("Bulldozer","Concrete")!="Downed","concrete shoes only stagger");
float Brakes(string mine){Fight(mine,"",9);Set(b,"Position",new Vector3(0,0,5));Set(a,"Position",new Vector3(-5,0,-4));Run(a);Go(30);Run(a,false);var from=Pos(a);Go(70);return (Pos(a)-from).magnitude;}
Check(Brakes("Bulldozer")>Brakes("")*2.5f,"stopping takes "+N(Brakes("Bulldozer"))+" m instead of "+N(Brakes("")));
Fight("RopeRocket","");Set(a,"Position",new Vector3(-5.2f,0,3));Set(b,"Position",new Vector3(5,0,-5));Set(a,"Facing",Vector3.left);Run(a);int wait=0;while(Vel(a).x<=0&&wait++<60)Go(1);Check(Vel(a).x>7.5f&&Get<float>(a,"Armed")>1,"Rope Rocket: leaves the ropes at "+N(Vel(a).x)+" m/s");
Run(a,false);Set(a,"Facing",Vector3.right);Set(a,"Velocity",Vector3.zero);Set(b,"Position",Pos(a)+Vector3.right*1.38f);Act(0,"Jab");Go(10);Check(St(b)=="Downed"&&Get<float>(a,"Armed")==0,"the next punch floors, once");
Fight("RopeRocket","",9);Set(a,"Input",Vector2.up);Go(25);Check(Vel(a).magnitude<walk*.9f,"walks "+N(Vel(a).magnitude)+" m/s instead of "+N(walk));
float heavy=Flight("","Concrete","Punch");Check(heavy<shove*.6f,"Concrete Shoes: pushed at "+N(heavy)+" instead of "+N(shove)+" m/s");
Fight("Concrete","",9);Run(a);Go(25);Check(!Get<bool>(a,"Sprinting")&&Vel(a).magnitude<walk*.7f,"walks "+N(Vel(a).magnitude)+" m/s, no sprint");
Fight("Feather","",10);Run(a);Go(25);Check(Vel(a).magnitude>sprint*1.18f,"Featherweight: sprints at "+N(Vel(a).magnitude)+" instead of "+N(sprint)+" m/s");
Check(Flight("","Feather","Punch")>shove*1.4f,"and flies away at "+N(Flight("","Feather","Punch"))+" m/s");

// GUARD
Fight("","PerfectBlock");Act(0,"Punch");Go(5);Set(b,"GuardHeld",true);Go(6);Check(HP(b)==150&&St(a)=="Staggered"&&Get<float>(a,"Open")>.4f&&En(b)>155,"Perfect Block: nothing gets through, the attacker reels");
Fight("","PerfectBlock");Set(b,"GuardHeld",true);Go(12);bool up=Get<bool>(b,"Guard");Go(10);bool down=!Get<bool>(b,"Guard");Go(60);bool still=!Get<bool>(b,"Guard");Set(b,"GuardHeld",false);Go(3);Set(b,"GuardHeld",true);Go(2);Check(up&&down&&still&&Get<bool>(b,"Guard"),"it drops by itself and needs a new press");
Fight("","PerfectBlock");Set(b,"GuardHeld",true);Go(12);Act(0,"Jab");Go(6);Check(HP(b)==150-now.blockDamage,"a late block is an ordinary one");
float Bounced(string theirs){Fight("",theirs);Set(b,"GuardHeld",true);Go(3);Act(0,"Punch");Go(12);return Vel(a).x;}
Check(Bounced("Bouncy")<Bounced("")-2,"Bouncy Guard: attacker thrown at "+N(Bounced("Bouncy"))+" m/s");
float Blocked(string theirs){Fight("",theirs);Set(b,"GuardHeld",true);Go(3);Act(0,"Punch");Go(8);float e=En(b);Go(2);return e-En(b);}
Check(Blocked("Bouncy")>Blocked("")*1.7f,"a block costs "+N(Blocked("Bouncy"))+" instead of "+N(Blocked("")));
Fight("Showboat","");Set(b,"Open",.5f);Act(0,"Punch");Go(12);int punish=150-HP(b);Fight("","");Set(b,"Open",.5f);Act(0,"Punch");Go(12);Check(punish>=plain*1.8f,"Showboat: punishing a miss "+punish+" instead of "+(150-HP(b)));
Fight("Showboat","");Set(a,"GuardHeld",true);Go(5);Act(0,"Jab");Go(6);Check(!Get<bool>(a,"Guard")&&HP(b)<150,"it cannot guard, and the guard key does not block punches");
Fight("","Payback");Set(b,"GuardHeld",true);Go(3);Act(0,"Punch");Go(12);int through=150-HP(b),stored=Get<int>(b,"GuardCount");Set(b,"GuardHeld",false);Set(a,"Position",Pos(b)+Vector3.left*1.38f);Set(a,"Velocity",Vector3.zero);Set(b,"Velocity",Vector3.zero);Go(3);int mineHP=HP(a);Act(1,"Jab");Go(8);Check(through==Mathf.RoundToInt(now.blockDamage*deck.paybackBlock)&&stored==15&&mineHP-HP(a)>=jab+13&&Get<int>(b,"GuardCount")==0,"Payback: block lets "+through+" through, stores "+stored+", next jab does "+(mineHP-HP(a)));

// HEART
int glass=Hurt("Glass","","Punch");Fight("Glass","");Check(glass>=plain*1.4f&&HP(a)==deck.glassHealth,"Glass Cannon: straight "+glass+" instead of "+plain+", health "+HP(a));
Fight("","NotDead");Check(HP(b)==deck.notDeadHealth,"Not Dead Yet: starts with "+HP(b));Set(b,"HP",5);Act(0,"Punch");Go(13);Check(Phase()=="Fighting"&&St(b)=="Downed"&&HP(b)==deck.notDeadBack,"the first knockout is a knockdown with "+HP(b)+" health");
Set(b,"HP",0);Go(1);Check(Phase()=="RoundOver","the second one counts");
Fight("","NotDead");Set(b,"Position",new Vector3(9,-3,0));Go(1);Check(Phase()=="RoundOver","falling out counts at once");
Fight("Cornered","");Check(En(a)==now.stamina-deck.corneredLess,"Cornered: stamina "+En(a));Set(a,"HP",40);Set(a,"Energy",0f);Act(0,"Jab");Go(6);Check(HP(b)<150&&En(a)<5,"below 50 health a jab without stamina still lands");
Fight("","Cornered");Set(b,"HP",49);Charge(44);Go(16);Check(St(b)!="Downed"&&HP(b)>0&&HP(b)<49,"and a charged punch does not floor");Set(b,"GuardHeld",true);Go(20);Check(!Get<bool>(b,"Guard"),"no guard");
Fight("","Jack");Set(b,"State",Enum.Parse(F(b,"State").GetType(),"Downed"));Set(b,"Down",5f);Set(b,"Need",4);for(int i=0;i<80&&St(b)!="StandingAgain";i++){if(i%7==0)Act(1,"Recover");Go(1);}Check(St(b)=="StandingAgain"&&Vel(a).magnitude>4&&St(a)=="Staggered","Jack-in-the-Box: rival blasted away at "+N(Vel(a).magnitude)+" m/s");
Fight("Vampire","");Set(a,"HP",100);Act(0,"Punch");Go(13);Check(HP(a)==100+Mathf.RoundToInt(plain*deck.vampireHeal),"Vampire: a straight heals "+(HP(a)-100));
Fight("Vampire","");Set(a,"HP",100);Miss("Punch");int bled=100-HP(a);Set(a,"HP",2);Go(20);Act(0,"Punch");Go(20);Check(bled==deck.vampireMiss&&HP(a)==1,"a miss costs "+bled+", but never the last point");
Fight("Vampire","");Act(0,"Punch");Go(13);Check(HP(a)==150,"never above full");

// Both at once: cards must not favour the host.
var names=Enum.GetNames(perk);int uneven=0;string which="";
foreach(var one in names)foreach(var move in new[]{"Jab","Punch","Hook"}){Fight(one,one);Act(0,move);Act(1,move);Go(40);bool same=HP(a)==HP(b)&&Mathf.Abs(En(a)-En(b))<.02f&&St(a)==St(b)&&Mathf.Abs(Pos(a).x+Pos(b).x)<.02f;if(!same){uneven++;which+=one+" "+move+" "+HP(a)+"/"+HP(b)+" "+N(Pos(a).x+Pos(b).x)+"; ";}}
Check(uneven==0,"both throw the same punch with the same card: equal for both "+which);
uneven=0;which="";foreach(var one in names){Fight(one,one,6);Run(a);Run(b);Go(60);if(HP(a)!=HP(b)||Mathf.Abs(Pos(a).x+Pos(b).x)>.03f){uneven++;which+=one+" "+HP(a)+"/"+HP(b)+" "+N(Pos(a).x+Pos(b).x)+"; ";}}
Check(uneven==0,"both sprint into each other with the same card: equal for both "+which);

// Slots, offers and choosing
int Cards(object p)=>Get<int>(p,"Cards");
int InSlot(int cards,int s)=>(int)L("InSlot",cards,Enum.ToObject(slotType,s));
var cardList=(Array)F(Activator.CreateInstance(asm.GetType("OneArmOpen.RingMatch"),true),"Players");
var all=(Array)loadout.GetField("Cards",flags).GetValue(null);
int SlotOf(int id)=>(int)F(all.GetValue(id),"Slot"); bool Rare(int id)=>(bool)F(all.GetValue(id),"Rare");
Check(all.Length==names.Length&&all.Length==(int)loadout.GetField("Count",flags).GetValue(null),"every card is described");
void WinRound(int who){Set(who==0?b:a,"HP",0);while(Phase()=="Fighting"||Phase()=="RoundOver")Go(1);}
void Next(){int g=0;while(Phase()!="Fighting"&&Phase()!="MatchOver"&&g++<3000)Go(1);}
var took=new int[2];var had=new int[2];int badDeals=0,rounds=0,rares=0,firstRares=0,fits=0,answers=0,later=0;
for(int seed=0;seed<40;seed++)
{
    New();Set(m,"DraftEnabled",true);var dice=new System.Random(seed);
    for(int r=0;r<8;r++)
    {
        int who=dice.Next(2);WinRound(who);if(Phase()!="Draft")break;rounds++;
        for(int i=0;i<2;i++)
        {
            var p=i==0?a:b;int choice=Get<int>(p,"Choice");bool picks=i!=who||r%now.winnerPicksEvery==0;
            if(choice!=(picks?-1:4)){badDeals++;which+="choice ";}
            if(!picks)continue;
            var o=Get<int[]>(p,"Offers");
            if(o.Select(SlotOf).Distinct().Count()!=3||o.Any(id=>(Cards(p)&1<<id)!=0||(bool)L("Banned",id,Cards(p))))badDeals++;
            bool hasEmpty=Enumerable.Range(0,4).Any(s=>InSlot(Cards(p),s)<0);
            var score=Get<int[]>(m,"Score");bool behind=score[1-i]-score[i]>=deck.rareWhenBehind;
            if(hasEmpty&&!behind&&!o.Any(id=>InSlot(Cards(p),SlotOf(id))<0))badDeals++;
            if(behind&&!o.Any(Rare)){badDeals++;which+="no rare ";}
            if(r==0)firstRares+=o.Count(Rare);else{later++;rares+=o.Count(Rare);if((int)L("Partner",o[1],Cards(p))>=0)fits++;if((int)L("Target",o[2],Cards(i==0?b:a))>=0)answers++;}
            int pick=dice.Next(4);int before2=Cards(p);
            Act(i,"Release");if(Get<int>(p,"Choice")!=-1){badDeals++;which+="letting go chose ";}
            Act(i,pick==3?"Keep":new[]{"First","Second","Third"}[pick]);
            int chose=Get<int>(p,"Choice");Act(i,"First");Act(i,"Third");
            if(Get<int>(p,"Choice")!=chose||Cards(p)!=before2){badDeals++;which+="early ";}
            took[i]=pick==3?-1:o[pick];had[i]=before2;
        }
        Go(1);
        for(int i=0;i<2;i++)
        {
            var p=i==0?a:b;int choice=Get<int>(p,"Choice");if(choice==4)continue;
            if(took[i]<0?Cards(p)!=had[i]:InSlot(Cards(p),SlotOf(took[i]))!=took[i]||Enumerable.Range(0,20).Count(id=>(Cards(p)&1<<id)!=0&&SlotOf(id)==SlotOf(took[i]))!=1){badDeals++;which+="cards ";}
        }
        Next();if(Phase()!="Fighting")break;
    }
}
Check(badDeals==0&&rounds>250,rounds+" deals: three places, nothing twice, the loser always picks, the winner every "+now.winnerPicksEvery+" rounds, one card per place, a second choice is ignored, nobody sees a card before both have chosen "+which);
Check(firstRares==0&&rares>0,"no rare card in the first deal, "+rares+" in "+later+" later ones");
Check(fits>later*.6f&&answers>later*.6f,"card 2 fits the own cards in "+fits+" and card 3 answers the rival in "+answers+" of "+later);
New();Set(m,"DraftEnabled",true);WinRound(0);int g0=0;while(Phase()=="Draft"&&g0++<2000)Go(1);
Check(Cards(a)!=0&&Cards(b)!=0&&g0>now.chooseUpgrade*49&&g0<(now.chooseUpgrade+deck.showChoice)*50+20,"nobody chooses: a card for an empty place after "+N(g0*.02f)+" s");
int full=1<<Id("Hammer")|1<<Id("Concrete")|1<<Id("Bouncy")|1<<Id("Glass");
Set(a,"Cards",full);WinRound(1);Go(2000);Check(Cards(a)==full,"nobody chooses with four cards: everything stays");
New();Set(m,"DraftEnabled",true);WinRound(0);Act(0,"First");Act(1,"Second");int quick=0;while(Phase()=="Draft"&&quick++<999)Go(1);Check(quick>=deck.showChoice*50-2&&quick<deck.showChoice*50+4,"both chose at the same moment: the round starts "+N(quick*.02f)+" s later");
Next();Set(m,"TargetWins",2);WinRound(0);Check(Phase()=="MatchOver"&&Cards(a)!=0,"no cards after the last round");Act(0,"Rematch");Act(1,"Rematch");Go(2);Check(Cards(a)==0&&Cards(b)==0&&HP(a)==150,"a rematch starts without cards");
New();Set(m,"DraftEnabled",true);Set(a,"HP",0);Set(b,"HP",0);Go(1);while(Phase()=="RoundOver")Go(1);Check(Phase()!="Draft","no cards after a draw");
var texts=Enumerable.Range(0,all.Length).Select(id=>L("Describe",id).ToString()).ToArray();Check(texts.All(t=>!t.Contains("{")&&t.Length<130),"the numbers on the cards are filled in: "+texts[Id("Glass")]+" "+texts[Id("Haymaker")]);

// Found by the review of v0.10.0
Fight("Hook","",1.4f);int locked=0,most=0,catches=0;for(int i=0;i<500;i++){if(i%4==0)Act(0,"Grip");int g=Get<int>(a,"Grip");Go(1);if(g!=1&&Get<int>(a,"Grip")==1)catches++;if(Get<float>(b,"Recover")>0||St(b)=="Downed")locked++;else locked=0;most=Mathf.Max(most,locked);}
Check(most*.02f<.6f&&catches>2&&catches<12,"tapping grab with the hook for 10 s: "+catches+" catches, the rival never helpless for more than "+N(most*.02f)+" s");
Fight("Hook","",1.4f);Set(b,"Immune",2f);Act(0,"Grip");Go(2);Check(Get<int>(a,"Grip")==1&&Get<float>(b,"Recover")<=0,"a rival who just got up is not stunned by the hook");
Fight("OpenHand","Jack");Act(0,"Grip");Go(3);Set(a,"TurnRate",420f);Set(b,"Stun",80f);Act(0,"Release");Go(1);Check(St(b)=="Downed"&&HP(b)==150-deck.openHandSlam,"a throw that floors by itself also does "+(150-HP(b))+" damage");
int Traded(int first,string cards){Fight(cards,cards);Set(a,"Armed",1f);Set(b,"Armed",1f);Act(first,"Punch");Act(1-first,"Punch");Go(14);return 0;}
Traded(0,"RopeRocket");Check(HP(a)==HP(b)&&HP(a)<150&&St(a)==St(b),"two armed punches at once: "+HP(a)+" and "+HP(b)+" health, "+St(a)+" and "+St(b));
Fight("Hammer,Payback","Hammer,Payback");Set(a,"GuardCount",15);Set(b,"GuardCount",15);foreach(int i in new[]{0,1})Act(i,"PowerDown");Go(3);foreach(int i in new[]{0,1})Act(i,"PowerUp");Go(20);Check(HP(a)==HP(b)&&HP(a)<150&&Get<int>(a,"GuardCount")==0&&Get<int>(b,"GuardCount")==0,"two flooring blows with stored damage: "+HP(a)+" and "+HP(b)+" health");
Fight("Haymaker","");Charge(84);Go(16);Check(150-HP(b)==Mathf.RoundToInt(now.charged.damage*(1+deck.haymakerPower)),"the Haymaker does the "+(150-HP(b))+" damage on its card");
Fight("Haymaker,Glass","");Charge(84);Go(16);Check(150-HP(b)==now.mostDamage,"with Glass Cannon it stops at "+(150-HP(b)));
Fight("Hammer,Cornered","",4);Set(a,"HP",40);Act(0,"PowerDown");Go(3);Act(0,"PowerUp");Go(40);Check(St(a)!="Downed","Cornered: a missed hammer blow does not floor you either");
int before3=Get<int>(a,"Worked");ft.GetMethod("Show",flags).Invoke(a,new[]{Enum.ToObject(slotType,0)});ft.GetMethod("Show",flags).Invoke(a,new[]{Enum.ToObject(slotType,3)});int after3=Get<int>(a,"Worked");
Check((before3&3)!=(after3&3)&&(before3>>6&3)!=(after3>>6&3)&&(before3>>2&15)==(after3>>2&15)&&after3<256,"two cards at once: both icons jump");
results.Add(bad==0?"ALL PASS "+results.Count:"BAD "+bad);
return results.ToArray();
