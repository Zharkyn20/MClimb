using Fusion;
using UnityEngine;

public struct PlayerInputData : INetworkInput {
    public Vector2 MoveAxes;            // x = strafe, y = forward (relative to camera)
    public Vector3 MoveDirection;       // world-space direction computed from camera
    public NetworkBool Jump;            // jump button pressed this tick
}
