using Fusion;
using Fusion.Sockets;
using UnityEngine;
using System;
using System.Collections.Generic;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

public class PlayerInputProvider : MonoBehaviour, INetworkRunnerCallbacks {
    [Header("Debug")]
    public bool debugLog;
    private Coroutine _registerRoutine;

    void OnEnable() {
        TryRegisterWithRunner();
        if (_registerRoutine == null) _registerRoutine = StartCoroutine(RegisterWhenRunnerAvailable());
    }

    void OnDisable() {
        if (_registerRoutine != null) { StopCoroutine(_registerRoutine); _registerRoutine = null; }
        var runner = FindRunner();
        if (runner) runner.RemoveCallbacks(this);
    }

    private void TryRegisterWithRunner() {
        var runner = FindRunner();
        if (runner != null) runner.AddCallbacks(this);
    }

    private System.Collections.IEnumerator RegisterWhenRunnerAvailable() {
        while (enabled) {
            var runner = FindRunner();
            if (runner != null) {
                runner.AddCallbacks(this);
                _registerRoutine = null;
                yield break;
            }
            yield return null;
        }
    }
    private static NetworkRunner FindRunner() {
#if UNITY_2023_1_OR_NEWER
        return UnityEngine.Object.FindFirstObjectByType<NetworkRunner>();
#else
        return UnityEngine.Object.FindObjectOfType<NetworkRunner>();
#endif
    }
    public void OnInput(NetworkRunner runner, NetworkInput input) {
        var data = new PlayerInputData();

        Vector2 moveAxes = Vector2.zero;
        bool jumpPressed = false;
#if ENABLE_INPUT_SYSTEM
        var kb = Keyboard.current;
        if (kb != null) {
            if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) moveAxes.x -= 1f;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) moveAxes.x += 1f;
            if (kb.wKey.isPressed || kb.upArrowKey.isPressed) moveAxes.y += 1f;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) moveAxes.y -= 1f;
            if (kb.spaceKey.wasPressedThisFrame) jumpPressed = true;
        }
        var gp = Gamepad.current;
        if (gp != null) {
            var stick = gp.leftStick.ReadValue();
            if (!Mathf.Approximately(stick.x, 0f)) moveAxes.x = stick.x;
            if (!Mathf.Approximately(stick.y, 0f)) moveAxes.y = stick.y;
            if (gp.buttonSouth.wasPressedThisFrame) jumpPressed = true;
        }
#else
        moveAxes.x = Input.GetAxisRaw("Horizontal");
        moveAxes.y = Input.GetAxisRaw("Vertical");
        jumpPressed = Input.GetButtonDown("Jump");
#endif
        moveAxes = Vector2.ClampMagnitude(moveAxes, 1f);

        Vector3 forward = Vector3.forward;
        Vector3 right = Vector3.right;
        var cam = Camera.main;
        if (cam != null) {
            forward = cam.transform.forward;
            right = cam.transform.right;
        }
        forward.y = 0f;
        right.y = 0f;
        forward.Normalize();
        right.Normalize();

        Vector3 moveDirection = forward * moveAxes.y + right * moveAxes.x;
        if (moveDirection.sqrMagnitude > 1f)
            moveDirection.Normalize();

        data.MoveAxes = moveAxes;
        data.MoveDirection = moveDirection;
        data.Jump = jumpPressed;

        if (debugLog && (moveAxes.sqrMagnitude > 0.001f || jumpPressed))
            Debug.Log($"OnInput axes={moveAxes} jump={jumpPressed}", this);
        input.Set(data);
    }

    // Empty stubs for unused callbacks (matching current Fusion interface)
    public void OnConnectedToServer(NetworkRunner r) {}
    public void OnDisconnectedFromServer(NetworkRunner r, NetDisconnectReason reason) {}
    // legacy overload retained for compatibility
    public void OnDisconnectedFromServer(NetworkRunner r) {}
    public void OnPlayerJoined(NetworkRunner r, PlayerRef p) {}
    public void OnPlayerLeft(NetworkRunner r, PlayerRef p) {}
    public void OnConnectRequest(NetworkRunner r, NetworkRunnerCallbackArgs.ConnectRequest req, byte[] token) {}
    public void OnConnectFailed(NetworkRunner r, NetAddress remoteAddress, NetConnectFailedReason reason) {}
    public void OnUserSimulationMessage(NetworkRunner r, SimulationMessagePtr message) {}
    public void OnShutdown(NetworkRunner r, ShutdownReason reason) {}
    public void OnSessionListUpdated(NetworkRunner r, List<SessionInfo> list) {}
    public void OnCustomAuthenticationResponse(NetworkRunner r, Dictionary<string, object> data) {}
    public void OnHostMigration(NetworkRunner r, HostMigrationToken hostMigrationToken) {}
    public void OnReliableDataProgress(NetworkRunner r, PlayerRef player, ReliableKey key, float progress) {}
    public void OnReliableDataReceived(NetworkRunner r, PlayerRef player, ReliableKey key, ArraySegment<byte> data) {}
    public void OnObjectEnterAOI(NetworkRunner r, NetworkObject obj, PlayerRef player) {}
    public void OnObjectExitAOI(NetworkRunner r, NetworkObject obj, PlayerRef player) {}
    public void OnSceneLoadDone(NetworkRunner r) {}
    public void OnSceneLoadStart(NetworkRunner r) {}
    public void OnInputMissing(NetworkRunner r, PlayerRef player, NetworkInput input) {}
}
