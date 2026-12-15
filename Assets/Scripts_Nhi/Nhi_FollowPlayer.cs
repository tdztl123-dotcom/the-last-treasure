using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Camera))]
public class Nhi_FollowPlayer : MonoBehaviour
{
    public Transform player;
    public float distance = 8.5f;
    public float height = 7.8f;
    public float smoothSpeed = 12f;
    [SerializeField, Min(0f)] private float mouseYawSensitivity = 0.25f;
    [SerializeField, Min(0f)] private float mousePitchSensitivity = 0.15f;

    [Header("Terrain Bounds")]
    [SerializeField] private bool clampToTerrain = true;
    [SerializeField] private Terrain terrain;
    [SerializeField, Min(0f)] private float cameraBoundaryPadding = 10f;

    /// <summary>Che do demo: camera tu xoay ra sau lung nhan vat.</summary>
    [System.NonSerialized] public bool AutoFollowBehind;

    private Camera view;
    private Vector3 heading;
    private Vector3 focus;
    private bool mouseLookEnabled = true;
    private CursorLockMode previousCursorLock;
    private bool previousCursorVisibility;

    private void OnEnable()
    {
        view = GetComponent<Camera>();
        ResolveTerrain();
        previousCursorLock = Cursor.lockState;
        previousCursorVisibility = Cursor.visible;
    }

    private void OnDisable()
    {
        Cursor.lockState = previousCursorLock;
        Cursor.visible = previousCursorVisibility;
    }

    private void Start()
    {
        ResolveTerrain();
        if (!player) return;

        heading = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        if (heading.sqrMagnitude < .001f)
            heading = Vector3.ProjectOnPlane(player.forward, Vector3.up).normalized;
        focus = player.position;
        PlaceCamera();
    }

    public bool IsPointerInGame(Mouse mouse)
    {
        return mouse != null && isActiveAndEnabled && Time.timeScale > 0f &&
            (Cursor.lockState == CursorLockMode.Locked || view.pixelRect.Contains(mouse.position.ReadValue()));
    }

    private void LateUpdate()
    {
        if (!player) return;
        Mouse mouse = Mouse.current;
        bool cursorWasLocked = Cursor.lockState == CursorLockMode.Locked;
        bool pointerInGame = IsPointerInGame(mouse);
        bool leftClickThisFrame = pointerInGame && mouse != null && mouse.leftButton.wasPressedThisFrame;
        if (Keyboard.current?.escapeKey.wasPressedThisFrame == true)
            mouseLookEnabled = false;
        else if (leftClickThisFrame)
            mouseLookEnabled = true;

        bool useMouseLook = pointerInGame && mouseLookEnabled;
        bool capture = useMouseLook && Application.isFocused;
        if (capture)
        {
            if (Cursor.lockState != CursorLockMode.Locked)
                Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        else
        {
            if (Cursor.lockState == CursorLockMode.Locked)
                Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        if (useMouseLook)
        {
            Vector2 delta = mouse.delta.ReadValue();
            // Ignore the pointer travel used to enter Game View so the camera
            // does not snap when the cursor is first captured.
            if (!cursorWasLocked || leftClickThisFrame)
                delta = Vector2.zero;
            heading = Quaternion.AngleAxis(delta.x * mouseYawSensitivity, Vector3.up) * heading;
            // Gioi han do cao toi da 10 de camera khong bay len tren tan cay.
            height = Mathf.Clamp(height - delta.y * mousePitchSensitivity, 2f, 10f);
        }

        if (AutoFollowBehind)
        {
            Vector3 behind = Vector3.ProjectOnPlane(player.forward, Vector3.up);
            if (behind.sqrMagnitude > 0.01f)
                heading = Vector3.Slerp(heading, behind.normalized, 1f - Mathf.Exp(-1.5f * Time.deltaTime));
            height = Mathf.Lerp(height, 6f, 1f - Mathf.Exp(-2f * Time.deltaTime));
        }

        float weight = 1f - Mathf.Exp(-smoothSpeed * Time.deltaTime);
        focus = Vector3.Lerp(focus, player.position, weight);
        PlaceCamera();
    }

    private void PlaceCamera()
    {
        Vector3 cameraFocus = GetClampedFocus();
        Vector3 position = cameraFocus - heading * distance + Vector3.up * height;
        Vector3 target = cameraFocus + Vector3.up * 1.45f;
        transform.SetPositionAndRotation(position, Quaternion.LookRotation(target - position, Vector3.up));
    }

    private Vector3 GetClampedFocus()
    {
        if (!clampToTerrain)
            return focus;

        ResolveTerrain();
        if (!terrain || !terrain.terrainData)
            return focus;

        Vector3 terrainPosition = terrain.transform.position;
        Vector3 terrainSize = terrain.terrainData.size;
        float minX = terrainPosition.x;
        float maxX = terrainPosition.x + terrainSize.x;
        float minZ = terrainPosition.z;
        float maxZ = terrainPosition.z + terrainSize.z;
        // Chi giu diem nhin cua camera nam trong terrain. Truoc day padding 10m
        // day camera lech xa Player khi Player dung gan mep ban do, nen khong
        // thay Player va cao. Padding chi con tac dung toi da 1m.
        float padding = Mathf.Clamp(cameraBoundaryPadding, 0f, 1f);

        float xMin = minX + padding;
        float xMax = maxX - padding;
        float zMin = minZ + padding;
        float zMax = maxZ - padding;

        if (xMin > xMax)
            xMin = xMax = (minX + maxX) * 0.5f;
        if (zMin > zMax)
            zMin = zMax = (minZ + maxZ) * 0.5f;

        Vector3 bounded = focus;
        bounded.x = Mathf.Clamp(bounded.x, xMin, xMax);
        bounded.z = Mathf.Clamp(bounded.z, zMin, zMax);
        return bounded;
    }

    private void ResolveTerrain()
    {
        if (!terrain)
            terrain = Terrain.activeTerrain;
    }
}



