using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace OneArmOpen
{
    // Messages, the guest's look-ahead for its own fighter, and smooth playback of host updates.
    public sealed partial class RingGame
    {
        const int InputHeader=29, ActionBytes=17, MaxPending=8, Memory=128;
        struct PlayerInput { internal Vector2 Move; internal float Yaw,Pitch; internal bool Guard,Sprint; }
        struct PendingAction { internal int Id,Epoch,Step; internal RingMatch.Move Move; internal float Yaw,Pitch; }

        // Guest: inputs already sent, kept so they can be replayed on top of host state.
        readonly PlayerInput[] sentInput=new PlayerInput[Memory];
        readonly double[] sentAt=new double[Memory];
        readonly List<PendingAction> pending=new List<PendingAction>(MaxPending);
        readonly RingMatch future=new RingMatch();
        int inputSequence, stateTick, inputAck;
        float inputLead;
        int inputShift, aheadTicks;
        bool haveShift, foreseeing;
        Vector3 ownError, handover;

        // Host: newest guest input used by the simulation.
        int hostTick, guestInput;
        double guestInputAt;

        sealed class Snapshot
        {
            internal double Time;
            internal bool Live;
            internal readonly Vector3[] Position=new Vector3[2], Velocity=new Vector3[2];
            internal readonly Vector3[][] Point={ new Vector3[RingBody.N], new Vector3[RingBody.N] };
        }
        const int History=32;
        readonly Snapshot[] snapshots=new Snapshot[History];
        int snapshotCount, snapshotHead;
        readonly Vector3[] played=new Vector3[2];
        // Body shape on screen. The host copies its simulation, the guest plays back updates.
        readonly Vector3[][] seen={ new Vector3[RingBody.N], new Vector3[RingBody.N] };
        readonly PlaybackClock line=new PlaybackClock();
        float jitterMs => line.Jitter;

        void ResetSync()
        {
            pending.Clear();
            inputSequence=stateTick=inputAck=aheadTicks=actionSequence=0;
            haveShift=foreseeing=false;
            // Nothing of the last opponent's start may count for the next one.
            startedRound=-1;
            holdSince=-1;
            guestReady=false;
            ownError=handover=Vector3.zero;
            ForgetGuest();
            ForgetPlayback();
            line.Forget();
            ResetMeters();
        }
        void ForgetGuest() { guestInput=lastGuestAction=lastArrival=0; guestInputAt=0; guestPing=0; }
        void ForgetPlayback() { snapshotCount=snapshotHead=0; }

        // ---- Guest to host ----

        // Sent every step. Unconfirmed actions ride along until the host has seen them,
        // so one lost packet costs a step instead of a resend.
        void SendInput(bool early)
        {
            int id=inputSequence+1;
            if(!early)
            {
                inputSequence=id;
                sentInput[id%Memory]=new PlayerInput { Move=localMove, Yaw=yaw, Pitch=pitch, Guard=localGuard, Sprint=localSprint };
            }
            if(lastStamped!=id) { lastStamped=id; sentAt[id%Memory]=Time.realtimeSinceStartupAsDouble; }
            lastSentMove=localMove;
            lastSentGuard=localGuard;
            lastSentSprint=localSprint;
            lastSentRecover=localRecover;
            int size=InputHeader+pending.Count*ActionBytes;
            using var writer=new FastBufferWriter(size,Allocator.Temp);
            writer.WriteValueSafe(id);
            writer.WriteValueSafe(round);
            writer.WriteValueSafe(localMove);
            writer.WriteValueSafe(yaw);
            writer.WriteValueSafe(pitch);
            PutByte(writer,(localGuard?1:0)|(localRecover?2:0)|(Settled?4:0)|(localSprint?8:0));
            PutByte(writer,localSkin);
            writer.WriteValueSafe((ushort)Mathf.Clamp(pingMs,0,9999));
            PutByte(writer,pending.Count);
            foreach(var a in pending)
            {
                writer.WriteValueSafe(a.Id);
                writer.WriteValueSafe(a.Epoch);
                PutByte(writer,(int)a.Move);
                writer.WriteValueSafe(a.Yaw);
                writer.WriteValueSafe(a.Pitch);
            }
            bytesOut+=size+PacketOverhead;
            network.CustomMessagingManager.SendNamedMessage(InputMessage,NetworkManager.ServerClientId,writer,NetworkDelivery.UnreliableSequenced);
        }
        int lastStamped;

        void SendAction(RingMatch.Move move)
        {
            Preview(move);
            if(hosting)
            {
                if(phase==RingMatch.Stage.Fighting) SetLook(match.Players[0],yaw,pitch);
                match.Queue(0,move);
                CopyHostState();
                return;
            }
            if(!network.IsConnectedClient) return;
            if(pending.Count==MaxPending) pending.RemoveAt(0);
            pending.Add(new PendingAction { Id=++actionSequence, Epoch=round, Step=inputSequence+1, Move=move, Yaw=yaw, Pitch=pitch });
            SendInput(true);
        }

        static bool ValidLook(float heading,float elevation) => float.IsFinite(heading) && float.IsFinite(elevation)
            && Mathf.Abs(heading)<=180 && Mathf.Abs(elevation)<=88;

        void ReadInput(ulong sender,FastBufferReader reader)
        {
            int size=reader.Length-reader.Position;
            if(sender!=guest || size<InputHeader || size>InputHeader+MaxPending*ActionBytes) return;
            reader.ReadValueSafe(out int id);
            reader.ReadValueSafe(out int epoch);
            reader.ReadValueSafe(out Vector2 direction);
            reader.ReadValueSafe(out float heading);
            reader.ReadValueSafe(out float elevation);
            int buttons=TakeByte(reader), remoteSkin=TakeByte(reader);
            reader.ReadValueSafe(out ushort ping);
            int actions=TakeByte(reader);
            if(size!=InputHeader+actions*ActionBytes || !ValidLook(heading,elevation)
                || !float.IsFinite(direction.x) || !float.IsFinite(direction.y)
                || Mathf.Abs(direction.x)>1 || Mathf.Abs(direction.y)>1) return;
            bytesIn+=size+PacketOverhead;
            CountArrival(id);
            if(id>guestInput)
            {
                guestInput=id;
                guestInputAt=Time.realtimeSinceStartupAsDouble;
            }
            guestPing=ping;
            for(int i=0;i<actions;i++) ReadAction(reader);
            if(remoteSkin<SkinNames.Length) skins[1]=remoteSkin;
            if(epoch!=match.Round) return;
            // The guest's computer has drawn the ring and is ready to begin.
            if((buttons&4)!=0 && match.Phase==RingMatch.Stage.Ready) guestReady=true;
            var p=match.Players[1];
            if(match.Phase==RingMatch.Stage.Ready || match.Phase==RingMatch.Stage.Fighting) SetLook(p,heading,elevation);
            p.GuardHeld=(buttons&1)!=0;
            p.RecoverHeld=(buttons&2)!=0;
            p.SprintHeld=(buttons&8)!=0;
            p.Input=Vector2.ClampMagnitude(direction,1);
            lastRemoteInput=Time.unscaledTime;
        }

        // Every action arrives several times. Its number makes sure it counts once.
        void ReadAction(FastBufferReader reader)
        {
            reader.ReadValueSafe(out int id);
            reader.ReadValueSafe(out int epoch);
            int action=TakeByte(reader);
            reader.ReadValueSafe(out float heading);
            reader.ReadValueSafe(out float elevation);
            if(id<=lastGuestAction || !ValidLook(heading,elevation)) return;
            lastGuestAction=id;
            if(epoch!=match.Round || action<(int)RingMatch.Move.Punch || action>(int)RingMatch.Move.Keep) return;
            // The aim travels with the action, so a late copy still goes where it was clicked.
            match.QueueAimed(1,(RingMatch.Move)action,new Vector2(heading,elevation),id);
        }

        // ---- Host to guest ----

        void SendState()
        {
            using var writer=new FastBufferWriter(StateBytes,Allocator.Temp);
            double held=guestInput>0?(Time.realtimeSinceStartupAsDouble-guestInputAt)*1000:0;
            writer.WriteValueSafe(hostTick);
            writer.WriteValueSafe(guestInput);
            writer.WriteValueSafe((ushort)Math.Min(held,60000));
            writer.WriteValueSafe(lastGuestAction);
            writer.WriteValueSafe(round);
            PutByte(writer,(int)phase);
            PutByte(writer,winner+1);
            Put(writer,timer,Degrees);
            PutByte(writer,targetWins);
            PutByte(writer,(int)arena);
            PutByte(writer,draft?1:0);
            writer.WriteValueSafe(clockSeconds);
            PutByte(writer,score[0]);
            PutByte(writer,score[1]);
            PutByte(writer,(rematch[0]?1:0)|(rematch[1]?2:0));
            PutByte(writer,skins[0]);
            PutByte(writer,skins[1]);
            WriteFighter(writer,view[0]);
            WriteFighter(writer,view[1]);
            bytesOut+=StateBytes+PacketOverhead;
            network.CustomMessagingManager.SendNamedMessage(StateMessage,guest,writer,NetworkDelivery.UnreliableSequenced);
        }

        void ReadState(ulong sender,FastBufferReader reader)
        {
            if(sender!=NetworkManager.ServerClientId || reader.Length-reader.Position!=StateBytes) return;
            int oldRound=round;
            reader.ReadValueSafe(out stateTick);
            reader.ReadValueSafe(out inputAck);
            reader.ReadValueSafe(out ushort held);
            reader.ReadValueSafe(out int actionAck);
            reader.ReadValueSafe(out round);
            phase=(RingMatch.Stage)TakeByte(reader);
            winner=TakeByte(reader)-1;
            timer=Take(reader,Degrees);
            StartOnTime();
            targetWins=TakeByte(reader);
            arena=(Arena)TakeByte(reader);
            draft=TakeByte(reader)!=0;
            reader.ReadValueSafe(out clockSeconds);
            score[0]=TakeByte(reader);
            score[1]=TakeByte(reader);
            int ready=TakeByte(reader);
            for(int i=0;i<2;i++)
            {
                rematch[i]=(ready&(1<<i))!=0;
                int skin=TakeByte(reader);
                if(skin<SkinNames.Length) skins[i]=skin;
            }
            ReadFighter(reader,view[0]);
            ReadFighter(reader,view[1]);
            lastStateTime=Time.unscaledTime;
            bytesIn+=StateBytes+PacketOverhead;
            CountArrival(stateTick);
            while(pending.Count>0 && pending[0].Id<=actionAck) pending.RemoveAt(0);
            if(round!=oldRound) ForgetPlayback();
            Remember();
            if(inputAck<=0 || inputAck>inputSequence+1) return;
            CountPing((Time.realtimeSinceStartupAsDouble-sentAt[inputAck%Memory])*1000-held);
            // How many inputs lie between a host step and the input it used. Averaged, because
            // jitter shifts single packets while the true distance hardly moves.
            float shift=inputAck-stateTick;
            if(!haveShift || Mathf.Abs(shift-inputLead)>12)
            {
                haveShift=true;
                inputLead=shift;
                inputShift=Mathf.RoundToInt(shift);
            }
            else inputLead=Mathf.Lerp(inputLead,shift,.06f);
            if(Mathf.Abs(inputLead-inputShift)>.8f) inputShift=Mathf.RoundToInt(inputLead);
        }

        // ---- Look-ahead for the guest's own fighter ----

        const int MaxAhead=25;
        // No legal move shifts a fighter further than this between two updates.
        const float LongestSlide=3.5f;
        void Foresee()
        {
            var me=view[1];
            aheadTicks=haveShift?Mathf.Clamp(inputSequence-(stateTick+inputShift),0,MaxAhead):0;
            bool can=phase==RingMatch.Stage.Fighting && haveShift && me.FreeToMove && view[0].Grip!=1
                && Time.unscaledTime-lastStateTime<.4f;
            if(!can)
            {
                if(foreseeing) handover=shown[1]-played[1];
                foreseeing=false;
                return;
            }
            future.LoadMotion(arena,clockSeconds,view);
            int from=inputSequence-aheadTicks+1;
            for(int id=from;id<=inputSequence;id++)
            {
                var input=sentInput[(id+Memory)%Memory];
                // Actions the host has not confirmed yet. Confirmed ones are already in its state.
                future.Players[1].GuardHeld=input.Guard;
                foreach(var a in pending)
                    if(a.Epoch==round && a.Move!=RingMatch.Move.Recover && (a.Step==id || id==from && a.Step<from))
                        future.Players[1].Order(a.Move,new Vector2(a.Yaw,a.Pitch),a.Id);
                future.Foresee(1,input.Move,input.Yaw,input.Pitch,input.Guard,input.Sprint);
            }
            var p=future.Players[1];
            // Whatever the new host state changed is spread over the next few frames.
            if(foreseeing) ownError=currPos[1]+p.Velocity*RingMatch.Step-p.Position;
            else
            {
                ownError=shown[1]-p.Position;
                prevPos[1]=shown[1];
            }
            float gap=ownError.magnitude;
            if(gap>LongestSlide) { ownError=Vector3.zero; gap=0; }
            correction=Mathf.Max(correction,foreseeing?gap:0);
            // Bigger surprises, such as being hit, take a little longer to settle.
            ownError*=Mathf.Exp(-RingMatch.Step/Mathf.Lerp(.09f,.24f,gap/LongestSlide));
            if(foreseeing) prevPos[1]=currPos[1];
            currPos[1]=p.Position+ownError;
            lastFixedTime=Time.fixedTime;
            foreseeing=true;
        }

        // The local fighter as it will be once the host has caught up. For drawing and hints only.
        RingMatch.Fighter Mine => foreseeing && !hosting?future.Players[1]:view[LocalIndex];
        Vector3 OwnVelocity => Mine.Velocity;
        bool OwnGuard => Mine.Guard;

        // ---- Playback of host updates ----

        void Remember()
        {
            double now=Time.unscaledTimeAsDouble, time=stateTick*(double)RingMatch.Step;
            var snap=snapshots[snapshotHead]??=new Snapshot();
            snapshotHead=(snapshotHead+1)%History;
            snapshotCount=Mathf.Min(snapshotCount+1,History);
            snap.Time=time;
            snap.Live=phase==RingMatch.Stage.Fighting;
            for(int i=0;i<2;i++)
            {
                snap.Position[i]=view[i].Position;
                snap.Velocity[i]=view[i].HP>0?view[i].Velocity:Vector3.zero;
                Array.Copy(view[i].Body.Point,snap.Point[i],RingBody.N);
            }
            line.Hear(now,time,Time.frameCount);
        }

        void Play(float dt)
        {
            if(snapshotCount==0) return;
            double time=line.Advance(Time.unscaledTimeAsDouble,dt);
            Snapshot after=null, before=null;
            for(int k=1;k<=snapshotCount;k++)
            {
                var s=snapshots[(snapshotHead-k+History)%History];
                if(s.Time<=time) { before=s; break; }
                after=s;
            }
            before??=after;
            if(after==null || after==before)
            {
                // Nothing newer yet. Carry on for a moment at the last known speed.
                float lead=before.Live?Mathf.Clamp((float)(time-before.Time),0,.1f):0;
                for(int i=0;i<2;i++)
                {
                    played[i]=before.Position[i]+Vector3.ProjectOnPlane(before.Velocity[i],Vector3.up)*lead;
                    Array.Copy(before.Point[i],seen[i],RingBody.N);
                }
                return;
            }
            float t=Mathf.Clamp01((float)((time-before.Time)/(after.Time-before.Time)));
            for(int i=0;i<2;i++)
            {
                bool jump=(after.Position[i]-before.Position[i]).sqrMagnitude>2.3f;
                played[i]=jump?after.Position[i]:Vector3.Lerp(before.Position[i],after.Position[i],t);
                for(int k=0;k<RingBody.N;k++) seen[i][k]=Vector3.Lerp(before.Point[i][k],after.Point[i][k],t);
            }
        }

        // Where each fighter appears this frame. Runs without a camera, so headless tests can measure it.
        void PlaceFighters(bool lobby,bool fresh,float dt)
        {
            if(lobby)
            {
                for(int i=0;i<2;i++)
                {
                    var spot=new Vector3(i==0?-1f:1f,0,0);
                    shown[i]=fresh?spot:Vector3.Lerp(shown[i],spot,1-Mathf.Exp(-22*dt));
                }
                return;
            }
            float step=Mathf.Clamp01((Time.time-lastFixedTime)/RingMatch.Step);
            if(hosting)
            {
                for(int i=0;i<2;i++)
                {
                    shown[i]=Vector3.Lerp(prevPos[i],currPos[i],step);
                    Array.Copy(view[i].Body.Point,seen[i],RingBody.N);
                }
                return;
            }
            Play(dt);
            if(fresh) handover=Vector3.zero;
            handover*=Mathf.Exp(-dt/.16f);
            shown[0]=fresh?played[0]:Vector3.Lerp(shown[0],played[0],1-Mathf.Exp(-75*dt));
            shown[1]=foreseeing?Vector3.Lerp(prevPos[1],currPos[1],step):played[1]+handover;
        }
    }
}
