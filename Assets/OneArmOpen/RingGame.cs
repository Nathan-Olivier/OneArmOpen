using System;
using System.Net;
using System.Net.Sockets;
using Unity.Collections;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OneArmOpen
{
    public sealed partial class RingGame : MonoBehaviour
    {
        const ulong NoClient = ulong.MaxValue;
        const string InputMessage = "oao.input.1";
        const string StateMessage = "oao.state.1";
        readonly RingMatch match = new RingMatch();
        readonly RingMatch.Fighter[] view = { new RingMatch.Fighter(), new RingMatch.Fighter() };
        readonly int[] score = new int[2];
        readonly int[] skins = new int[2];
        readonly bool[] rematch = new bool[2];
        int localSkin;
        const string SkinPrefKey = "oao.fighter";
        // The empty seat and the CPU wear the other colour, so the first match is never blue against blue.
        int OtherSkin => localSkin == 1 ? 0 : 1;
        NetworkManager network;
        UnityTransport transport;
        ulong guest = NoClient;
        ulong reserved = NoClient;
        string address = "127.0.0.1";
        string portText = "7777";
        string status = "";
        float joinStarted, lastRemoteInput, timer;
        float lastFixedTime, lastStateTime;
        readonly Vector3[] prevPos = new Vector3[2];
        readonly Vector3[] currPos = new Vector3[2];
        Vector2 lastSentMove;
        bool lastSentGuard;
        int round, winner = -1;
        RingMatch.Stage phase;
        bool hosting;
        Vector2 localMove;
        bool localGuard, localSprint;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "SampleScene")
                new GameObject("One Arm Open").AddComponent<RingGame>();
        }

        void Awake()
        {
            Application.runInBackground = true;
            useGUILayout = false;
            Time.maximumDeltaTime = .05f;
            Time.fixedDeltaTime = RingMatch.Step;
            localSkin = Mathf.Clamp(PlayerPrefs.GetInt(SkinPrefKey, 0), 0, SkinNames.Length - 1);
            skins[0] = localSkin;
            skins[1] = OtherSkin;
            transport = gameObject.AddComponent<UnityTransport>();
            network = gameObject.AddComponent<NetworkManager>();
            network.NetworkConfig = new NetworkConfig
            {
                ProtocolVersion = 20,
                NetworkTransport = transport,
                NetworkTopology = NetworkTopologyTypes.ClientServer,
                EnableSceneManagement = false,
                ConnectionApproval = true,
                ForceSamePrefabs = false,
                TickRate = 50
            };
            network.ConnectionApprovalCallback = Approve;
            network.OnClientConnectedCallback += Connected;
            network.OnClientDisconnectCallback += Disconnected;
            network.OnTransportFailure += TransportFailed;
            var settings=Resources.Load<RubberBonesSettings>("RubberBones");
            if(settings && settings.drives!=null)
                for(int i=0;i<2;i++)match.Players[i].Body.Tune=future.Players[i].Body.Tune=settings.drives;
            var combat=Resources.Load<CombatSettings>("Impact");
            if(combat && combat.rules!=null) CombatRules.Now=combat.rules;
            if(combat && combat.feedback!=null) feedback=combat.feedback;
            var knockdowns=Resources.Load<KnockdownSettings>("DownButNotOut");
            if(knockdowns && knockdowns.rules!=null)
                for(int i=0;i<2;i++)match.Players[i].Rules=future.Players[i].Rules=knockdowns.rules;
            match.Opening = IntroTime;
            LoadRecovery();
            LoadOptions();
            LoadGraphics();
            BuildWorld();
            CopyHostState();
        }

        void OnDestroy()
        {
            SetPointer(false);
            UnbindText();
            DisposeEffects();
            DisposeShapes();
            DisposeScenery();
            RestoreGraphics();
            foreach (var mesh in arenaMeshes)
                Destroy(mesh);
            foreach (var material in materials)
                Destroy(material);
            if (!network)
                return;
            network.OnClientConnectedCallback -= Connected;
            network.OnClientDisconnectCallback -= Disconnected;
            network.OnTransportFailure -= TransportFailed;
        }

        bool StartSession(bool host)
        {
            if (relayBusy || network.IsListening || network.ShutdownInProgress)
                return false;
            if (!ushort.TryParse(portText, out ushort port) || port == 0)
            {
                status = "Enter a UDP port from 1 to 65535.";
                return false;
            }
            string destination = host ? "127.0.0.1" : address.Trim();
            if (!IPAddress.TryParse(destination, out var ip) || ip.AddressFamily != AddressFamily.InterNetwork)
            {
                status = "Enter the host's IPv4 address.";
                return false;
            }

            usingRelay = false;
            inviteCode = "";
            match.TargetWins = RingMatch.Wins;
            transport.UseWebSockets = false;
            transport.SetConnectionData(destination, port, host ? "0.0.0.0" : null);
            return StartPreparedSession(host,
                host ? $"Waiting for a friend on UDP {port}..." : $"Connecting to {destination}:{port}...",
                host ? $"Could not host on UDP {port}. Try a different port." : "Could not start the client.");
        }

        bool StartPreparedSession(bool host, string connecting, string failure)
        {
            if(host) ConfigureMatch();
            match.Wait();
            CopyHostState();
            guest = reserved = NoClient;
            powerHeld=practice=false;
            ResetSync();
            localMove = Vector2.zero;
            hosting = host;
            // Until someone picks a fighter, the host is blue and the guest is red.
            if (!PlayerPrefs.HasKey(SkinPrefKey)) localSkin = host ? 0 : 1;
            // An earlier host may have left their fighter here.
            if (host) { skins[0] = localSkin; skins[1] = OtherSkin; }
            joined = false;
            // The host turns away a game with other fight settings. Sliders can move at any time, so this is taken now.
            network.NetworkConfig.ConnectionData = System.BitConverter.GetBytes(FightSettings());
            status = connecting;
            joinStarted = Time.unscaledTime;
            bool started = host ? network.StartHost() : network.StartClient();
            if (!started)
            {
                status = failure;
                return false;
            }

            var messages = network.CustomMessagingManager;
            if (host)
                messages.RegisterNamedMessageHandler(InputMessage, ReadInput);
            else
                messages.RegisterNamedMessageHandler(StateMessage, ReadState);
            return true;
        }

        // The host let this guest in, so a disconnect is not about the code or the build.
        bool joined;

        const string RingFull = "The ring already has two fighters.";
        const string OtherSettings = "Your fight settings differ from the host's. Use the same build on both computers.";

        // The end of the settings number, short enough to compare by eye. F3 shows it too.
        string SettingsCode() => (FightSettings() & 0xFFFF).ToString("X4");

        // Netcode puts its own words around the reason. Null when the host did not turn this player away.
        string Refusal(string reason)
        {
            if (string.IsNullOrEmpty(reason)) return null;
            if (reason.Contains(RingFull)) return RingFull;
            int at = reason.IndexOf(OtherSettings, System.StringComparison.Ordinal);
            return at < 0 ? null : reason.Substring(at).Trim() + ", yours " + SettingsCode() + ".";
        }

        ulong FightSettings() => SettingsPrint.Of(CombatRules.Now, match.Players[0].Rules, match.Players[0].Body.Tune);

        void Approve(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            bool own = request.ClientNetworkId == NetworkManager.ServerClientId;
            bool same = own || request.Payload != null && request.Payload.Length == sizeof(ulong)
                && System.BitConverter.ToUInt64(request.Payload, 0) == FightSettings();
            response.Approved = own || same && reserved == NoClient;
            response.CreatePlayerObject = false;
            response.Reason = response.Approved ? null : same ? RingFull : OtherSettings + " Host " + SettingsCode();
            if (response.Approved && !own)
                reserved = request.ClientNetworkId;
        }

        void Connected(ulong id)
        {
            if (!hosting)
            {
                joined = true;
                status = usingRelay ? "Connected. Waiting for the host to start." : "Connected. Waiting for the ring...";
                return;
            }
            if (id == NetworkManager.ServerClientId)
                return;
            guest = id;
            ForgetGuest();
            lastRemoteInput = Time.unscaledTime;
            if (usingRelay)
                status = "Friend joined. Start when you're ready.";
            else
                match.Begin();
            Debug.Log("[OneArmOpen] Two fighters connected.");
        }

        void Disconnected(ulong id)
        {
            // Our own doing. Leave and TransportFailed have already said why.
            if (network.ShutdownInProgress) { guest = reserved = NoClient; return; }
            if (hosting)
            {
                if (id == reserved)
                    reserved = NoClient;
                if (id != guest)
                    return;
                guest = NoClient;
                skins[1] = OtherSkin;
                match.Wait();
                CopyHostState();
                status = usingRelay ? "Friend disconnected. You can invite them again."
                    : $"Friend disconnected. Waiting on UDP {portText}...";
                return;
            }
            joinCode = "";
            OwnSkins();
            string reason = network.DisconnectReason;
            match.Wait();
            CopyHostState();
            status = Refusal(reason) ?? (joined ? "The host left, or the connection was lost."
                : usingRelay ? "Could not join. Use the same build on both computers, then try a new invite."
                : "Could not join. Use the same build on both computers, and check the address and UDP port.");
        }

        void TransportFailed()
        {
            status = usingRelay ? "Connection to Relay lost. Create or join a new match."
                : "The transport failed. Check the UDP port and try again.";
            joinCode = "";
            OwnSkins();
            match.Wait();
            CopyHostState();
        }

        void Leave()
        {
            if (!practice) network.Shutdown();
            practice = false;
            OwnSkins();
            match.Wait();
            CopyHostState();
            inviteCode = "";
            joinCode = "";
            status = "Left the session.";
        }

        // Back to the fighters of this lobby. A guest without a chosen fighter was red for that match only.
        void OwnSkins()
        {
            if (!PlayerPrefs.HasKey(SkinPrefKey)) localSkin = 0;
            skins[0] = localSkin;
            skins[1] = OtherSkin;
        }

        void Update()
        {
            if (network.IsListening && !hosting && !network.IsConnectedClient && Time.unscaledTime - joinStarted > 12)
            {
                Leave();
                status = usingRelay ? "Connection timed out. Ask for a new invite and try again."
                    : "Connection timed out. Check the host address and UDP port.";
            }

            Meters();
            MenuInput();
            OptionsInput();
            CardFrame();
            ReadControls();
            DrawFighters();
        }

        float yaw, pitch;
        int aimRound = -1;
        bool freePointer, wasInRing;
        int LocalIndex => hosting ? 0 : 1;
        bool InRing => phase != RingMatch.Stage.Waiting && phase != RingMatch.Stage.MatchOver && phase != RingMatch.Stage.Draft;
        Vector3 Aim => Quaternion.Euler(0, yaw, 0) * Vector3.forward;

        void SetPointer(bool locked)
        {
            var mode = locked ? CursorLockMode.Locked : CursorLockMode.None;
            if (Cursor.lockState != mode) Cursor.lockState = mode;
            Cursor.visible = !locked;
        }

        void OnApplicationFocus(bool focused)
        {
            if (!focused && InRing)
            {
                CancelPower();
                freePointer = true;
                localMove = Vector2.zero;
                SetPointer(false);
            }
        }

        bool Paused => practice && freePointer && InRing && !Application.isBatchMode;

        void ReadControls()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            localMove = Vector2.zero;
            localGuard = localSprint = localRecover = false;
            if (!InRing)
            {
                powerHeld=false;
                if (wasInRing) SetPointer(false);
                wasInRing = freePointer = false;
                aimRound = -1;
                return;
            }
            if (aimRound != round)
            {
                powerHeld=false;
                aimRound = round;
                pitch = 6;
                yaw = hosting ? 90 : -90;
            }
            if (!wasInRing)
            {
                wasInRing = true;
                freePointer = !Application.isFocused;
                SetPointer(!freePointer);
            }
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame && closedFrame != Time.frameCount)
            {
                CancelPower();
                freePointer = !freePointer;
                SetPointer(!freePointer);
                return;
            }
            if (!freePointer && Cursor.lockState != CursorLockMode.Locked && Application.isFocused)
            {
                CancelPower();
                freePointer=true;
                SetPointer(false);
            }
            if (freePointer || !Application.isFocused || (!practice && !network.IsConnectedClient))
                return;

            if (mouse != null && phase != RingMatch.Stage.RoundOver)
            {
                Vector2 delta = Vector2.ClampMagnitude(mouse.delta.ReadValue(), 380 / Mathf.Min(1, mouseSpeed));
                yaw += delta.x * .115f * mouseSpeed;
                pitch = Mathf.Clamp(pitch - delta.y * .105f * mouseSpeed * (invertLook ? -1 : 1), -61, 87);
            }
            // The arrows also turn the view, unless the player gave them another job.
            int Turn(Key key) => keyboard != null && System.Array.IndexOf(keys, (int)key) < 0 && keyboard[key].isPressed ? 1 : 0;
            yaw += (Turn(Key.RightArrow) - Turn(Key.LeftArrow)) * 142f * Time.unscaledDeltaTime;
            yaw = Mathf.DeltaAngle(0, yaw);
            if (phase != RingMatch.Stage.Fighting)
                return;
            localGuard = Held(Act.Guard) && Time.unscaledTime>=guardLock;
            localSprint = Held(Act.Sprint);
            localMove = Vector2.ClampMagnitude(new Vector2((Held(Act.Right) ? 1 : 0) - (Held(Act.Left) ? 1 : 0),
                (Held(Act.Forward) ? 1 : 0) - (Held(Act.Back) ? 1 : 0)), 1);
            if (!ReadRecovery()) ReadHands();

            if (!hosting && network.IsConnectedClient && (localGuard != lastSentGuard || localSprint != lastSentSprint || localRecover != lastSentRecover || (localMove - lastSentMove).sqrMagnitude > .001f))
                SendInput(true);
        }

        static void SetLook(RingMatch.Fighter fighter, float heading, float elevation)
        {
            fighter.Facing = Quaternion.Euler(0, heading, 0) * Vector3.forward;
            fighter.Pitch = elevation;
        }

        FeedbackRules feedback=new FeedbackRules();
        bool practice;
        float botDelay;
        void StartPractice()
        {
            if (relayBusy || network.IsListening || network.ShutdownInProgress) return;
            practice = hosting = true;
            ResetSync();
            usingRelay = false;
            guest = reserved = NoClient;
            status = "";
            match.TargetWins = 3;
            ConfigureMatch();
            skins[0] = localSkin;
            skins[1] = OtherSkin;
            match.Begin();
            CopyHostState();
        }

        void Spar()
        {
            if(match.Phase==RingMatch.Stage.Draft)
            {
                SparPick();
                return;
            }
            if (match.Phase == RingMatch.Stage.MatchOver)
            {
                match.Queue(1, RingMatch.Move.Rematch);
                return;
            }
            if (match.Phase != RingMatch.Stage.Fighting)
            {
                botDelay = .7f;
                botCombo = 0;
                botCharge = 0;
                return;
            }
            var bot = match.Players[1];
            if (SparRecovery(bot)) return;
            var delta = Vector3.ProjectOnPlane(match.Players[0].Position-bot.Position, Vector3.up);
            if (delta.sqrMagnitude > .01f)
                bot.Facing = Vector3.RotateTowards(bot.Facing, delta.normalized, RingMatch.Step*6.5f, 0);
            bot.Pitch=match.Round%3==0?26:match.Round%3==1?5:14;
            SparFight(bot,match.Players[0],delta);
        }

        void FixedUpdate()
        {
            if (!practice && (!network.IsListening || network.ShutdownInProgress))
                return;
            // Alone against the computer the pause menu really pauses.
            if (Paused) return;
            // Nobody should lose a card choice in practice because they looked at another window.
            if (practice && phase == RingMatch.Stage.Draft && !Application.isFocused && !Application.isBatchMode) return;
            if (hosting)
            {
                match.Players[0].Input = localMove;
                match.Players[0].GuardHeld = localGuard;
                match.Players[0].SprintHeld = localSprint;
                match.Players[0].RecoverHeld = localRecover;
                if (aimRound == match.Round && InRing)
                    SetLook(match.Players[0], yaw, pitch);
                if (practice) Spar();
                else if (Time.unscaledTime - lastRemoteInput > .45f)
                {
                    match.Players[1].Input = Vector2.zero;
                    match.Players[1].GuardHeld = match.Players[1].SprintHeld = false;
                    match.Players[1].RecoverHeld = false;
                    match.Players[1].Charge=0;
                }
                match.Hold = WaitForBoth();
                match.Tick();
                hostTick++;
                CopyHostState();
                if (guest != NoClient)
                    SendState();
            }
            else if (network.IsConnectedClient)
            {
                SendInput(false);
                Foresee();
            }
        }

        void CycleSkin()
        {
            localSkin = (localSkin + 1) % SkinNames.Length;
            PlayerPrefs.SetInt(SkinPrefKey, localSkin);
            PlayerPrefs.Save();
            if (hosting || !network.IsListening)
            {
                skins[0] = localSkin;
                if (!network.IsListening) skins[1] = OtherSkin;
            }
            else
                skins[1] = localSkin;
        }

        Arena selectedMap, arena;
        bool upgrades=true, draft;
        float clockSeconds, previewStart=-10;
        void ConfigureMatch() { match.Map=selectedMap; match.DraftEnabled=upgrades; }

        void CopyHostState()
        {
            bool resetPos = round != match.Round || phase != match.Phase && match.Phase == RingMatch.Stage.Waiting;
            phase = match.Phase;
            round = match.Round;
            winner = match.Winner;
            timer = match.Timer;
            targetWins = match.TargetWins;
            arena=match.Map;
            draft=match.DraftEnabled;
            clockSeconds=match.Clock;
            for (int i = 0; i < 2; i++)
            {
                var from = match.Players[i];
                var to = view[i];
                prevPos[i] = resetPos ? from.Position : currPos[i];
                currPos[i] = from.Position;
                to.Position = from.Position;
                to.Facing = from.Facing;
                to.Stride = from.Stride;
                to.Pitch = from.Pitch;
                to.Velocity = from.Velocity;
                to.Tilt = from.Tilt;
                to.TiltRate = from.TiltRate;
                to.StrikeDir=from.StrikeDir;
                to.Energy=from.Energy;
                to.Teeter=from.Teeter;
                to.Grounded=from.Grounded;
                to.Recover=from.Recover;
                to.Guard=from.Guard;
                to.HP = from.HP;
                to.Grip = from.Grip;
                to.Anchor = from.Anchor;
                to.Swing = from.Swing;
                to.Gear=from.Gear;
                to.GuardCount=from.GuardCount;
                to.Worked=from.Worked;
                to.Armed=from.Armed;
                to.Spared=from.Spared;
                to.Down=from.Down;
                to.DownDuration=from.DownDuration;
                to.StrikePitch=from.StrikePitch;
                to.SwingSpeed=from.SwingSpeed;
                to.Cards=from.Cards;
                to.Choice=from.Choice;
                to.Body.LastZone=from.Body.LastZone;
                to.Offers[0]=from.Offers[0];
                to.Offers[1]=from.Offers[1];
                to.Offers[2]=from.Offers[2];
                to.Kind=from.Kind;
                to.Outcome=from.Outcome;
                to.Depth=from.Depth;
                to.Charge=from.Charge;
                to.Link=from.Link;
                to.Buffer=from.Buffer;
                to.Buffered=from.Buffered;
                to.BufferClick=from.BufferClick;
                to.Click=from.Click;
                to.RestDelay=from.RestDelay;
                to.Slide=from.Slide;
                to.RamRest=from.RamRest;
                to.Dash=from.Dash;
                to.DashWait=from.DashWait;
                to.Sprinting=from.Sprinting;
                to.Open=from.Open;
                to.Recoil=from.Recoil;
                to.AttackId=from.AttackId;
                to.ResolvedId=from.ResolvedId;
                to.State=from.State;
                to.HitCount=from.HitCount;
                to.HitTotal=from.HitTotal;
                to.HitDepth=from.HitDepth;
                to.HitKind=from.HitKind;
                to.HitResult=from.HitResult;
                to.HitSpot=from.HitSpot;
                to.Cause=from.Cause;
                to.Need=from.Need;
                to.Progress=from.Progress;
                to.Stun=from.Stun;
                to.Body.Rotation=from.Body.Rotation;
                to.Body.Support=from.Body.Support;
                System.Array.Copy(from.Body.Injury,to.Body.Injury,RingBody.N);
                System.Array.Copy(from.Body.Point,to.Body.Point,RingBody.N);
                score[i] = match.Score[i];
                rematch[i] = match.Rematch[i];
            }
            lastFixedTime = Time.fixedTime;
            lastStateTime = Time.unscaledTime;
        }
    }
}
