using Fusion;
using Fusion.Sockets;
using UnityEngine;
using System.Collections.Generic;

public class PlayerSpawner : MonoBehaviour, INetworkRunnerCallbacks {
    [SerializeField] private NetworkPrefabRef playerPrefab;
    [SerializeField] private Transform spawnAnchor;
    [SerializeField] private float spawnRadius = 2f;

    private readonly Dictionary<PlayerRef, NetworkObject> _spawned = new();
    private NetworkRunner _runner;
    private Coroutine _registerRoutine;

    void OnEnable() {
        TryRegister();
        if (_registerRoutine == null)
            _registerRoutine = StartCoroutine(RegisterWhenRunnerAvailable());
    }

    void OnDisable() {
        if (_runner != null) {
            _runner.RemoveCallbacks(this);
            _runner = null;
        }
        if (_registerRoutine != null) {
            StopCoroutine(_registerRoutine);
            _registerRoutine = null;
        }
    }

    private void TryRegister() {
        if (_runner != null) return;
        _runner = FindObjectOfType<NetworkRunner>();
        if (_runner != null) {
            _runner.AddCallbacks(this);
            SpawnExistingPlayers();
        }
    }

    private System.Collections.IEnumerator RegisterWhenRunnerAvailable() {
        while (_runner == null) {
            _runner = FindObjectOfType<NetworkRunner>();
            if (_runner != null) {
                _runner.AddCallbacks(this);
                SpawnExistingPlayers();
                _registerRoutine = null;
                yield break;
            }
            yield return null;
        }
    }

    public void OnPlayerJoined(NetworkRunner runner, PlayerRef player) {
        // Ensure we stay registered if the runner appeared after OnEnable
        if (_runner == null) {
            _runner = runner;
            _runner.AddCallbacks(this);
            SpawnExistingPlayers();
        }

        // Only the Host or Server (or Single) should spawn players
        if (runner.GameMode != GameMode.Host && runner.GameMode != GameMode.Server && runner.GameMode != GameMode.Single)
            return;

        if (playerPrefab.IsValid == false) {
            Debug.LogError("PlayerSpawner: playerPrefab is not assigned.", this);
            return;
        }

        SpawnPlayer(runner, player);
    }


    public void OnPlayerLeft(NetworkRunner runner, PlayerRef player) {
        if (_spawned.TryGetValue(player, out var no) && no)
            runner.Despawn(no);
        _spawned.Remove(player);
    }

    private void SpawnExistingPlayers() {
        if (_runner == null) return;
        foreach (var player in _runner.ActivePlayers) {
            if (_spawned.ContainsKey(player)) continue;
            if (_runner.GameMode == GameMode.Host || _runner.GameMode == GameMode.Server || _runner.GameMode == GameMode.Single) {
                SpawnPlayer(_runner, player);
            }
        }
    }

    private void SpawnPlayer(NetworkRunner runner, PlayerRef player) {
        Vector3 pos = spawnAnchor
            ? spawnAnchor.position + (Vector3)(Random.insideUnitCircle * spawnRadius)
            : new Vector3(player.RawEncoded * 2f, 1.5f, 0f);

        var obj = runner.Spawn(playerPrefab, pos, Quaternion.identity, player);
        runner.SetPlayerObject(player, obj);
        _spawned[player] = obj;

        Debug.Log($"[Spawner] Spawned player {player} at {pos}");
    }

    // Unused callbacks
    public void OnInput(NetworkRunner r, NetworkInput input) {}
    public void OnInputMissing(NetworkRunner r, PlayerRef player, NetworkInput input) {}
    public void OnConnectedToServer(NetworkRunner r) {}
    public void OnDisconnectedFromServer(NetworkRunner r, NetDisconnectReason reason) {}
    public void OnConnectRequest(NetworkRunner r, NetworkRunnerCallbackArgs.ConnectRequest req, byte[] token) {}
    public void OnConnectFailed(NetworkRunner r, NetAddress remote, NetConnectFailedReason reason) {}
    public void OnUserSimulationMessage(NetworkRunner r, SimulationMessagePtr msg) {}
    public void OnShutdown(NetworkRunner r, ShutdownReason reason) {}
    public void OnSessionListUpdated(NetworkRunner r, List<SessionInfo> list) {}
    public void OnCustomAuthenticationResponse(NetworkRunner r, Dictionary<string, object> data) {}
    public void OnHostMigration(NetworkRunner r, HostMigrationToken token) {}
    public void OnReliableDataProgress(NetworkRunner r, PlayerRef player, ReliableKey key, float progress) {}
    public void OnReliableDataReceived(NetworkRunner r, PlayerRef player, ReliableKey key, System.ArraySegment<byte> data) {}
    public void OnObjectEnterAOI(NetworkRunner r, NetworkObject obj, PlayerRef player) {}
    public void OnObjectExitAOI(NetworkRunner r, NetworkObject obj, PlayerRef player) {}
    public void OnSceneLoadDone(NetworkRunner r) {}
    public void OnSceneLoadStart(NetworkRunner r) {}
}
