using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class HarborCameraOrbit : MonoBehaviour
{
    private const float DegreesPerPixel = .21f;
    private const float MinimumPitch = -28f;
    private const float MaximumPitch = 63f;
    private const int HarborGeometryLayer = 30;
    private const float PivotHeight = 1.66f;
    private const float MinimumCameraRadius = .32f;

    private Transform pivot;
    private bool gameplayInput;
    private bool dragging;
    private float yaw;
    private float pitch;

    internal void Initialize(Move player, CinemachineCamera camera, CinemachineThirdPersonFollow body)
    {
        pivot = new GameObject("Camera Orbit Pivot").transform;
        pivot.SetParent(player.transform, false);

        // Keep the pivot height independent of the rig's serialized shoulder offset.
        var shoulderOffset = body.ShoulderOffset;
        pivot.localPosition = Vector3.up * PivotHeight;
        shoulderOffset.y = 0f;
        body.ShoulderOffset = shoulderOffset;
        yaw = player.transform.eulerAngles.y;
        pivot.rotation = Quaternion.Euler(pitch, yaw, 0);
        camera.Follow = pivot;
        player.MovementReference = pivot;

        var obstacles = body.AvoidObstacles;
        obstacles.Enabled = true;
        obstacles.CollisionFilter = obstacles.CollisionFilter.value | player.groundLayer.value |
            (1 << HarborGeometryLayer);
        obstacles.IgnoreTag = player.tag;
        // The sphere must cover the near-plane corners at the harbor camera''s wide field of view.
        obstacles.CameraRadius = Mathf.Max(obstacles.CameraRadius, MinimumCameraRadius);
        body.AvoidObstacles = obstacles;
    }

    internal void SetGameplayInput(bool allowed)
    {
        gameplayInput = allowed;
        if (!allowed) ReleaseCursor();
    }

    private void Update()
    {
        var mouse = Mouse.current;
        if (!gameplayInput || mouse == null || !mouse.rightButton.isPressed)
        {
            ReleaseCursor();
            return;
        }

        if (!dragging)
        {
            if (!mouse.rightButton.wasPressedThisFrame) return;

            dragging = true;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        var delta = mouse.delta.ReadValue();
        yaw = Mathf.Repeat(yaw + delta.x * DegreesPerPixel, 360f);
        pitch = Mathf.Clamp(pitch - delta.y * DegreesPerPixel, MinimumPitch, MaximumPitch);
        pivot.rotation = Quaternion.Euler(pitch, yaw, 0);
    }

    private void ReleaseCursor()
    {
        if (!dragging) return;
        dragging = false;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused) ReleaseCursor();
    }

    private void OnDisable() => ReleaseCursor();
}
