using Fusion;
using UnityEngine;
using UnityEngine.SceneManagement;

public class NetworkGameLauncher : MonoBehaviour {
    [Header("Runner Start Settings")]
    public GameMode gameMode = GameMode.Host; // change to Single for offline
    public string sessionName = "Room";

    private NetworkRunner _runner;

    private async void Start() {
        _runner = FindRunner();
        if (_runner == null) {
            var go = new GameObject("NetworkRunner");
            _runner = go.AddComponent<NetworkRunner>();
        }

        // Ensure there is a scene manager
        if (_runner.GetComponent<INetworkSceneManager>() == null) {
            _runner.gameObject.AddComponent<NetworkSceneManagerDefault>();
        }

        // Local instance provides input (Host/Client/Single)
        _runner.ProvideInput = true;

        var args = new StartGameArgs() {
            GameMode = gameMode,
            SessionName = sessionName,
            Scene = SceneRef.FromIndex(SceneManager.GetActiveScene().buildIndex),
            SceneManager = _runner.GetComponent<INetworkSceneManager>()
        };

        var result = await _runner.StartGame(args);
        if (result.Ok == false) {
            Debug.LogError($"Failed to start NetworkRunner: {result.ShutdownReason}");
        }
    }

    private static NetworkRunner FindRunner() {
#if UNITY_2023_1_OR_NEWER
        return Object.FindFirstObjectByType<NetworkRunner>();
#else
        return FindObjectOfType<NetworkRunner>();
#endif
    }
}
