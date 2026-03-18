using Unity.Netcode;
using UnityEngine;

public class GameStartManager : NetworkBehaviour
{
    public static GameStartManager Instance;

    private void Awake()
    {
        Instance = this;
    }

    [Rpc(SendTo.Server, RequireOwnership = false)]
    public void StartGameServerRpc()
    {
        StartGameClientRpc();
    }

    [Rpc(SendTo.ClientsAndHost)]
    private void StartGameClientRpc()
    {
        FindFirstObjectByType<RoomUI>()?.OnGameStarted();
    }
}