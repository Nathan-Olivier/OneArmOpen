using UnityEngine;

namespace OneArmOpen
{
    public sealed partial class RingGame
    {
        Transform[] floors=new Transform[3];
        readonly Transform[] triggers=new Transform[4];
        readonly Transform[] weapons=new Transform[2];
        readonly Kit[] displayed=new Kit[2];
        Arena displayedMap=(Arena)(-1);
        Material steel, rubber, yellow, cyan, danger;

        void ArenaObjects(Material mat,Material dark,Material handle)
        {
            steel=Surface("Alloy",new Color32(182,209,226,255));
            cyan=Surface("Coil",new Color32(44,232,255,255));
            danger=Surface("Hot",new Color32(250,62,24,255));
            rubber=dark; yellow=handle;
            floors[0]=new GameObject("Canvas").transform;
            floors[1]=new GameObject("Ice").transform;
            floors[2]=new GameObject("Rooftop").transform;
            foreach(var parent in floors)parent.SetParent(transform,false);
            const float size=RingMatch.Edge*2;
            void Deck(int id,float x,float z,float width,float length,Material material)
            {
                Solid("Deck",PrimitiveType.Cube,new Vector3(x,-.21f,z),new Vector3(width,.42f,length),material,floors[id]);
            }
            Deck(0,0,0,size,size,mat);
            // A corner of colour and a circle in the middle. Flat, so nobody trips over them.
            var circle=new Shapes();
            circle.Tube(new Vector3(0,.003f,0),2.35f,0,2.15f,0,Paint.Stripe,40);
            circle.Tube(new Vector3(0,.003f,0),.34f,0,0,0,Paint.Stripe,20);
            Scene("Circle",circle,scenery,floors[0]).GetComponent<Renderer>().receiveShadows=true;
            Deck(1,0,0,size,size,Surface("Frost",new Color32(143,201,222,255)));
            for(int i=-1;i<=1;i++)
                Solid("Rink stripe",PrimitiveType.Cube,new Vector3(i*3,.003f,0),new Vector3(.066f,.006f,size),
                    i==0?danger:steel,floors[1]);
            var roof=Surface("Slate",new Color32(93,110,133,255));
            foreach(int sign in new[]{-1,1})
            {
                Deck(2,sign*3.745f,0,5.71f,size,roof);
                for(int i=0;i<8;i++)
                    Solid("Hazard stripe",PrimitiveType.Cube,new Vector3(sign*.99f,.005f,-5.95f+i*1.7f),new Vector3(.16f,.01f,.73f),handle,floors[2]);
            }
            Deck(2,0,0,1.78f,2.9f,steel);
            Deck(2,0,-4.65f,1.78f,1.12f,handle);
            for(int i=0;i<4;i++)
                triggers[i]=Solid("Spring pad",PrimitiveType.Cylinder,RingMatch.Pads[i],new Vector3(1.94f,.012f,1.94f),handle,floors[0]);
        }

        void ArenaFrame()
        {
            var map=phase==RingMatch.Stage.Waiting && !network.IsListening?selectedMap:arena;
            if(displayedMap!=map)
            {
                displayedMap=map;
                floors[0].gameObject.SetActive(map==Arena.Ring || map==Arena.Gym);
                floors[1].gameObject.SetActive(map==Arena.Ice);
                floors[2].gameObject.SetActive(map==Arena.Roof);
                PaintSky(map);
                foreach(var t in triggers)t.gameObject.SetActive(map==Arena.Gym);
            }
            if(map!=Arena.Gym)return;
            for(int i=0;i<4;i++)
            {
                float t=RingMatch.PadTime(clockSeconds,i);
                var pad=triggers[i];
                pad.localScale=new Vector3(1.94f,t<.23f?.16f:.009f,1.94f);
                pad.GetComponent<Renderer>().sharedMaterial=t<.23f || t>3.52f && Mathf.Repeat(t*5,1)<.55f?danger:yellow;
            }
        }

        // What the cards look like on a fighter, so the rival can read them from the body. Only drawing.
        readonly Transform[,] props=new Transform[2,Loadout.Count];
        readonly int[] worn=new int[2];
        readonly GameObject[] wornBy=new GameObject[2];
        Material paperMat, skinMat, bloodMat, glowMat;

        void ShowEquipment(int i,Puppet p,RingMatch.Fighter f,float swing)
        {
            // In the lobby nobody has cards yet, whatever the last match left behind.
            bool lobby=phase==RingMatch.Stage.Waiting;
            int cards=lobby?0:f.Cards;
            Kit gear=lobby?Kit.Glove:f.Gear;
            if(worn[i]!=cards || wornBy[i]!=p.Rig)
            {
                for(int c=0;c<Loadout.Count;c++)
                {
                    if(props[i,c]) Destroy(props[i,c].gameObject);
                    props[i,c]=null;
                }
                // Some pieces hang on other parts of the body.
                foreach(var piece in p.Rig.GetComponentsInChildren<Transform>(true)) if(piece.name=="Card part") Destroy(piece.gameObject);
                worn[i]=cards; wornBy[i]=p.Rig;
                for(int c=(int)Perk.OpenHand;c<Loadout.Count;c++) if(Loadout.Has(cards,c)) props[i,c]=Wear(p,(Perk)c);
            }
            AnimateCards(i,p,f);
            if(gear!=displayed[i] || (gear!=Kit.Glove && weapons[i]==null))
            {
                if(weapons[i])Destroy(weapons[i].gameObject);
                displayed[i]=gear;
                if(gear==Kit.Glove)return;
                var root=weapons[i]=new GameObject(gear.ToString()).transform;
                root.SetParent(p.Rig.transform,false);
                Transform Piece(Vector3 pos,Vector3 scale,Material mat,PrimitiveType shape=PrimitiveType.Cube)
                    => Solid("Gear",shape,pos,scale,mat,root);
                if(gear==Kit.Hammer)
                {
                    Piece(new Vector3(0,.19f,0),new Vector3(.065f,.69f,.065f),yellow);
                    Piece(new Vector3(0,.48f,0),new Vector3(.22f,.22f,.42f),rubber);
                }
                if(gear==Kit.Hook)
                {
                    Piece(new Vector3(.1f,0,.24f),new Vector3(.08f,.08f,.38f),rubber);
                    Piece(new Vector3(.034f,0,.39f),new Vector3(.21f,.07f,.08f),steel);
                    Piece(new Vector3(-.07f,0,.34f),new Vector3(.06f,.07f,.17f),steel);
                }
                if(gear==Kit.Spring)
                    for(int k=0;k<4;k++)
                        Piece(new Vector3(0,0,-.16f-k*.056f),new Vector3(.315f,.019f,.315f),yellow,PrimitiveType.Cylinder).localRotation=Quaternion.Euler(90,0,0);
            }
            if(gear==Kit.Glove || !weapons[i])return;
            var turn=p.Turn*Quaternion.Euler(gear==Kit.Hammer?swing*81-12:0,0,0);
            // From your own eyes a full-size hammer would hide half the fight.
            bool mine=i==LocalIndex && !outside && gear==Kit.Hammer;
            weapons[i].localScale=Vector3.one*(mine?.6f:1);
            if(mine) turn*=Quaternion.Euler(14,0,-16*(1-swing));
            weapons[i].SetPositionAndRotation(p.Joints[Hand],turn);
        }

        Transform Wear(Puppet p,Perk card)
        {
            paperMat??=Surface("Card white",new Color32(255,250,236,255));
            skinMat??=Surface("Card skin",new Color32(246,190,146,255));
            bloodMat??=Surface("Card red",new Color32(200,36,56,255));
            glowMat??=Surface("Card glow",new Color32(255,214,72,255));
            Transform Put(Transform on,Vector3 pos,Vector3 scale,Material mat,PrimitiveType shape=PrimitiveType.Cube,float x=0,float y=0,float z=0)
            {
                var piece=Solid("Card part",shape,pos,scale,mat,on);
                piece.localRotation=Quaternion.Euler(x,y,z);
                return piece;
            }
            Transform chest=p.Body, head=p.Face, glove=p.Glove;
            switch(card)
            {
                case Perk.OpenHand:
                    for(int k=0;k<4;k++) Put(glove,new Vector3(-.12f+k*.08f,.05f,.24f),new Vector3(.07f,.12f,.07f),skinMat,PrimitiveType.Capsule,90);
                    return Put(glove,new Vector3(-.2f,.06f,.06f),new Vector3(.08f,.12f,.08f),skinMat,PrimitiveType.Capsule,60,0,40);
                case Perk.Haymaker:
                    return Put(glove,new Vector3(0,0,-.2f),new Vector3(.3f,.03f,.3f),danger,PrimitiveType.Cylinder,90);
                case Perk.DrumRoll:
                    Put(glove,new Vector3(0,0,-.17f),new Vector3(.3f,.022f,.3f),paperMat,PrimitiveType.Cylinder,90);
                    return Put(glove,new Vector3(0,0,-.22f),new Vector3(.3f,.022f,.3f),bloodMat,PrimitiveType.Cylinder,90);
                case Perk.SlipStep:
                    foreach(var boot in p.Boots) Put(boot,new Vector3(0,-.02f,-.17f),new Vector3(.05f,.16f,.2f),cyan,PrimitiveType.Cube,-25);
                    return null;
                case Perk.Bulldozer:
                    Put(p.Shorts,new Vector3(0,.02f,.33f),new Vector3(.62f,.34f,.05f),yellow,PrimitiveType.Cube,-8);
                    return Put(p.Shorts,new Vector3(0,-.15f,.36f),new Vector3(.64f,.05f,.1f),steel);
                case Perk.RopeRocket:
                    Put(chest,new Vector3(0,.05f,-.3f),new Vector3(.17f,.2f,.17f),paperMat,PrimitiveType.Cylinder);
                    Put(chest,new Vector3(0,.28f,-.3f),Vector3.one*.17f,danger,PrimitiveType.Sphere);
                    return Put(chest,new Vector3(0,-.27f,-.3f),new Vector3(.13f,.26f,.13f),glowMat,PrimitiveType.Sphere);
                case Perk.Concrete:
                    foreach(var boot in p.Boots) Put(boot,new Vector3(0,-.01f,.03f),new Vector3(.31f,.23f,.43f),steel);
                    return null;
                case Perk.Feather:
                    foreach(var boot in p.Boots)
                        for(int side=-1;side<=1;side+=2) Put(boot,new Vector3(side*.13f,.1f,-.1f),new Vector3(.025f,.13f,.24f),paperMat,PrimitiveType.Cube,-38,side*-24);
                    return null;
                case Perk.PerfectBlock:
                    return Put(glove,Vector3.zero,new Vector3(.62f,.012f,.62f),glowMat,PrimitiveType.Cylinder,90);
                case Perk.Bouncy:
                    return Put(glove,new Vector3(0,0,.02f),new Vector3(.47f,.05f,.47f),handleMat,PrimitiveType.Cylinder,90);
                case Perk.Showboat:
                    Put(head,new Vector3(0,.035f,.315f),new Vector3(.5f,.03f,.04f),rubber);
                    for(int side=-1;side<=1;side+=2) Put(head,new Vector3(side*.125f,.02f,.325f),new Vector3(.2f,.13f,.05f),rubber);
                    return null;
                case Perk.Payback:
                    return Put(glove,Vector3.zero,Vector3.one*.4f,cyan,PrimitiveType.Sphere);
                case Perk.Glass:
                    Put(chest,new Vector3(.05f,.06f,.225f),new Vector3(.022f,.2f,.02f),cyan,PrimitiveType.Cube,0,0,28);
                    Put(chest,new Vector3(-.02f,-.05f,.225f),new Vector3(.022f,.16f,.02f),cyan,PrimitiveType.Cube,0,0,-42);
                    return Put(chest,new Vector3(.1f,-.09f,.225f),new Vector3(.02f,.13f,.02f),cyan,PrimitiveType.Cube,0,0,70);
                case Perk.NotDead:
                    // One object, so that the whole plaster disappears together.
                    var plaster=new GameObject("Card part").transform;
                    plaster.SetParent(chest,false);
                    Put(plaster,new Vector3(-.08f,.09f,.23f),new Vector3(.24f,.075f,.02f),skinMat,PrimitiveType.Cube,0,0,38);
                    Put(plaster,new Vector3(-.08f,.09f,.232f),new Vector3(.24f,.075f,.02f),paperMat,PrimitiveType.Cube,0,0,-38);
                    return plaster;
                case Perk.Cornered:
                    return Put(head,new Vector3(0,.15f,0),new Vector3(.67f,.035f,.67f),bloodMat,PrimitiveType.Cylinder);
                case Perk.Jack:
                    Put(chest,new Vector3(0,-.02f,-.29f),Vector3.one*.27f,cyan);
                    return Put(chest,new Vector3(0,.17f,-.29f),Vector3.one*.14f,danger,PrimitiveType.Sphere);
                case Perk.Vampire:
                    Put(chest,new Vector3(0,-.13f,-.25f),new Vector3(.6f,.66f,.03f),bloodMat,PrimitiveType.Cube,8);
                    return Put(chest,new Vector3(0,.2f,-.2f),new Vector3(.5f,.16f,.05f),rubber,PrimitiveType.Cube,-22);
            }
            return null;
        }

        void AnimateCards(int i,Puppet p,RingMatch.Fighter f)
        {
            Transform Prop(Perk card) => props[i,(int)card];
            var flame=Prop(Perk.RopeRocket);
            if(flame)
            {
                flame.gameObject.SetActive(f.Armed>0);
                flame.localScale=new Vector3(.13f,.26f+.09f*Mathf.Sin(Time.unscaledTime*31),.13f);
            }
            var ring=Prop(Perk.PerfectBlock);
            if(ring) ring.gameObject.SetActive(f.Perfect);
            var store=Prop(Perk.Payback);
            if(store)
            {
                store.gameObject.SetActive(f.GuardCount>0);
                store.localScale=Vector3.one*(.42f+.2f*f.GuardCount/CombatRules.Now.cards.paybackMost+.015f*Mathf.Sin(Time.unscaledTime*17));
            }
            var plaster=Prop(Perk.NotDead);
            if(plaster) plaster.gameObject.SetActive(!f.Spared);
            if(phase!=RingMatch.Stage.Fighting || Calm) return;
            if(f.Desperate && Smoke(i,.15f)) Dust(p.Joints[Head]+Vector3.up*.3f,1,.09f,.5f);
            if(f.Has(Perk.Haymaker) && f.Charge>RingMatch.LoadThreshold && Smoke(2+i,.117f)) Dust(p.Joints[Hand],1,.1f,.6f);
            if(f.Slipping && Smoke(4+i,.033f)) Dust(p.Joints[Hip],1,.12f,.2f);
        }

        // Puffs come by time, not by frame, so fast screens do not use them all up.
        readonly float[] smokeAt=new float[6];
        bool Smoke(int kind,float gap)
        {
            if(Time.time<smokeAt[kind]) return false;
            smokeAt[kind]=Time.time+gap;
            return true;
        }
    }
}
