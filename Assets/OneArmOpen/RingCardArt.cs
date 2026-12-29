using UnityEngine;

namespace OneArmOpen
{
    // The pictures on the cards: simple shapes with a thick dark line, drawn once by code. No image files.
    // Coordinates run from -1 to 1, up is up.
    public sealed partial class RingGame
    {
        static readonly Color[] SlotColors={new Color32(255,124,104,255),new Color32(96,190,255,255),new Color32(255,204,82,255),new Color32(255,134,190,255)};
        [Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
        static readonly Texture2D[] cardArt=new Texture2D[Loadout.Count];

        static Texture2D CardArt(int id)
        {
            if(!cardArt[id]) cardArt[id]=new Sketch().Card((Perk)id);
            return cardArt[id];
        }

        sealed class Sketch
        {
            const int Size=160;
            const float Edge=.055f, Soft=2.4f/Size;
            readonly Color[] ink=new Color[Size*Size];
            static readonly Color Dark=new Color32(24,30,46,255), White=new Color32(255,252,240,255), Grey=new Color32(150,160,176,255),
                Coral=new Color32(255,104,84,255), Sun=new Color32(255,196,52,255), Sky=new Color32(94,190,255,255), Leaf=new Color32(110,204,120,255),
                Skin=new Color32(246,190,146,255), Wood=new Color32(182,120,70,255), Blood=new Color32(200,36,56,255), Night=new Color32(56,64,92,255);

            void Shape(System.Func<Vector2,float> far,Color color,bool line=true)
            {
                for(int y=0;y<Size;y++)
                for(int x=0;x<Size;x++)
                {
                    float d=far(new Vector2((x+.5f)/Size*2-1,(y+.5f)/Size*2-1));
                    if(d>Edge+Soft) continue;
                    int i=y*Size+x;
                    if(line) Over(i,Dark,Mathf.Clamp01((Edge-d)/Soft+.5f));
                    Over(i,color,Mathf.Clamp01(-d/Soft+.5f));
                }
            }
            void Over(int i,Color c,float a)
            {
                if(a<=0) return;
                var under=ink[i];
                float all=a+under.a*(1-a);
                var mix=(c*a+under*(under.a*(1-a)))/all;
                mix.a=all;
                ink[i]=mix;
            }
            void Ball(float x,float y,float r,Color c,bool line=true) => Shape(p=>(p-new Vector2(x,y)).magnitude-r,c,line);
            void Ring(float x,float y,float r,float wide,Color c,bool line=true) => Shape(p=>Mathf.Abs((p-new Vector2(x,y)).magnitude-r)-wide,c,line);
            void Line(float ax,float ay,float bx,float by,float r,Color c,bool line=true)
            {
                Vector2 a=new(ax,ay), ab=new Vector2(bx,by)-a;
                Shape(p=>(p-a-ab*Mathf.Clamp01(Vector2.Dot(p-a,ab)/ab.sqrMagnitude)).magnitude-r,c,line);
            }
            void Box(float x,float y,float halfWide,float halfHigh,float turn,float round,Color c,bool line=true)
            {
                float s=Mathf.Sin(turn*Mathf.Deg2Rad), k=Mathf.Cos(turn*Mathf.Deg2Rad);
                Shape(p=>
                {
                    p-=new Vector2(x,y);
                    var q=new Vector2(Mathf.Abs(p.x*k+p.y*s)-halfWide+round,Mathf.Abs(p.y*k-p.x*s)-halfHigh+round);
                    return Vector2.Max(q,Vector2.zero).magnitude+Mathf.Min(0,Mathf.Max(q.x,q.y))-round;
                },c,line);
            }
            void Star(float x,float y,float r,float inner,int points,Color c)
            {
                float step=Mathf.PI/points;
                Shape(p=>
                {
                    p-=new Vector2(x,y);
                    float a=Mathf.Abs(Mathf.Repeat(Mathf.Atan2(p.x,p.y)+step,2*step)-step), far=p.magnitude;
                    Vector2 tip=new(r,0), low=new Vector2(Mathf.Cos(step),Mathf.Sin(step))*(r*inner), q=new Vector2(Mathf.Cos(a),Mathf.Sin(a))*far, edge=(low-tip).normalized;
                    return (q.x-tip.x)*edge.y-(q.y-tip.y)*edge.x;
                },c);
            }
            void Path(float r,Color c,params float[] at)
            {
                for(int i=0;i+3<at.Length;i+=2) Line(at[i],at[i+1],at[i+2],at[i+3],r+Edge,Dark,false);
                for(int i=0;i+3<at.Length;i+=2) Line(at[i],at[i+1],at[i+2],at[i+3],r,c,false);
            }
            void Glove(float x,float y,float s,Color c)
            {
                Box(x-.42f*s,y-.36f*s,.24f*s,.3f*s,-45,.06f*s,White);
                Ball(x,y,.46f*s,c);
                Ball(x-.2f*s,y+.36f*s,.19f*s,c);
                Ball(x+.12f*s,y+.16f*s,.09f*s,White,false);
            }
            void Boot(float x,float y,float s,Color c)
            {
                Box(x-.12f*s,y+.22f*s,.2f*s,.4f*s,0,.08f*s,c);
                Box(x+.08f*s,y-.18f*s,.42f*s,.2f*s,0,.16f*s,c);
                Box(x+.08f*s,y-.38f*s,.46f*s,.07f*s,0,.05f*s,White);
            }
            void Shield(float x,float y,float s,Color c)
            {
                System.Func<Vector2,float> body=p=>
                {
                    p=(p-new Vector2(x,y))/s;
                    p.x=Mathf.Abs(p.x);
                    float side=(p-new Vector2(-.42f,.2f)).magnitude-1.02f;
                    return Mathf.Max(side,p.y-.55f)*s;
                };
                Shape(body,c);
                Line(x,y+.4f*s,x,y-.46f*s,.05f*s,White,false);
            }
            void Bolt(float x,float y,float s,Color c) => Path(.075f*s,c,x+.14f*s,y+.5f*s, x-.14f*s,y+.02f*s, x+.16f*s,y-.02f*s, x-.12f*s,y-.5f*s);
            void Heart(float x,float y,float s,Color c) => Shape(p=>
            {
                p=(p-new Vector2(x,y))/s;
                p.x=Mathf.Abs(p.x);
                float lobe=(p-new Vector2(.25f,.2f)).magnitude-.32f;
                var tip=new Vector2(0,-.58f);
                var side=new Vector2(.5f,-.02f)-tip;
                float edge=((p.x-tip.x)*side.y-(p.y-tip.y)*side.x)/side.magnitude;
                float low=Mathf.Max(edge,p.y-.12f);
                return Mathf.Min(lobe,low)*s;
            },c);

            internal Texture2D Card(Perk card)
            {
                switch(card)
                {
                    case Perk.Hammer:
                        Line(-.55f,-.72f,.2f,.28f,.07f,Wood);
                        Box(.3f,.4f,.46f,.25f,-37,.05f,Grey);
                        Box(.02f,.61f,.09f,.27f,-37,.04f,Night);
                        break;
                    case Perk.Spring:
                        Path(.055f,Grey,-.82f,-.62f, -.5f,-.7f, -.62f,-.32f, -.24f,-.42f, -.36f,-.06f, .02f,-.16f);
                        Glove(.34f,.28f,.98f,Sun);
                        break;
                    case Perk.Hook:
                        Path(.045f,Wood,-.1f,.95f, .1f,.62f);
                        Ring(.12f,.5f,.11f,.035f,Grey);
                        Path(.075f,Grey,.12f,.36f, .12f,-.28f, .04f,-.52f, -.16f,-.62f, -.38f,-.5f, -.46f,-.24f);
                        Path(.05f,Grey,-.46f,-.24f, -.24f,-.32f);
                        break;
                    case Perk.OpenHand:
                        for(int i=0;i<4;i++) Line(-.3f+i*.21f,-.05f,-.4f+i*.28f,.52f+.1f*(i%3>0?1:0),.095f,Skin);
                        Line(-.3f,-.34f,-.66f,.04f,.1f,Skin);
                        Box(.02f,-.28f,.37f,.34f,0,.2f,Skin);
                        Box(.02f,-.72f,.3f,.12f,0,.05f,White);
                        break;
                    case Perk.Haymaker:
                        Star(.05f,.05f,.95f,.66f,11,Sun);
                        Glove(.12f,.06f,1.2f,Coral);
                        break;
                    case Perk.DrumRoll:
                        Line(-.75f,.82f,-.1f,.34f,.05f,Wood); Ball(-.08f,.33f,.1f,White);
                        Line(.75f,.82f,.12f,.4f,.05f,Wood); Ball(.1f,.38f,.1f,White);
                        Box(0,-.28f,.58f,.4f,0,.08f,Coral);
                        Path(.03f,White,-.5f,.02f, -.3f,-.56f, -.08f,.02f, .12f,-.56f, .32f,.02f, .5f,-.56f);
                        Box(0,.08f,.62f,.09f,0,.08f,White); Box(0,-.64f,.62f,.08f,0,.07f,White);
                        break;
                    case Perk.SlipStep:
                        Line(-.92f,.36f,-.42f,.36f,.04f,Sky); Line(-.98f,.02f,-.52f,.02f,.04f,Sky); Line(-.88f,-.34f,-.5f,-.34f,.04f,Sky);
                        Boot(.24f,0,1.25f,Sky);
                        break;
                    case Perk.Bulldozer:
                        Box(-.2f,.32f,.26f,.28f,0,.06f,White); Box(-.24f,-.08f,.46f,.24f,0,.08f,Sun);
                        Box(-.24f,-.48f,.5f,.19f,0,.18f,Night); Ball(-.52f,-.48f,.09f,Grey,false); Ball(-.24f,-.48f,.09f,Grey,false); Ball(.04f,-.48f,.09f,Grey,false);
                        Line(.2f,-.2f,.52f,-.2f,.06f,Grey); Box(.62f,-.22f,.1f,.44f,8,.05f,Coral);
                        break;
                    case Perk.RopeRocket:
                        Star(-.52f,-.56f,.4f,.5f,7,Sun);
                        Box(-.42f,-.02f,.12f,.24f,-45,.04f,Coral); Box(.02f,-.46f,.24f,.12f,-45,.04f,Coral);
                        Line(-.2f,-.24f,.36f,.4f,.24f,White); Ball(.24f,.27f,.13f,Sky);
                        Path(.045f,Coral,.05f,.92f, .92f,.05f);
                        break;
                    case Perk.Concrete:
                        Box(-.4f,.24f,.17f,.4f,0,.06f,Sky); Box(.4f,.24f,.17f,.4f,0,.06f,Sky);
                        Box(-.42f,-.36f,.36f,.34f,0,.05f,Grey); Box(.42f,-.36f,.36f,.34f,0,.05f,Grey);
                        Path(.02f,Night,-.6f,-.12f, -.46f,-.34f, -.56f,-.5f); Path(.02f,Night,.56f,-.1f, .4f,-.3f);
                        break;
                    case Perk.Feather:
                        Line(-.28f,-.3f,.38f,.44f,.27f,White);
                        Path(.03f,Sky,-.68f,-.8f, .44f,.52f);
                        Path(.025f,Sky,-.1f,-.12f, .16f,-.16f); Path(.025f,Sky,.08f,.1f, .36f,.06f); Path(.025f,Sky,-.02f,-.02f, -.12f,.22f); Path(.025f,Sky,.18f,.2f, .1f,.46f);
                        break;
                    case Perk.PerfectBlock:
                        Star(.46f,.46f,.5f,.42f,8,White);
                        Shield(-.12f,-.12f,1.15f,Sun);
                        break;
                    case Perk.Bouncy:
                        Shield(-.26f,0,1.1f,Leaf);
                        Path(.055f,Coral,.42f,.42f, .82f,.42f); Path(.055f,Coral,.66f,.6f, .84f,.42f, .66f,.24f);
                        Path(.055f,Coral,.42f,-.24f, .82f,-.24f); Path(.055f,Coral,.66f,-.06f, .84f,-.24f, .66f,-.42f);
                        break;
                    case Perk.Showboat:
                        Ball(0,-.06f,.68f,Sun);
                        Path(.04f,Dark,-.6f,.18f, .6f,.18f);
                        Box(-.27f,.1f,.22f,.15f,0,.08f,Night); Box(.27f,.1f,.22f,.15f,0,.08f,Night);
                        Path(.04f,White,-.36f,-.32f, -.12f,-.46f, .16f,-.44f, .4f,-.26f);
                        break;
                    case Perk.Payback:
                        Shield(0,0,1.3f,Sky);
                        Bolt(0,.02f,1.05f,Sun);
                        break;
                    case Perk.Glass:
                        Line(-.34f,-.1f,.5f,.4f,.28f,Sky);
                        Ring(.5f,.4f,.17f,.05f,White,false);
                        Path(.022f,White,-.3f,.12f, -.12f,-.02f, -.16f,-.2f); Path(.022f,White,.12f,.38f, .2f,.18f, .08f,.06f);
                        Ball(-.3f,-.44f,.3f,Wood); Ball(-.3f,-.44f,.09f,White);
                        break;
                    case Perk.NotDead:
                        Heart(0,.02f,1.35f,Coral);
                        Box(.02f,.06f,.52f,.13f,-28,.12f,Skin); Box(.02f,.06f,.15f,.11f,-28,.03f,White,false);
                        break;
                    case Perk.Cornered:
                        for(int i=-1;i<=1;i++) Path(.045f,White,i*.34f,.6f, i*.34f+.08f,.74f, i*.34f-.02f,.9f);
                        Ball(0,-.12f,.6f,Coral);
                        Path(.05f,Dark,-.42f,.2f, -.12f,.04f); Path(.05f,Dark,.42f,.2f, .12f,.04f);
                        Ball(-.22f,-.08f,.08f,White,false); Ball(.22f,-.08f,.08f,White,false);
                        Box(0,-.42f,.28f,.09f,0,.04f,White);
                        break;
                    case Perk.Jack:
                        Path(.055f,Grey,0,-.3f, .2f,-.18f, -.18f,-.06f, .18f,.08f, -.1f,.2f);
                        Ball(0,.48f,.31f,Skin); Ball(-.11f,.52f,.045f,Dark,false); Ball(.11f,.52f,.045f,Dark,false); Ball(0,.42f,.07f,Coral,false);
                        Line(-.24f,.7f,0,.94f,.05f,Coral); Line(.24f,.7f,0,.94f,.05f,Coral);
                        Box(0,-.58f,.5f,.32f,0,.05f,Sky); Star(0,-.58f,.22f,.45f,5,Sun);
                        break;
                    case Perk.Vampire:
                        Box(0,.2f,.72f,.3f,0,.28f,Blood);
                        Box(0,.3f,.56f,.13f,0,.1f,White,false);
                        Path(.085f,White,-.34f,.18f, -.34f,-.1f); Path(.085f,White,.34f,.18f, .34f,-.1f);
                        Ball(.34f,-.52f,.13f,Blood); Path(.05f,Blood,.34f,-.3f, .34f,-.46f);
                        break;
                }
                var shape=new Texture2D(Size,Size,TextureFormat.RGBA32,true) { name=card+" card", wrapMode=TextureWrapMode.Clamp, hideFlags=HideFlags.HideAndDontSave };
                // Outside the shapes the line colour stays, so no pale edge appears when the picture is scaled.
                for(int i=0;i<ink.Length;i++) if(ink[i].a<=0) ink[i]=new Color(Dark.r,Dark.g,Dark.b,0);
                shape.SetPixels(ink);
                shape.Apply(true,true);
                return shape;
            }
        }
    }
}
