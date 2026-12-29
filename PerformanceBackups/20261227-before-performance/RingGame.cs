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
        const string ActionMessage = "oao.action.1";
        const string StateMessage = "oao.state.1";
        readonly RingMatch match = new RingMatch();
        readonly RingMatch.Fighter[] view = { new RingMatch.Fighter(), new RingMatch.Fighter() };
        readonly int[] score = new int[2];
        readonly int[] skins = new int[2];
        readonly bool[] rematch = new bool[2];
        int localSkin;
        int lastSentSkin = -1;
        const string SkinPrefKey = "oao.skin";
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
        bool localGuard;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "SampleScene")
                new GameObject("One Arm Open").AddComponent<RingGame>();
        }

        void Awake()
        {
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 1;
            Time.maximumDeltaTime = .05f;
            Time.fixedDeltaTime = RingMatch.Step;
            localSkin = Mathf.Clamp(PlayerPrefs.GetInt(SkinPrefKey, 0), 0, SkinNames.Length - 1);
            skins[0] = localSkin;
            skins[1] = 0;
            transport = gameObject.AddComponent<UnityTransport>();
            network = gameObject.AddComponent<NetworkManager>();
            network.NetworkConfig = new NetworkConfig
            {
                ProtocolVersion = 6,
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
            BuildWorld();
            CopyHostState();
        }

        void OnDestroy()
        {
            SetPointer(false);
            UnbindText();
            DisposeEffects();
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
            match.Wait();
            CopyHostState();
            guest = reserved = NoClient;
            localMove = Vector2.zero;
            hosting = host;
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
            {
                messages.RegisterNamedMessageHandler(InputMessage, ReadInput);
                messages.RegisterNamedMessageHandler(ActionMessage, ReadAction);
            }
            else
            {
                messages.RegisterNamedMessageHandler(StateMessage, ReadState);
            }
            return true;
        }

        void Approve(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            bool own = request.ClientNetworkId == NetworkManager.ServerClientId;
            response.Approved = own || reserved == NoClient;
            response.CreatePlayerObject = false;
            response.Reason = response.Approved ? null : "The ring already has two fighters.";
            if (response.Approved && !own)
                reserved = request.ClientNetworkId;
        }

        void Connected(ulong id)
        {
            if (!hosting)
            {
                status = usingRelay ? "Connected. Waiting for the host to start." : "Connected. Waiting for the ring...";
                return;
            }
            if (id == NetworkManager.ServerClientId)
                return;
            guest = id;
            lastRemoteInput = Time.unscaledTime;
            if (usingRelay)
                status = "Friend joined. Start when you're ready.";
            else
                match.Begin();
            Debug.Log("[OneArmOpen] Two fighters connected.");
        }

        void Disconnected(ulong id)
        {
            if (hosting)
            {
                if (id == reserved)
                    reserved = NoClient;
                if (id != guest)
                    return;
                guest = NoClient;
                skins[1] = 0;
                match.Wait();
                CopyHostState();
                status = usingRelay ? "Friend disconnected. You can invite them again."
                    : $"Friend disconnected. Waiting on UDP {portText}...";
                return;
            }
            joinCode = "";
            string reason = network.DisconnectReason;
            match.Wait();
            CopyHostState();
            status = usingRelay ? "Disconnected. Check the code or ask for a new invite."
                : string.IsNullOrEmpty(reason) ? "Disconnected. Check the address and UDP port, then try again." : reason;
        }

        void TransportFailed()
        {
            status = usingRelay ? "Connection to Relay lost. Create or join a new match."
                : "The transport failed. Check the UDP port and try again.";
            match.Wait();
            CopyHostState();
        }

        void Leave()
        {
            if (!practice) network.Shutdown();
            practice = false;
            skins[0] = localSkin;
            skins[1] = 0;
            match.Wait();
            CopyHostState();
            inviteCode = "";
            joinCode = "";
            status = "Left the session.";
        }

        void Update()
        {
            if (network.IsListening && !hosting && !network.IsConnectedClient && Time.unscaledTime - joinStarted > 12)
            {
                Leave();
                status = usingRelay ? "Connection timed out. Ask for a new invite and try again."
                    : "Connection timed out. Check the host address and UDP port.";
            }

            MenuInput();
            ReadControls();
            DrawFighters();
        }

        float yaw, pitch;
        int aimRound = -1;
        bool freePointer, wasInRing;
        int LocalIndex => hosting ? 0 : 1;
        bool InRing => phase != RingMatch.Stage.Waiting && phase != RingMatch.Stage.MatchOver;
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
                freePointer = true;
                localMove = Vector2.zero;
                SetPointer(false);
            }
        }

        void ReadControls()
        {
            var keyboard = Keyboard.current;
            var mouse = Mouse.current;
            localMove = Vector2.zero;
            localGuard = false;
            if (!InRing)
            {
                if (wasInRing) SetPointer(false);
                wasInRing = freePointer = false;
                aimRound = -1;
                return;
            }
            if (aimRound != round)
            {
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
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
            {
                freePointer = !freePointer;
                SetPointer(!freePointer);
                return;
            }
            if (!freePointer && Cursor.lockState != CursorLockMode.Locked && Application.isFocused)
            {
                freePointer=true;
                SetPointer(false);
            }
            if (freePointer || !Application.isFocused || (!practice && !network.IsConnectedClient))
                return;

            if (mouse != null && phase != RingMatch.Stage.RoundOver)
            {
                Vector2 delta = Vector2.ClampMagnitude(mouse.delta.ReadValue(), 380);
                yaw += delta.x * .115f;
                pitch = Mathf.Clamp(pitch - delta.y * .105f, -61, 87);
            }
            if (keyboard != null)
                yaw += ((keyboard.rightArrowKey.isPressed ? 1 : 0) - (keyboard.leftArrowKey.isPressed ? 1 : 0)) * 142f * Time.unscaledDeltaTime;
            yaw = Mathf.DeltaAngle(0, yaw);
            if (phase != RingMatch.Stage.Fighting)
                return;
            if (keyboard != null)
            {
                localGuard = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
                float x = (keyboard.dKey.isPressed ? 1 : 0) - (keyboard.aKey.isPressed ? 1 : 0);
                float y = (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed ? 1 : 0)
                    - (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed ? 1 : 0);
                localMove = Vector2.ClampMagnitude(new Vector2(x, y), 1);
            }
            if (keyboard != null && keyboard.qKey.wasPressedThisFrame)
                SendAction(RingMatch.Move.Release);
            else if ((keyboard != null && keyboard.eKey.wasPressedThisFrame) || (mouse != null && mouse.rightButton.wasPressedThisFrame))
                SendAction(RingMatch.Move.Grip);
            else if ((keyboard != null && (keyboard.fKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame))
                || (mouse != null && mouse.leftButton.wasPressedThisFrame))
                SendAction(RingMatch.Move.Punch);

            if (!hosting && network.IsConnectedClient && (localGuard != lastSentGuard || (localMove - lastSentMove).sqrMagnitude > .001f))
                SendInput();
        }

        static void SetLook(RingMatch.Fighter fighter, float heading, float elevation)
        {
            fighter.Facing = Quaternion.Euler(0, heading, 0) * Vector3.forward;
            fighter.Pitch = elevation;
        }

        bool practice;
        float botDelay;
        void StartPractice()
        {
            if (relayBusy || network.IsListening || network.ShutdownInProgress) return;
            practice = hosting = true;
            usingRelay = false;
            guest = reserved = NoClient;
            status = "";
            match.TargetWins = 3;
            skins[0] = localSkin;
            skins[1] = 0;
            match.Begin();
            CopyHostState();
        }

        void Spar()
        {
            if (match.Phase == RingMatch.Stage.MatchOver)
            {
                match.Queue(1, RingMatch.Move.Rematch);
                return;
            }
            if (match.Phase != RingMatch.Stage.Fighting)
            {
                botDelay = 1.35f;
                return;
            }
            var bot = match.Players[1];
            var delta = Vector3.ProjectOnPlane(match.Players[0].Position-bot.Position, Vector3.up);
            if (delta.sqrMagnitude > .01f)
                bot.Facing = Vector3.RotateTowards(bot.Facing, delta.normalized, RingMatch.Step*4.5f, 0);
            float clock=Time.fixedTime;
            float strafe=Mathf.Sin(clock*2.4f+match.Round)*.65f;
            float forward=delta.magnitude>1.48f ? .72f : delta.magnitude<1.08f ? -.31f : 0;
            var centre=Vector3.ProjectOnPlane(-bot.Position,Vector3.up);
            if(Mathf.Max(Mathf.Abs(bot.Position.x),Mathf.Abs(bot.Position.z))>RingMatch.Edge-.8f)
            {
                bot.Input=new Vector2(Vector3.Dot(centre.normalized,Vector3.Cross(Vector3.up,bot.Facing)),Vector3.Dot(centre.normalized,bot.Facing));
                bot.GuardHeld=false;
                if(bot.Teeter>0 && bot.Grip==0) match.Queue(1,RingMatch.Move.Grip);
                return;
            }
            bot.Input=new Vector2(strafe,forward);
            if(bot.Grip!=0) match.Queue(1,RingMatch.Move.Release);
            var other=match.Players[0];
            bot.GuardHeld=other.Swing>RingMatch.SwingLength*.68f && other.Swing<RingMatch.SwingLength*.87f && bot.Energy>RingMatch.MaxEnergy*.28f && Mathf.Sin(clock*3.3f)>.05f;
            botDelay -= RingMatch.Step;
            if (!bot.GuardHeld && botDelay <= 0 && bot.Energy>=RingMatch.Cost && RingMatch.InReach(bot,other))
            {
                match.Queue(1,RingMatch.Move.Punch);
                botDelay = 1.05f+.28f*Mathf.Cos(clock*3);
            }
        }

        void FixedUpdate()
        {
            if (!practice && (!network.IsListening || network.ShutdownInProgress))
                return;
            if (hosting)
            {
                match.Players[0].Input = localMove;
                match.Players[0].GuardHeld = localGuard;
                if (aimRound == match.Round && InRing)
                    SetLook(match.Players[0], yaw, pitch);
                if (practice) Spar();
                else if (Time.unscaledTime - lastRemoteInput > .45f)
                {
                    match.Players[1].Input = Vector2.zero;
                    match.Players[1].GuardHeld = false;
                }
                match.Tick();
                CopyHostState();
                if (guest != NoClient)
                    SendState();
            }
            else if (network.IsConnectedClient)
                SendInput();
        }

        void CycleSkin()
        {
            localSkin = (localSkin + 1) % SkinNames.Length;
            PlayerPrefs.SetInt(SkinPrefKey, localSkin);
            PlayerPrefs.Save();
            if (hosting || !network.IsListening)
                skins[0] = localSkin;
            else
                skins[1] = localSkin;
            lastSentSkin = -1;
            if (!hosting && network.IsConnectedClient)
                SendInput();
        }

        void SendInput()
        {
            lastSentMove = localMove;
            lastSentGuard = localGuard;
            lastSentSkin = localSkin;
            using var writer = new FastBufferWriter(28, Allocator.Temp);
            writer.WriteValueSafe(round);
            writer.WriteValueSafe(localMove);
            writer.WriteValueSafe(yaw);
            writer.WriteValueSafe(pitch);
            writer.WriteValueSafe(localGuard ? 1 : 0);
            writer.WriteValueSafe(localSkin);
            network.CustomMessagingManager.SendNamedMessage(InputMessage, NetworkManager.ServerClientId, writer, NetworkDelivery.UnreliableSequenced);
        }

        void ReadInput(ulong sender, FastBufferReader reader)
        {
            if (sender != guest || reader.Length - reader.Position != 28)
                return;
            reader.ReadValueSafe(out int epoch);
            reader.ReadValueSafe(out Vector2 direction);
            reader.ReadValueSafe(out float heading);
            reader.ReadValueSafe(out float elevation);
            reader.ReadValueSafe(out int guard);
            reader.ReadValueSafe(out int remoteSkin);
            if (!float.IsFinite(heading) || !float.IsFinite(elevation) || Mathf.Abs(heading) > 180 || Mathf.Abs(elevation) > 88)
                return;
            if (epoch != match.Round || !float.IsFinite(direction.x) || !float.IsFinite(direction.y)
                || Mathf.Abs(direction.x) > 1 || Mathf.Abs(direction.y) > 1)
                return;
            if (remoteSkin >= 0 && remoteSkin < SkinNames.Length)
                skins[1] = remoteSkin;
            if (match.Phase == RingMatch.Stage.Ready || match.Phase == RingMatch.Stage.Fighting)
                SetLook(match.Players[1], heading, elevation);
            match.Players[1].GuardHeld = guard == 1;
            match.Players[1].Input = Vector2.ClampMagnitude(direction, 1);
            lastRemoteInput = Time.unscaledTime;
        }

        void SendAction(RingMatch.Move move)
        {
            if (hosting)
            {
                match.Queue(0, move);
                CopyHostState();
                return;
            }
            if (!network.IsConnectedClient)
                return;
            using var writer = new FastBufferWriter(12, Allocator.Temp);
            writer.WriteValueSafe(round);
            writer.WriteValueSafe((int)move);
            writer.WriteValueSafe(yaw);
            network.CustomMessagingManager.SendNamedMessage(ActionMessage, NetworkManager.ServerClientId, writer, NetworkDelivery.ReliableSequenced);
        }

        void ReadAction(ulong sender, FastBufferReader reader)
        {
            if (sender != guest || reader.Length - reader.Position != 12)
                return;
            reader.ReadValueSafe(out int epoch);
            reader.ReadValueSafe(out int action);
            reader.ReadValueSafe(out float heading);
            if (!float.IsFinite(heading) || Mathf.Abs(heading) > 180) return;
            if (epoch == match.Round && action >= (int)RingMatch.Move.Punch && action <= (int)RingMatch.Move.Rematch)
            {
                if (match.Phase == RingMatch.Stage.Fighting) SetLook(match.Players[1], heading, match.Players[1].Pitch);
                match.Queue(1, (RingMatch.Move)action);
            }
        }

        // Five round fields, then two players (five vectors and twelve scalars).
        const int StateBytes = 20 + 2 * 108;

        void SendState()
        {
            using var writer = new FastBufferWriter(StateBytes, Allocator.Temp);
            writer.WriteValueSafe(round);
            writer.WriteValueSafe((int)phase);
            writer.WriteValueSafe(winner);
            writer.WriteValueSafe(timer);
            writer.WriteValueSafe(targetWins);
            for (int i = 0; i < 2; i++)
            {
                var p = view[i];
                writer.WriteValueSafe(p.Position);
                writer.WriteValueSafe(p.Facing);
                writer.WriteValueSafe(p.Stride);
                writer.WriteValueSafe(p.Pitch);
                writer.WriteValueSafe(p.Velocity);
                writer.WriteValueSafe(p.Swing);
                writer.WriteValueSafe(p.StrikeDir);
                writer.WriteValueSafe(p.Energy);
                writer.WriteValueSafe(p.Teeter);
                writer.WriteValueSafe(p.Recover);
                writer.WriteValueSafe(p.Guard?1:0);
                writer.WriteValueSafe(p.HP);
                writer.WriteValueSafe(p.Grip);
                writer.WriteValueSafe(p.Anchor);
                writer.WriteValueSafe(score[i]);
                writer.WriteValueSafe(rematch[i] ? 1 : 0);
                writer.WriteValueSafe(skins[i]);
            }
            network.CustomMessagingManager.SendNamedMessage(StateMessage, guest, writer, NetworkDelivery.UnreliableSequenced);
        }

        void ReadState(ulong sender, FastBufferReader reader)
        {
            if (sender != NetworkManager.ServerClientId || reader.Length - reader.Position != StateBytes)
                return;
            int prevRound = round;
            reader.ReadValueSafe(out round);
            bool resetPos = round != prevRound;
            reader.ReadValueSafe(out int stage);
            phase = (RingMatch.Stage)stage;
            reader.ReadValueSafe(out winner);
            reader.ReadValueSafe(out timer);
            reader.ReadValueSafe(out targetWins);
            for (int i = 0; i < 2; i++)
            {
                var p = view[i];
                reader.ReadValueSafe(out p.Position);
                prevPos[i] = resetPos ? p.Position : currPos[i];
                currPos[i] = p.Position;
                reader.ReadValueSafe(out p.Facing);
                reader.ReadValueSafe(out p.Stride);
                reader.ReadValueSafe(out p.Pitch);
                reader.ReadValueSafe(out p.Velocity);
                reader.ReadValueSafe(out p.Swing);
                reader.ReadValueSafe(out p.StrikeDir);
                reader.ReadValueSafe(out p.Energy);
                reader.ReadValueSafe(out p.Teeter);
                reader.ReadValueSafe(out p.Recover);
                reader.ReadValueSafe(out int guarding);
                p.Guard=guarding==1;
                reader.ReadValueSafe(out p.HP);
                reader.ReadValueSafe(out p.Grip);
                reader.ReadValueSafe(out p.Anchor);
                reader.ReadValueSafe(out score[i]);
                reader.ReadValueSafe(out int ready);
                rematch[i] = ready != 0;
                reader.ReadValueSafe(out int remoteSkin);
                if (remoteSkin >= 0 && remoteSkin < SkinNames.Length)
                    skins[i] = remoteSkin;
            }
            lastStateTime = Time.unscaledTime;
        }

        void CopyHostState()
        {
            bool resetPos = round != match.Round || phase != match.Phase && match.Phase == RingMatch.Stage.Waiting;
            phase = match.Phase;
            round = match.Round;
            winner = match.Winner;
            timer = match.Timer;
            targetWins = match.TargetWins;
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
                to.StrikeDir=from.StrikeDir;
                to.Energy=from.Energy;
                to.Teeter=from.Teeter;
                to.Recover=from.Recover;
                to.Guard=from.Guard;
                to.HP = from.HP;
                to.Grip = from.Grip;
                to.Anchor = from.Anchor;
                to.Swing = from.Swing;
                score[i] = match.Score[i];
                rematch[i] = match.Rematch[i];
            }
            lastFixedTime = Time.fixedTime;
            lastStateTime = Time.unscaledTime;
        }
    }
}
