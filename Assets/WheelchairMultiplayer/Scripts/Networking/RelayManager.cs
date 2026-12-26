using System.Threading.Tasks;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using Unity.Services.Authentication;
using Unity.Services.Core;
using Unity.Services.Relay;
using Unity.Services.Relay.Models;
using UnityEngine;

public static class RelayManager
{
    public static bool GameStarted { get; private set; }
    public static string CurrentJoinCode { get; private set; }

    static bool _initialized;

    static async Task EnsureInitialized()
    {
        if (_initialized) return;
        await UnityServices.InitializeAsync();
        if (!AuthenticationService.Instance.IsSignedIn)
            await AuthenticationService.Instance.SignInAnonymouslyAsync();
        _initialized = true;
    }

    public static async Task<string> StartHostWithRelay(int maxPlayers = 4)
    {
        await EnsureInitialized();

        GameStarted = false;
        CurrentJoinCode = null;

        NetworkManager.Singleton.NetworkConfig.ConnectionApproval = true;
        NetworkManager.Singleton.ConnectionApprovalCallback -= OnConnectionApproval;
        NetworkManager.Singleton.ConnectionApprovalCallback += OnConnectionApproval;

        Allocation allocation = await RelayService.Instance.CreateAllocationAsync(maxPlayers - 1);
        string joinCode = await RelayService.Instance.GetJoinCodeAsync(allocation.AllocationId);

        CurrentJoinCode = joinCode;

        var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
        transport.SetRelayServerData(
            allocation.RelayServer.IpV4,
            (ushort)allocation.RelayServer.Port,
            allocation.AllocationIdBytes,
            allocation.Key,
            allocation.ConnectionData
        );

        NetworkManager.Singleton.StartHost();
        return joinCode;
    }

    public static async Task StartClientWithRelay(string joinCode)
    {
        await EnsureInitialized();

        JoinAllocation joinAllocation = await RelayService.Instance.JoinAllocationAsync(joinCode);

        var transport = NetworkManager.Singleton.GetComponent<UnityTransport>();
        transport.SetRelayServerData(
            joinAllocation.RelayServer.IpV4,
            (ushort)joinAllocation.RelayServer.Port,
            joinAllocation.AllocationIdBytes,
            joinAllocation.Key,
            joinAllocation.ConnectionData,
            joinAllocation.HostConnectionData
        );

        NetworkManager.Singleton.StartClient();
    }

    static void OnConnectionApproval(NetworkManager.ConnectionApprovalRequest request,
                                     NetworkManager.ConnectionApprovalResponse response)
    {
        if (GameStarted)
        {
            response.Approved = false;
            response.Reason = "Игра уже началась";
            Debug.Log($"Отклонён клиент {request.ClientNetworkId}: игра началась");
            return;
        }
        response.Approved = true;
    }

    public static void LockJoins() => GameStarted = true;

    public static void Reset()
    {
        GameStarted = false;
        CurrentJoinCode = null;
    }
}