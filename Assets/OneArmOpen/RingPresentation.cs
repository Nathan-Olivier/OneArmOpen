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
        readonly List<Mesh> arenaMeshes = new List<Mesh>();
        Camera ringCamera;
        GUIStyle titleStyle, labelStyle, smallStyle, centerStyle, scoreStyle, buttonStyle, fieldStyle, scoreStyleLeft;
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
                sun.intensity = 1.55f;
                sun.color = new Color32(255, 243, 219, 255);
            }
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color32(204, 226, 255, 255);
            RenderSettings.ambientEquatorColor = new Color32(176, 192, 222, 255);
            RenderSettings.ambientGroundColor = new Color32(176, 160, 150, 255);
            RenderSettings.fog=false;
            const float edge=RingMatch.Edge;
            var mat=Surface("Mat",new Color32(255,214,128,255));
            var dark=Surface("Rubber",new Color32(38,56,104,255));
            var handle=Surface("Handle",new Color32(255,178,38,255));
            var chalk=Surface("Marks",new Color32(255,250,236,255));
            var rope=Surface("Rope",new Color32(255,250,236,255));
            BuildScenery();
            ArenaObjects(mat,dark,handle);
            LoadMotion();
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
                    RopeVisual(a,b,rope);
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
            CombineArenaVisuals();
            handleMat = handle;
            shadowMat = Surface("Shadow", new Color32(214, 176, 104, 255));
            for (int i = 0; i < 2; i++)
            {
                puppets[i] = MakeBoxer(i, skins[i]);
                shown[i] = match.Players[i].Position;
            }
            BuildEffects();
        }

        // The arena is decorative; RingMatch owns all collision and scoring.
        // Merge rigid arena geometry by material and shadow role so the renderer
        // does not submit separate objects for every rail and floor marking.
        void CombineArenaVisuals()
        {
            var groups = new Dictionary<(Material material, bool castsShadow), List<CombineInstance>>();
            var originals = new List<GameObject>();
            foreach (Transform part in transform)
            {
                if (part.name == "Safety rail" || part.name == "Splash" || part.name == "Puff" || part == sea || part == islands || part == clouds || part == dome) continue;
                var filter = part.GetComponent<MeshFilter>();
                var renderer = part.GetComponent<MeshRenderer>();
                if (!filter || !filter.sharedMesh || !renderer || !renderer.sharedMaterial)
                    continue;
                bool casts = part.name == "Support" || part.name == "Grip";
                var key = (renderer.sharedMaterial, casts);
                if (!groups.TryGetValue(key, out var list))
                    groups.Add(key, list = new List<CombineInstance>());
                list.Add(new CombineInstance
                {
                    mesh = filter.sharedMesh,
                    transform = transform.worldToLocalMatrix * part.localToWorldMatrix
                });
                originals.Add(part.gameObject);
            }
            foreach (var group in groups)
            {
                var combined = new Mesh { name = "Arena " + group.Key.material.name };
                combined.CombineMeshes(group.Value.ToArray(), true, true);
                combined.RecalculateBounds();
                arenaMeshes.Add(combined);
                var batch = new GameObject(combined.name);
                batch.transform.SetParent(transform, false);
                batch.AddComponent<MeshFilter>().sharedMesh = combined;
                var renderer = batch.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = group.Key.material;
                renderer.shadowCastingMode = group.Key.castsShadow
                    ? UnityEngine.Rendering.ShadowCastingMode.On
                    : UnityEngine.Rendering.ShadowCastingMode.Off;
                renderer.receiveShadows = true;
            }
            foreach (var original in originals)
            {
                original.SetActive(false);
                Destroy(original);
            }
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

        // Two short spans meet at the deepest contact. Visuals never apply force.
        readonly List<(Vector3 a, Vector3 b, Vector3 normal, Transform first, Transform last)> ropes = new();
        void RopeVisual(Vector3 a, Vector3 b, Material material)
        {
            Transform Span() => Solid("Safety rail", PrimitiveType.Cube, Vector3.zero, Vector3.one, material, transform);
            Vector3 normal = a.x == b.x ? Vector3.right*Mathf.Sign(a.x) : Vector3.forward*Mathf.Sign(a.z);
            ropes.Add((a, b, normal, Span(), Span()));
        }

        void DrawRopes()
        {
            int number=0;
            foreach (var rope in ropes)
            {
                Vector3 span = rope.b - rope.a;
                float travel = 0, along = .5f;
                foreach (Vector3 pos in shown)
                {
                    float t = Vector3.Dot(pos-rope.a, span)/span.sqrMagnitude;
                    float push = Vector3.Dot(pos, rope.normal) - RingMatch.RopeLine;
                    if (t < -.02f || t > 1.06f || pos.y < -.05f || pos.y > 1.18f || push <= travel) continue;
                    travel = Mathf.Min(push, RingMatch.Edge-RingMatch.RopeLine);
                    along = Mathf.Clamp(t,.05f,.95f);
                }
                Vector3 bend = rope.a + span*along + rope.normal*travel;
                float grown = RopeNow(number++/2);
                Link(rope.first, rope.a, Vector3.Lerp(rope.a, bend, grown*2), .076f);
                Link(rope.last, bend, Vector3.Lerp(bend, rope.b, grown*2-1), grown>.5f?.076f:0);
            }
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
        Vector3 eyeOffset;
        float eyeRoll,eyeFov;
        void DrawFighters()
        {
            bool lobby = phase == RingMatch.Stage.Waiting;
            // The way from the lobby into the first round is one movement, without a cut.
            bool enter = lastLobby && Opening;
            bool fresh = (drawnRound!=round || lobby!=lastLobby) && !enter;
            lastLobby=lobby;
            drawnRound=round;
            float dt = Mathf.Min(Time.unscaledDeltaTime,.045f);
            Mine.Input=localMove;
            PlaceFighters(lobby,fresh || enter,dt);
            IntroFrame(enter,dt);
            if (!ringCamera) return;
            hurtFlash=fresh?0:Mathf.MoveTowards(hurtFlash,0,dt*2.4f);
            if(fresh || enter) ClearFeedback();
            HudMotion(fresh || enter,dt);
            if(Opening && Flight<1 && introFrames<=1) outside=true;
            for (int i = 0; i < 2; i++)
            {
                int wanted = lobby && (!network.IsListening || hosting) && i == 0 ? localSkin
                    : lobby && network.IsListening && !hosting && i == 1 ? localSkin
                    : skins[i];
                bool swapped = EnsureSkin(i, wanted);
                Pose(i, fresh || swapped, !lobby && i == LocalIndex && !outside, dt);
            }
            if(outside) puppets[LocalIndex].ViewGlove=Vector3.zero;
            ArenaFrame();
            SceneryFrame();
            DrawRopes();
            var cam=ringCamera.transform;
            if(lobby)
            {
                LobbyView(out var seat,out var view2,out float lobbyFov);
                ringCamera.fieldOfView=lobbyFov;
                cam.SetPositionAndRotation(seat,view2);
                return;
            }
            var mine=puppets[LocalIndex];
            var fighter=view[LocalIndex];
            // Keep raw yaw and elevation immediate. Only secondary motion is filtered.
            float amount=shake*.4f;
            var kick=KickNow()*amount;
            float sway=injuryMotion?Mathf.Max(fighter.Loss(Zone.Head),fighter.Loss(Zone.Neck))
                *(Mathf.Sin(Time.time*3.4f)*2.7f+Mathf.Sin(Time.time*13)*mine.Shock*4):0;
            float roll=-Vector3.Dot(mine.Lean,Quaternion.Euler(0,yaw,0)*Vector3.right)*9
                +Mathf.Sin(mine.Stride*Mathf.PI)*1.3f+mine.Shock*3+sway
                +Mathf.Sin(Time.time*17)*Mathf.Clamp01(fighter.Teeter*3)*2.6f;
            var impact=Quaternion.Inverse(Quaternion.Euler(0,yaw,0))*fighter.Body.Rotation;
            roll+=impact.z*.21f;
            var offset=mine.Joints[Head]-shown[LocalIndex];
            offset=Vector3.ClampMagnitude(offset-Vector3.up*1.6f,.45f)*Mathf.Min(1,amount)+Vector3.up*1.6f;
            if(fighter.Floored || mine.Fallen) offset=Vector3.Lerp(offset,
                new Vector3(0,Mathf.Clamp(mine.Joints[Head].y-shown[LocalIndex].y,.54f,1.7f),0),.84f);
            float blend=fresh || outside?1:1-Mathf.Exp(-26*dt);
            eyeOffset=Vector3.Lerp(eyeOffset,offset,blend);
            eyeRoll=Mathf.Lerp(eyeRoll,(roll+(mine.Fallen?18:fighter.Floored?10:0))*amount,blend);
            eyeFov=Mathf.Lerp(eyeFov,TallView+(Mathf.Min(new Vector2(OwnVelocity.x,OwnVelocity.z).magnitude*.7f,3.7f)
                +feedback.sprintView*Mathf.InverseLerp(5.4f,7.3f,new Vector2(OwnVelocity.x,OwnVelocity.z).magnitude)-fighter.Recoil*2.6f)*amount,fresh || outside?1:1-Mathf.Exp(-11*dt));
            viewPunch=fresh?0:Mathf.MoveTowards(viewPunch,0,dt*7);
            var rot=Quaternion.Euler(pitch+amount*(mine.Shock*3+impact.x*.14f+(mine.Fallen?-12:0)),yaw,eyeRoll+kick.z);
            var eye=shown[LocalIndex]+eyeOffset+Aim*(.097f+.396f*Mathf.InverseLerp(34,82,pitch));
            eye+=rot*new Vector3(kick.x,kick.y,0);
            float across=eyeFov-viewPunch*4*amount;
            Fly(ref eye,ref rot,ref across);
            cam.SetPositionAndRotation(eye,rot);
            ringCamera.fieldOfView=across;
        }

        void OnGUI()
        {
            EnsureStyles();
            float scale = UiScale;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            float w = Screen.width / scale;
            float h = Screen.height / scale;
            bool options = optionsOpen;
            if (phase == RingMatch.Stage.Waiting && options) { }
            else if (phase == RingMatch.Stage.Waiting)
                Lobby(w, h);
            else if(phase==RingMatch.Stage.Draft) CardTable(w,h);
            else
            {
                DrawFeedback(w,h,scale);
                MatchHud(w,h);
            }
            DrawMeters(w,h);
            if (options) Options(w, h);
            else if (!InRing)
            {
                if (network != null && (practice || network.IsListening) && Button(new Rect(w - 124, phase == RingMatch.Stage.Draft ? 16 : h - 49, 108, 34), "Leave", Panel, Paper))
                    Leave();
                if (phase == RingMatch.Stage.MatchOver && Button(new Rect(w - 244, h - 49, 108, 34), "Options", Panel, Paper))
                    OpenOptions();
            }
        }

        void EnsureStyles()
        {
            if (titleStyle != null)
                return;
            micro=Style(11,FontStyle.Bold,TextAnchor.MiddleLeft);
            digits=Style(12,FontStyle.Bold,TextAnchor.MiddleRight);
            titleStyle = Style(42, FontStyle.Bold, TextAnchor.MiddleLeft);
            labelStyle = Style(17, FontStyle.Bold, TextAnchor.MiddleLeft);
            smallStyle = Style(14, FontStyle.Normal, TextAnchor.MiddleLeft);
            lobbyStatusStyle = new GUIStyle(smallStyle) { wordWrap = true };
            centerStyle = Style(18, FontStyle.Bold, TextAnchor.MiddleCenter);
            scoreStyle = Style(30, FontStyle.Bold, TextAnchor.MiddleCenter);
            scoreStyleLeft = Style(30, FontStyle.Bold, TextAnchor.MiddleLeft);
            buttonStyle = Style(16, FontStyle.Bold, TextAnchor.MiddleCenter);
            smallCenter = Style(13, FontStyle.Bold, TextAnchor.MiddleCenter);
            popStyle = Style(17, FontStyle.Bold, TextAnchor.MiddleLeft);
            noteStyle = Style(15, FontStyle.Bold, TextAnchor.MiddleLeft);
            MakeShapes();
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
            const float height = 470;
            float x = 32;
            float y = Mathf.Max(38, (h - height) * .53f);
            Round(new Rect(x, y, width, height), Panel, 18);
            Text(new Rect(x + 24, y + 16, 368, 50), "ONE ARM OPEN", titleStyle, Paper);
            Text(new Rect(x + 26, y + 73, 364, 25), "FRIENDS ALPHA   /   v0.12.0   /   1 v 1", smallStyle, Lime);
            if (relayBusy)
            {
                Text(new Rect(x + 26, y + 119, 365, 33), "Connecting to online play…", labelStyle, Paper);
            }
            else if (network.IsListening)
            {
                if (usingRelay && hosting)
                    InviteLobby(x, y);
                else if (hosting && guest != NoClient)
                {
                    // Local matches start by themselves. This is for a second try after a start that failed.
                    if (Button(new Rect(x + 26, y + 121, 364, 40), "Start Match", Lime, Ink)) StartHostedRound();
                }
                else
                    Text(new Rect(x + 26, y + 121, 366, 33), hosting ? "Waiting for your friend…" : "You're joining with the red glove.", labelStyle, Paper);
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
                Color skinFill = SkinAccents[localSkin];
                if (Button(new Rect(x + 26, y + 282, 364, 32), "Change Skin   ·   " + SkinNames[localSkin], skinFill, Ink))
                    CycleSkin();
            }
            if(!relayBusy && !network.IsListening && !network.ShutdownInProgress)
                MatchOptions(x+26,y+320);
            if(Button(new Rect(x+26,y+360,364,36),"Options",Ink,Paper)) OpenOptions();
            bool idle=string.IsNullOrEmpty(status) && !relayBusy && !network.IsListening && !showLocal && !configuringHost;
            Text(new Rect(x + 26, y + 406, 370, 50), idle ? "New here? Try Practice vs CPU first." : status, lobbyStatusStyle, Muted);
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
            Text(new Rect(x + 26, y + 252, 365, 20), "First to " + targetWins+"   /   "+Loadout.Arenas[(int)arena], smallStyle, Muted);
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
            float center = w * .5f;
            bool paused = freePointer && InRing;
            // The flight into the ring keeps the screen free.
            if (!outside)
            {
                ScorePlate(center);
                if (!optionsOpen) { LocalHud(h); FightCards(center,h); }
                if (phase != RingMatch.Stage.Fighting || paused) RoundInfo();
            }
            if (optionsOpen) return;
            if (paused)
            {
                PauseDetails(w, h);
                // The match was left with the button above.
                if (!InRing) return;
            }
            ControlList(w, h);
            Countdown(center, h);

            if (phase == RingMatch.Stage.Fighting)
            {
                var me=view[LocalIndex];
                var foe=view[1-LocalIndex];
                HandsMeter(Mine,center,h);
                var kind=me.Charge>0?me.Select(RingMatch.Move.PowerUp):Mine.Select(PunchNow);
                float cost=me.Price(kind);
                bool hit=!me.Floored && me.Grip==0 && !me.Guard && RingMatch.InRadius(shown[LocalIndex],shown[1-LocalIndex],Aim,me.Reach+PunchSpec.For(kind).Range) && me.Energy>=cost && me.Swing<=0 && me.Recover<=0;
                var aimColor=me.Grip!=0?Blue:hit?Lime:Paper;
                float radius=hit?6:3;
                var mid=new Vector2(center,h*.5f);
                Round(new Rect(mid.x-radius-1,mid.y-radius-1,radius*2+2,radius*2+2),Vivid(Ink),radius+1);
                Round(new Rect(mid.x-radius,mid.y-radius,radius*2,radius*2),Vivid(aimColor),radius);
                float angle=Vector3.SignedAngle(Aim,Vector3.ProjectOnPlane(shown[1-LocalIndex]-shown[LocalIndex],Vector3.up),Vector3.up);
                if(!freePointer && Mathf.Abs(angle)>56)
                {
                    bool left=angle<0;
                    var rect=new Rect(left ? 18 : w-130,mid.y-18,112,36);
                    var list=ControlBox(w,h);
                    if(list.Overlaps(rect)) rect.x=list.x-122;
                    Round(rect,Panel,12);
                    Text(rect,left?"<  RIVAL":"RIVAL  >",centerStyle,LocalIndex==0?Red:Blue);
                }
                string hint=me.Floored ? "" :
                    me.Teeter>0 && !me.FreeGrab ? edgeHint :
                    me.Teeter>0 ? railHint :
                    me.Grip!=0 ? (me.Grip==1 ? throwHint:holdHint) :
                    foe.Open>0 && !foe.Floored && !me.Guard && me.Swing<=0 && me.Open<=0 ? "COUNTER NOW" : "";
                if(me.Floored) RecoveryPrompt(me,center,w,h);
                if(hint.Length>0)
                {
                    var rect=new Rect(center-196,h-196,392,31);
                    var list=ControlBox(w,h);
                    if(list.width>0) rect.x=Mathf.Min(rect.x,list.x-400);
                    Round(rect,Panel,12);
                    Text(rect,hint,Fitting(hint,centerStyle,rect.width),aimColor);
                }
            }
            if (phase != RingMatch.Stage.Fighting && !Opening)
            {
                float y = phase==RingMatch.Stage.RoundOver ? 105 : h * .47f;
                Round(new Rect(center - 181, y, 362, 102), Panel, 16);
                string caption = phase == RingMatch.Stage.Ready ? "ROUND "+round
                    : winner < 0 ? "BOTH OUT"
                    : (winner == LocalIndex ? "YOU WIN" : (practice ? "CPU" : winner == 0 ? "BLUE" : "RED") + " WINS") + (phase == RingMatch.Stage.MatchOver ? " THE MATCH" : " THE ROUND");
                Text(new Rect(center - 181, y + 9, 362, 37), caption, centerStyle, winner < 0 || phase == RingMatch.Stage.Ready ? Paper : winner == 0 ? Blue : Red);
                if (phase == RingMatch.Stage.MatchOver)
                {
                    if (rematch[hosting ? 0 : 1])
                        Text(new Rect(center - 161, y + 52, 322, 32), "Waiting for the other fighter", centerStyle, Muted);
                    else if (Button(new Rect(center - 93, y + 52, 186, 34), "Rematch", Lime, Ink))
                        SendAction(RingMatch.Move.Rematch);
                }
                else
                    Text(new Rect(center - 181, y + 50, 362, 34), phase == RingMatch.Stage.Ready ? "Get ready" : RoundCause(), centerStyle, Muted);
            }
        }

        // Lobby only. In a match the list is at the right, see ControlList.
        // Names of keys can be long. Then the text gets smaller instead of losing its ends.
        GUIStyle Fitting(string text, GUIStyle style, float width)
        {
            measured.text = text;
            return style.CalcSize(measured).x > width - 8 ? smallCenter : style;
        }

        void Controls(float w, float h)
        {
            measured.text = controlLine;
            float bar = Mathf.Min(smallStyle.CalcSize(measured).x + 30, w - 32);
            Round(new Rect(16, h - 49, bar, 34), Panel, 12);
            Text(new Rect(29, h - 49, bar - 16, 34),
                controlLine, smallStyle, Paper);
        }
    }
}
