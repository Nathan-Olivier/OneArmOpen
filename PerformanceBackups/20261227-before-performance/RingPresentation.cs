using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace OneArmOpen
{
    public sealed partial class RingGame
    {
        static readonly Color Ink = new Color32(12, 21, 32, 255);
        static readonly Color Panel = new Color32(5, 13, 26, 250);
        static readonly Color Paper = new Color32(245, 247, 230, 255);
        static readonly Color Blue = new Color32(78, 215, 244, 255);
        static readonly Color Red = new Color32(255, 124, 104, 255);
        static readonly Color Lime = new Color32(205, 238, 132, 255);
        static readonly Color Muted = new Color32(182, 201, 207, 255);

        readonly Puppet[] puppets = new Puppet[2];
        readonly Vector3[] shown = new Vector3[2];
        readonly List<Material> materials = new List<Material>();
        Camera ringCamera;
        GUIStyle titleStyle, labelStyle, smallStyle, centerStyle, scoreStyle, buttonStyle, fieldStyle;
        static readonly int[] WinOptions = { 3, 5, 9 };
        GUIStyle lobbyStatusStyle;
        int drawnRound = -1;

        float UiScale => Mathf.Max(.25f, Mathf.Min(Screen.width / 1040f, Screen.height / 700f));

        void BuildWorld()
        {
            if (SystemInfo.graphicsDeviceType == UnityEngine.Rendering.GraphicsDeviceType.Null)
                return;

            ringCamera = Camera.main;
            if (ringCamera == null)
                ringCamera = new GameObject("Ring Camera").AddComponent<Camera>();
            ringCamera.orthographic = false;
            ringCamera.clearFlags = CameraClearFlags.SolidColor;
            ringCamera.backgroundColor = new Color32(168, 181, 185, 255);
            ringCamera.transform.position = new Vector3(0, 9.2f, -11.2f);
            ringCamera.transform.LookAt(new Vector3(0, -.44f, 0));
            ringCamera.nearClipPlane = .034f;
            ringCamera.farClipPlane = 145;
            var sun = Object.FindAnyObjectByType<Light>();
            if (sun != null)
            {
                sun.transform.rotation = Quaternion.Euler(53, -34, 0);
                sun.intensity = 1.32f;
                sun.color = new Color32(255, 246, 232, 255);
            }
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color32(189, 217, 241, 255);
            RenderSettings.ambientEquatorColor = new Color32(153, 176, 207, 255);
            RenderSettings.ambientGroundColor = new Color32(147, 148, 162, 255);
            RenderSettings.fog=false;
            const float edge=RingMatch.Edge;
            var mat=Surface("Mat",new Color32(162,171,169,255));
            var dark=Surface("Rubber",new Color32(48,59,66,255));
            var handle=Surface("Handle",new Color32(255,178,38,255));
            var chalk=Surface("Marks",new Color32(231,232,209,255));
            Solid("Platform",PrimitiveType.Cube,new Vector3(0,-.24f,0),new Vector3(edge*2,.47f,edge*2),dark,transform);
            Solid("Practice floor",PrimitiveType.Cube,new Vector3(0,-.04f,0),new Vector3(edge*2,.08f,edge*2),mat,transform);
            for(int i=0;i<4;i++)
            {
                for(int side=-1;side<=1;side+=2)
                {
                    var a=Around(i,side*(RingMatch.Gap+.08f),.9f);
                    var b=Around(i,side*(edge-.27f),.9f);
                    foreach(var point in new[]{a,b})
                    {
                        Solid("Support",PrimitiveType.Cube,point-Vector3.up*.45f,new Vector3(.115f,.9f,.115f),dark,transform);
                        Solid("Grip",PrimitiveType.Cube,point,new Vector3(.186f,.224f,.186f),handle,transform);
                    }
                    RopeVisual(a,b,dark);
                    var mark=Solid("Boundary",PrimitiveType.Cube,Vector3.zero,Vector3.one,chalk,transform);
                    Link(mark,Around(i,side*RingMatch.Gap,-.021f,edge-.25f),Around(i,side*(edge-.25f),-.021f,edge-.25f),.047f);
                }
                for(int stripe=-4;stripe<=4;stripe++)
                {
                    var box=Solid("Drop",PrimitiveType.Cube,Around(i,stripe*.263f,.004f,edge-.22f),
                        new Vector3(.135f,.011f,.355f),handle,transform);
                    box.rotation=Quaternion.Euler(0,i<2?22:112,0);
                }
            }
            handleMat = handle;
            shadowMat = Surface("Shadow", new Color32(106, 123, 126, 255));
            for (int i = 0; i < 2; i++)
            {
                puppets[i] = MakeBoxer(i, skins[i]);
                shown[i] = match.Players[i].Position;
            }
            BuildEffects();
        }

        Material Surface(string label, Color color)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                shader = Shader.Find("Standard");
            var template = Resources.Load<Material>("RingSurface");
            var material = template != null ? new Material(template) : new Material(shader);
            material.name = label;
            material.color = color;
            if (material.HasProperty("_Smoothness"))
                material.SetFloat("_Smoothness", .18f);
            materials.Add(material);
            return material;
        }

        static Transform Solid(string name, PrimitiveType shape, Vector3 position, Vector3 scale, Material material, Transform parent)
        {
            var obj = GameObject.CreatePrimitive(shape);
            obj.name = name;
            obj.transform.SetParent(parent, false);
            obj.transform.localPosition = position;
            obj.transform.localScale = scale;
            Object.Destroy(obj.GetComponent<Collider>());
            obj.GetComponent<Renderer>().sharedMaterial = material;
            return obj.transform;
        }

        static Vector3 Around(int side, float along, float height, float edge = RingMatch.Edge)
        {
            switch (side)
            {
                case 0: return new Vector3(along, height, edge);
                case 1: return new Vector3(along, height, -edge);
                case 2: return new Vector3(edge, height, along);
                default: return new Vector3(-edge, height, along);
            }
        }

        void RopeVisual(Vector3 a, Vector3 b, Material material)
        {
            var rod = Solid("Safety rail", PrimitiveType.Cube, Vector3.zero, Vector3.one, material, transform);
            Link(rod, a, b, .076f);
        }

        static void Link(Transform rod, Vector3 a, Vector3 b, float width)
        {
            Vector3 offset = b - a;
            rod.localPosition = (a + b) * .5f;
            if (offset.sqrMagnitude > .00001f)
                rod.localRotation = Quaternion.LookRotation(offset);
            rod.localScale = new Vector3(width, width, offset.magnitude);
        }

        bool lastLobby;
        float hurtFlash, hitFlash;
        int hitDamage;
        void DrawFighters()
        {
            if (!ringCamera) return;
            bool lobby = phase == RingMatch.Stage.Waiting;
            bool fresh = drawnRound!=round || lobby!=lastLobby;
            lastLobby=lobby;
            drawnRound=round;
            float dt = Mathf.Min(Time.unscaledDeltaTime,.045f);
            hurtFlash=fresh?0:Mathf.MoveTowards(hurtFlash,0,dt*2.4f);
            hitFlash=fresh?0:Mathf.MoveTowards(hitFlash,0,dt*3.7f);
            float fixedAlpha = Mathf.Clamp01((Time.time - lastFixedTime) / RingMatch.Step);
            float stateLead = Mathf.Clamp(Time.unscaledTime - lastStateTime, 0f, .06f);
            for (int i = 0; i < 2; i++)
            {
                if (lobby)
                {
                    var spot = new Vector3(i == 0 ? -1f : 1f, 0, 0);
                    shown[i] = fresh ? spot : Vector3.Lerp(shown[i], spot, 1 - Mathf.Exp(-22 * dt));
                    continue;
                }
                if (hosting)
                {
                    shown[i] = Vector3.Lerp(prevPos[i], currPos[i], fixedAlpha);
                }
                else
                {
                    var flatVel = view[i].HP > 0 ? Vector3.ProjectOnPlane(view[i].Velocity, Vector3.up) : Vector3.zero;
                    var predicted = view[i].Position + flatVel * stateLead;
                    float rate = i == LocalIndex ? 34f : 26f;
                    shown[i] = fresh ? view[i].Position : Vector3.Lerp(shown[i], predicted, 1 - Mathf.Exp(-rate * dt));
                }
            }
            for (int i = 0; i < 2; i++)
            {
                int wanted = lobby && (!network.IsListening || hosting) && i == 0 ? localSkin
                    : lobby && network.IsListening && !hosting && i == 1 ? localSkin
                    : skins[i];
                bool swapped = EnsureSkin(i, wanted);
                Pose(i, fresh || swapped, !lobby && i == LocalIndex, dt);
            }
            var cam=ringCamera.transform;
            if(lobby)
            {
                ringCamera.fieldOfView=Mathf.Max(43, 72/Mathf.Max(.75f,ringCamera.aspect));
                cam.position=new Vector3(-1.35f,1.8f,-4.43f);
                cam.LookAt(new Vector3(-1.05f,1f,.19f));
                return;
            }
            var mine=puppets[LocalIndex];
            var fighter=view[LocalIndex];
            float roll=Vector3.Dot(mine.Lean,Quaternion.Euler(0,yaw,0)*Vector3.right)*-18;
            roll+=Mathf.Sin(mine.Stride*Mathf.PI)*2.35f+mine.Shock*5+Mathf.Sin(Time.time*17)*Mathf.Clamp01(fighter.Teeter*3)*4;
            var rot=Quaternion.Euler(pitch+mine.Shock*7+(mine.Fallen?-18:0),yaw,roll+(mine.Fallen?27:0));
            var eye=mine.Joints[Head]+Aim*(.097f+.396f*Mathf.InverseLerp(34,82,pitch));
            eye.y=Mathf.Max(-9,eye.y);
            if(mine.Fallen && Mathf.Abs(eye.x)<RingMatch.Edge && Mathf.Abs(eye.z)<RingMatch.Edge) eye.y=Mathf.Max(.34f,eye.y);
            cam.SetPositionAndRotation(eye,rot);
            ringCamera.fieldOfView=76+Mathf.Clamp(fighter.Velocity.magnitude*.5f,0,5);
        }

        void OnGUI()
        {
            EnsureStyles();
            float scale = UiScale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float w = Screen.width / scale;
            float h = Screen.height / scale;
            if (phase == RingMatch.Stage.Waiting)
                Lobby(w, h);
            else
                MatchHud(w, h);
            if (freePointer && InRing && Button(new Rect(w - 244, h - 49, 108, 34), "Resume", Lime, Ink))
            { freePointer=false; SetPointer(true); }
            if ((!InRing || freePointer) && network != null && (practice || network.IsListening) && Button(new Rect(w - 124, h - 49, 108, 34), "Leave", Panel, Paper))
                Leave();
        }

        void EnsureStyles()
        {
            if (titleStyle != null)
                return;
            titleStyle = Style(42, FontStyle.Bold, TextAnchor.MiddleLeft);
            labelStyle = Style(17, FontStyle.Bold, TextAnchor.MiddleLeft);
            smallStyle = Style(14, FontStyle.Normal, TextAnchor.MiddleLeft);
            lobbyStatusStyle = new GUIStyle(smallStyle) { wordWrap = true };
            centerStyle = Style(18, FontStyle.Bold, TextAnchor.MiddleCenter);
            scoreStyle = Style(30, FontStyle.Bold, TextAnchor.MiddleCenter);
            buttonStyle = Style(16, FontStyle.Bold, TextAnchor.MiddleCenter);
            fieldStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 17,
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(10, 10, 5, 5)
            };
        }

        static GUIStyle Style(int size, FontStyle weight, TextAnchor alignment)
        {
            return new GUIStyle(GUI.skin.label)
            {
                fontSize = size,
                fontStyle = weight,
                alignment = alignment,
                clipping = TextClipping.Clip,
                wordWrap = false
            };
        }

        static void Fill(Rect rect, Color color)
        {
            var previous = GUI.color;
            GUI.color = color;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }

        static void Text(Rect rect, string text, GUIStyle style, Color color)
        {
            style.normal.textColor = color;
            GUI.Label(rect, text, style);
        }

        void Lobby(float w, float h)
        {
            const float width = 416;
            const float height = 382;
            float x = 32;
            float y = Mathf.Max(38, (h - height) * .53f);
            Fill(new Rect(x, y, width, height), Panel);
            Fill(new Rect(x, y, 5, height), Lime);
            Text(new Rect(x + 24, y + 16, 368, 50), "ONE ARM OPEN", titleStyle, Paper);
            Text(new Rect(x + 26, y + 73, 364, 25), "SPARRING   /   FIRST PERSON   /   1 v 1", smallStyle, Lime);
            if (relayBusy)
            {
                Text(new Rect(x + 26, y + 119, 365, 33), "Connecting to online play…", labelStyle, Paper);
            }
            else if (network.IsListening)
            {
                if (usingRelay && hosting)
                    InviteLobby(x, y);
                else
                    Text(new Rect(x + 26, y + 121, 366, 33), hosting ? "Waiting for your friend…" : "You're joining as the coral fighter.", labelStyle, Paper);
            }
            else if (!network.ShutdownInProgress)
            {
                if (showLocal)
                    LocalLobby(x, y);
                else if (configuringHost)
                    HostSetup(x, y);
                else
                    OnlineLobby(x, y);
            }
            if (!relayBusy && !showLocal && !configuringHost && !network.ShutdownInProgress)
            {
                Color skinFill = localSkin == 1 ? CactusAccent : Blue;
                if (Button(new Rect(x + 26, y + 282, 364, 32), "Change Skin   ·   " + SkinNames[localSkin], skinFill, Ink))
                    CycleSkin();
            }
            Text(new Rect(x + 26, y + 322, 370, 42), status, lobbyStatusStyle, Muted);
            Controls(w, h);
        }

        void OnlineLobby(float x, float y)
        {
            if (Button(new Rect(x + 26, y + 116, 364, 40), "Host Match", Lime, Ink))
            {
                configuringHost = true;
                status = "";
            }
            Text(new Rect(x + 26, y + 169, 242, 23), "Friend's invite code", labelStyle, Paper);
            InputField(new Rect(x + 26, y + 196, 237, 36), Field.Code, joinCode);
            bool paste = string.IsNullOrWhiteSpace(joinCode);
            if (Button(new Rect(x + 275, y + 196, 115, 36), paste ? "Paste & Join" : "Join", Blue, Ink))
            {
                if (paste)
                    joinCode = GUIUtility.systemCopyBuffer.Trim();
                StartRelay(false);
            }
            if (Button(new Rect(x + 187, y + 243, 203, 30), "Practice vs CPU", Ink, Paper))
                StartPractice();
            if (Button(new Rect(x + 26, y + 243, 151, 30), "Local / LAN", Ink, Muted))
            {
                showLocal = true;
                status = "";
            }
        }

        void HostSetup(float x, float y)
        {
            Text(new Rect(x + 26, y + 115, 364, 24), "Rounds to win", labelStyle, Paper);
            for (int i = 0; i < WinOptions.Length; i++)
            {
                int count = WinOptions[i];
                bool selected = count == selectedWins;
                if (Button(new Rect(x + 26 + 123 * i, y + 150, 113, 35), count.ToString(),
                    selected ? Blue : Ink, selected ? Ink : Paper))
                    selectedWins = count;
            }
            if (Button(new Rect(x + 26, y + 204, 118, 39), "Back", Ink, Paper))
            {
                configuringHost = false;
                status = "";
            }
            if (Button(new Rect(x + 158, y + 204, 232, 39), "Create Invite", Lime, Ink))
                StartRelay(true);
        }

        void InviteLobby(float x, float y)
        {
            Text(new Rect(x + 26, y + 114, 364, 23), "Send your friend this invite code", labelStyle, Paper);
            Text(new Rect(x + 26, y + 147, 214, 38), inviteCode, scoreStyle, Lime);
            if (Button(new Rect(x + 255, y + 147, 135, 38), "Copy Code", Blue, Ink))
            {
                GUIUtility.systemCopyBuffer = inviteCode;
                status = "Invite copied.";
            }
            bool ready = guest != NoClient;
            if (Button(new Rect(x + 26, y + 204, 364, 40),
                ready ? "Start Match" : "Waiting for Friend", ready ? Lime : Ink, ready ? Ink : Muted) && ready)
                StartHostedRound();
            Text(new Rect(x + 26, y + 252, 365, 20), "First to " + targetWins, smallStyle, Muted);
        }

        void LocalLobby(float x, float y)
        {
            Text(new Rect(x + 26, y + 111, 245, 23), "Host IPv4 address", labelStyle, Paper);
            Text(new Rect(x + 282, y + 111, 100, 23), "UDP port", labelStyle, Paper);
            InputField(new Rect(x + 26, y + 138, 242, 34), Field.Address, address);
            InputField(new Rect(x + 282, y + 138, 108, 34), Field.Port, portText);
            if (Button(new Rect(x + 26, y + 188, 174, 37), "Host Local", Lime, Ink))
                StartSession(true);
            if (Button(new Rect(x + 214, y + 188, 176, 37), "Join Local", Blue, Ink))
                StartSession(false);
            if (Button(new Rect(x + 26, y + 237, 151, 30), "Back to Online", Ink, Muted))
            {
                showLocal = false;
                status = "";
            }
        }

        void MatchHud(float w, float h)
        {
            if (hurtFlash>0)
            {
                var tint=Red; tint.a=hurtFlash*.74f;
                Fill(new Rect(0,0,w,12),tint);
                Fill(new Rect(0,h-12,w,12),tint);
                Fill(new Rect(0,0,12,h),tint);
                Fill(new Rect(w-12,0,12,h),tint);
            }
            const float meter = 205;
            float center = w * .5f;
            Fill(new Rect(center - 316, 16, 632, 82), Panel);
            Meter(center - 294, 26, meter, 0, Blue);
            Meter(center + 89, 26, meter, 1, Red);
            Text(new Rect(center - 81, 19, 162, 38), score[0] + "  :  " + score[1], scoreStyle, Paper);
            Text(new Rect(center - 81, 56, 162, 20), "FIRST TO " + targetWins, centerStyle, Lime);

            if (phase == RingMatch.Stage.Fighting)
            {
                var me=view[LocalIndex];
                var foe=view[1-LocalIndex];
                bool hit=!me.Guard && RingMatch.InReach(me,foe) && me.Energy>=RingMatch.Cost && me.Swing<=0 && me.Recover<=0;
                var aimColor=me.Grip!=0?Blue:hit?Lime:Paper;
                float radius=hitFlash>0?10:hit?6:3;
                var mid=new Vector2(center,h*.5f);
                Fill(new Rect(mid.x-radius-1,mid.y-radius-1,radius*2+2,radius*2+2),Ink);
                Fill(new Rect(mid.x-radius,mid.y-radius,radius*2,radius*2),aimColor);
                float angle=Vector3.SignedAngle(Aim,Vector3.ProjectOnPlane(foe.Position-me.Position,Vector3.up),Vector3.up);
                if(Mathf.Abs(angle)>56)
                {
                    bool left=angle<0;
                    var rect=new Rect(left ? 18 : w-130,mid.y-18,112,36);
                    Fill(rect,Panel);
                    Text(rect,left?"<  RIVAL":"RIVAL  >",centerStyle,LocalIndex==0?Red:Blue);
                }
                string hint=me.Teeter>0 ? "STEP IN  /  E  GRAB RAIL" :
                    me.Grip!=0 ? (me.Grip==1 ? "HOLDING RIVAL   /   Q  DROP":"ON THE RAIL   /   Q  DROP") :
                    me.Guard ? "GUARD UP" : hitFlash>0 ? (hitDamage==RingMatch.BlockDamage ? "BLOCKED" : hitDamage==RingMatch.CounterDamage ? "COUNTER   -"+hitDamage : "HIT   -"+hitDamage) :
                    me.Recover>0 && me.Swing>0 ? "OFF BALANCE" :
                    me.Energy<RingMatch.Cost ? "CATCH YOUR BREATH" : hit ? "IN RANGE" : "";
                if(hint.Length>0)
                {
                    var rect=new Rect(center-135,h-108,270,31);
                    Fill(rect,Panel);
                    Text(rect,hint,centerStyle,aimColor);
                }
            }
            if (phase != RingMatch.Stage.Fighting)
            {
                float y = phase==RingMatch.Stage.RoundOver ? 105 : h * .47f;
                Fill(new Rect(center - 161, y, 322, 102), Panel);
                string caption = phase == RingMatch.Stage.Ready ? "GET READY"
                    : winner < 0 ? "DOUBLE KO  /  REPLAY"
                    : (winner == 0 ? "BLUE" : "CORAL") + (phase == RingMatch.Stage.MatchOver ? " WINS THE MATCH" : " WINS THE ROUND");
                Text(new Rect(center - 161, y + 9, 322, 37), caption, centerStyle, Paper);
                if (phase == RingMatch.Stage.MatchOver)
                {
                    if (rematch[hosting ? 0 : 1])
                        Text(new Rect(center - 161, y + 52, 322, 32), "Waiting for the other fighter", centerStyle, Muted);
                    else if (Button(new Rect(center - 93, y + 52, 186, 34), "Rematch", Lime, Ink))
                        SendAction(RingMatch.Move.Rematch);
                }
                else
                    Text(new Rect(center - 161, y + 50, 322, 34), phase == RingMatch.Stage.Ready ? "Shift to guard. Watch the windup." : "Next round shortly", centerStyle, Muted);
            }
            Controls(w, h);
        }

        void Meter(float x, float y, float width, int who, Color color)
        {
            string player = who == 0 ? "BLUE" : practice ? "CORAL  /  CPU" : "CORAL";
            if (who == (hosting ? 0 : 1))
                player += "  /  YOU";
            if(view[who].Guard) player=(who==LocalIndex ? "YOU" : practice ? "CPU" : player)+"  /  GUARD";
            Text(new Rect(x, y, width, 22), player, labelStyle, color);
            Fill(new Rect(x,y+49,width,5),Ink);
            Fill(new Rect(x,y+49,width*Mathf.Clamp01(view[who].Energy/RingMatch.MaxEnergy),5),
                view[who].Energy>=RingMatch.Cost?Lime:Red);
            Fill(new Rect(x, y + 29, width, 12), Ink);
            Fill(new Rect(x, y + 29, width * Mathf.Clamp01(view[who].HP / (float)RingMatch.Health), 12), color);
        }

        void Controls(float w, float h)
        {
            float bar = Mathf.Min(750, w - 265);
            Fill(new Rect(16, h - 49, bar, 34), Panel);
            Text(new Rect(29, h - 49, bar - 16, 34),
                freePointer && InRing ? "Match still live    /    ESC  Resume mouse look" : "WASD  Step    LMB / F  Swing    SHIFT  Guard    RMB / E  Grab    Q  Drop    ESC  Cursor", smallStyle, Paper);
        }
    }
}
