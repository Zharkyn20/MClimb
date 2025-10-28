using System.Collections;
using Fusion;
using UnityEngine;

[RequireComponent(typeof(CharacterController))]
public partial class PlayerController : NetworkBehaviour {

    [Networked] private Vector3 NetworkedPosition { get; set; }
    [Networked] private Quaternion NetworkedRotation { get; set; }

    private CharacterController _controller;
    private Transform _cameraTransform;
    public float speed = 5f;
    public float rotationLerpSpeed = 8f;
    public float jumpForce = 8f;
    public float gravity = -22f;
    public float cameraDistance = 4f;
    public float cameraHeight = 2f;

    private float _verticalVelocity;

    public override void Spawned() {
        _controller = GetComponent<CharacterController>();
        // Initialize replicated values so proxies don't snap
        NetworkedPosition = transform.position;
        NetworkedRotation = transform.rotation;

        if (Object.HasInputAuthority) {
            // Prefer a child camera on the player
            var cam = GetComponentInChildren<Camera>(true);
            if (cam == null) cam = Camera.main;
            if (cam == null) {
                // Create a new camera if none exists
                var camGO = new GameObject("PlayerCamera");
                cam = camGO.AddComponent<Camera>();
            }

            // Parent and position for a basic third-person view
            cam.transform.SetParent(transform, worldPositionStays: false);
            cam.transform.localPosition = new Vector3(0f, cameraHeight, -cameraDistance);
            cam.transform.localRotation = Quaternion.identity;
            cam.enabled = true;
            _cameraTransform = cam.transform;

            // Ensure exactly one AudioListener: enable on this camera and disable all others
            var listener = cam.GetComponent<AudioListener>();
            if (listener == null) listener = cam.gameObject.AddComponent<AudioListener>();
            EnsureSingleAudioListener(listener);
        } else {
            // Remote players: make sure any cameras/listeners under them are disabled
            foreach (var c in GetComponentsInChildren<Camera>(true)) c.enabled = false;
            foreach (var al in GetComponentsInChildren<AudioListener>(true)) al.enabled = false;
            _cameraTransform = null;
        }

        // Prevent initial CharacterController penetration resolution from nudging spawn
        // Only disable on the state authority instance
        if (HasStateAuthority && _controller && _controller.enabled) {
            _controller.enabled = false;
            StartCoroutine(ReenableControllerNextFrame());
        }
    }

    private System.Collections.IEnumerator ReenableControllerNextFrame() {
        yield return null; // wait one frame
        if (_controller) _controller.enabled = true;
    }

    private static void EnsureSingleAudioListener(AudioListener active) {
        if (active == null) return;
        var all = UnityEngine.Object.FindObjectsOfType<AudioListener>(true);
        foreach (var l in all) l.enabled = (l == active);
    }

    public override void FixedUpdateNetwork() {
        if (HasStateAuthority) {
            if (_controller == null || !_controller.enabled)
                return;

            if (GetInput(out PlayerInputData data)) {
                float dt = Runner.DeltaTime;

                Vector3 horizontal = data.MoveDirection;
                float magnitude = horizontal.magnitude;
                if (magnitude > 1f) horizontal /= magnitude;

                Vector3 velocity = horizontal * speed;

                if (_controller.isGrounded) {
                    if (_verticalVelocity < 0f) _verticalVelocity = -1f;
                    if (data.Jump) _verticalVelocity = jumpForce;
                } else {
                    _verticalVelocity += gravity * dt;
                }

                velocity.y = _verticalVelocity;
                _controller.Move(velocity * dt);

                if (horizontal.sqrMagnitude > 0.001f) {
                    var targetRot = Quaternion.LookRotation(horizontal, Vector3.up);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, rotationLerpSpeed * dt);
                }

                NetworkedPosition = transform.position;
                NetworkedRotation = transform.rotation;
            }
        }

        if (!HasStateAuthority) {
            transform.SetPositionAndRotation(NetworkedPosition, NetworkedRotation);
        }
    }

    public override void Render() {
        if (!HasStateAuthority) {
            transform.position = Vector3.Lerp(transform.position, NetworkedPosition, Runner.DeltaTime * 10f);
            transform.rotation = Quaternion.Slerp(transform.rotation, NetworkedRotation, Runner.DeltaTime * 10f);
        }

        if (Object.HasInputAuthority && _cameraTransform != null) {
            Vector3 camTargetPos = transform.position - transform.forward * cameraDistance + Vector3.up * cameraHeight;
            _cameraTransform.position = Vector3.Lerp(_cameraTransform.position, camTargetPos, Time.deltaTime * 8f);
            _cameraTransform.LookAt(transform.position + Vector3.up * 1.5f);
        }
    }
}
