using System;
using System.Linq;
using System.Threading.Tasks;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;

namespace OneArmOpen
{
    public sealed partial class RingGame
    {
        const string RelayConnectionType = "dtls";
        bool relayBusy, usingRelay, showLocal, configuringHost;
        string joinCode = "";
        string inviteCode = "";
        int selectedWins = RingMatch.Wins;
        int targetWins = RingMatch.Wins;

        async void StartRelay(bool host)
        {
            if (relayBusy || network.IsListening || network.ShutdownInProgress)
                return;
            string code = joinCode.Trim().ToUpperInvariant();
            if (!host && (code.Length is 0 or > 12 || !code.All(c => c >= 'A' && c <= 'Z' || c >= '0' && c <= '9')))
            {
                joinCode = "";
                status = "Enter the invite code from your friend.";
                return;
            }
            if (string.IsNullOrEmpty(Application.cloudProjectId))
            {
                status = "Online play is not configured in this build.";
                return;
            }

            relayBusy = true;
            status = host ? "Creating your invite…" : "Finding your friend's match…";
            try
            {
                await SignInForRelay();
                if (!this)
                    return;

                if (host)
                {
                    var allocation = await RelayService.Instance.CreateAllocationAsync(1);
                    if (!this)
                        return;
                    string newCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);
                    if (!this)
                        return;
                    transport.SetRelayServerData(AllocationUtils.ToRelayServerData(allocation, RelayConnectionType));
                    inviteCode = newCode;
                    relayRegion = allocation.Region;
                }
                else
                {
                    var allocation = await RelayService.Instance.JoinAllocationAsync(code);
                    if (!this)
                        return;
                    relayRegion = allocation.Region;
                    transport.SetRelayServerData(AllocationUtils.ToRelayServerData(allocation, RelayConnectionType));
                }

                transport.UseWebSockets = false;
                usingRelay = true;
                match.TargetWins = host ? selectedWins : RingMatch.Wins;
                if (StartPreparedSession(host, host ? "Waiting for your friend…" : "Joining the match…",
                    "Could not start the Relay connection. Try again."))
                {
                    configuringHost = false;
                    return;
                }
                inviteCode = "";
                usingRelay = false;
            }
            catch (RelayServiceException error)
            {
                if (!this)
                    return;
                status = error.Reason switch
                {
                    RelayExceptionReason.JoinCodeNotFound or RelayExceptionReason.AllocationNotFound or RelayExceptionReason.InvalidRequest
                        => "Invite expired or not found. Ask for a new code.",
                    RelayExceptionReason.InactiveProject or RelayExceptionReason.Forbidden
                        => "Relay is unavailable for this Unity project.",
                    _ => "Relay could not connect. Check your internet and retry."
                };
                // The button must read the new code from the clipboard, and not try the dead one again.
                if (!host && error.Reason is not (RelayExceptionReason.NetworkError or RelayExceptionReason.RequestTimeOut)) joinCode = "";
                Debug.LogWarning($"[OneArmOpen] Relay request failed ({error.Reason}).");
            }
            catch (Exception error)
            {
                if (this)
                {
                    status = "Online service unavailable. Check your internet and retry.";
                    Debug.LogWarning($"[OneArmOpen] Online setup failed ({error.GetType().Name}).");
                }
            }
            finally
            {
                relayBusy = false;
            }
        }

        static async Task SignInForRelay()
        {
            if (UnityServices.State != ServicesInitializationState.Initialized)
                await UnityServices.InitializeAsync();
            if (!AuthenticationService.Instance.IsSignedIn)
                await AuthenticationService.Instance.SignInAnonymouslyAsync();
        }

        void StartHostedRound()
        {
            if (hosting && network.IsListening && guest != NoClient && match.Phase == RingMatch.Stage.Waiting)
            {
                match.Begin();
                CopyHostState();
            }
        }
    }
}
