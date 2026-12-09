using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Counter camera of the Koshary Chef role. The chef never walks, so the camera stays on
/// CounterCameraSpot and can only turn and zoom, inside limits:
///  - hold the RIGHT mouse button and drag to look around (left mouse is for cooking),
///  - arrow keys or A/D (turn) and W/S (look up / down),
///  - mouse wheel to zoom in and out,
///  - R to go back to the normal view.
/// It reuses the scene's Main Camera (a second camera stopped the screen UI from drawing).
/// </summary>
public partial class KosharyStandSystem
{
    [Header("Camera")]
    [Tooltip("Normal zoom (field of view) at the counter.")]
    [SerializeField] float fieldOfView = 55f;
    [Tooltip("Smallest field of view = most zoomed in.")]
    [SerializeField] float minFieldOfView = 30f;
    [Tooltip("Largest field of view = most zoomed out.")]
    [SerializeField] float maxFieldOfView = 70f;
    [Tooltip("How far the camera can turn left or right from the normal view, in degrees.")]
    [SerializeField] float maxTurn = 40f;
    [Tooltip("How far the camera can look up (negative) or down (positive) from the normal view, in degrees.")]
    [SerializeField] float minTilt = -20f, maxTilt = 25f;
    [Tooltip("Degrees turned per pixel of mouse movement while the right button is held.")]
    [SerializeField] float mouseLookSpeed = 0.15f;
    [Tooltip("Degrees per second when turning with the keyboard.")]
    [SerializeField] float keyLookSpeed = 60f;
    [Tooltip("Field of view change per mouse wheel notch.")]
    [SerializeField] float zoomStep = 4f;

    Camera counterCamera;
    float turn;   // yaw offset from the counter spot
    float tilt;   // pitch offset from the counter spot
    float zoomFov;

    // Uses the scene's Main Camera instead of adding a second camera: with two cameras the
    // Screen Space - Overlay UI (money box, KosharyHUD) was not drawn. The Cinemachine brain that
    // normally moves the Main Camera is switched off while the chef role runs (runtime only,
    // nothing is saved), and LateUpdate keeps the camera on the counter spot.
    void CreateCamera()
    {
        counterCamera = Camera.main;
        if (counterCamera == null)
        {
            Debug.LogError("KosharyStandSystem: no Main Camera in the scene.");
            return;
        }

        Unity.Cinemachine.CinemachineBrain brain = counterCamera.GetComponent<Unity.Cinemachine.CinemachineBrain>();
        if (brain != null)
            brain.enabled = false;

        counterCamera.nearClipPlane = 0.05f;
        rayCamera = counterCamera;
        ResetCameraView();
        ApplyCameraView();
    }

    void ResetCameraView()
    {
        turn = 0f;
        tilt = 0f;
        zoomFov = fieldOfView;
    }

    void UpdateCameraControls()
    {
        Keyboard keys = Keyboard.current;
        Mouse mouse = Mouse.current;
        float dt = Time.unscaledDeltaTime;

        if (mouse != null)
        {
            if (mouse.rightButton.isPressed)
            {
                Vector2 delta = mouse.delta.ReadValue();
                turn += delta.x * mouseLookSpeed;
                tilt -= delta.y * mouseLookSpeed; // mouse up = look up
            }

            float scroll = mouse.scroll.ReadValue().y;
            if (scroll > 0.01f) zoomFov -= zoomStep;      // wheel forward = zoom in
            else if (scroll < -0.01f) zoomFov += zoomStep; // wheel back = zoom out
        }

        if (keys != null)
        {
            if (keys.leftArrowKey.isPressed || keys.aKey.isPressed) turn -= keyLookSpeed * dt;
            if (keys.rightArrowKey.isPressed || keys.dKey.isPressed) turn += keyLookSpeed * dt;
            if (keys.upArrowKey.isPressed || keys.wKey.isPressed) tilt -= keyLookSpeed * dt;
            if (keys.downArrowKey.isPressed || keys.sKey.isPressed) tilt += keyLookSpeed * dt;
            if (keys.rKey.wasPressedThisFrame) ResetCameraView();
        }

        turn = Mathf.Clamp(turn, -maxTurn, maxTurn);
        tilt = Mathf.Clamp(tilt, minTilt, maxTilt);
        zoomFov = Mathf.Clamp(zoomFov, minFieldOfView, maxFieldOfView);
    }

    /// <summary>True once the player has moved or zoomed the camera away from the normal view.</summary>
    bool CameraWasMoved
    {
        get { return Mathf.Abs(turn) > 3f || Mathf.Abs(tilt) > 3f || Mathf.Abs(zoomFov - fieldOfView) > 1f; }
    }

    void ApplyCameraView()
    {
        if (counterCamera == null) return;
        Transform spot = counterCameraSpot != null ? counterCameraSpot : transform;
        Vector3 e = spot.rotation.eulerAngles;
        Quaternion look = Quaternion.Euler(e.x + tilt, e.y + turn, 0f);
        counterCamera.transform.SetPositionAndRotation(spot.position, look);
        counterCamera.fieldOfView = zoomFov;
    }

    void LateUpdate()
    {
        ApplyCameraView();
    }
}
