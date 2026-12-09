using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Arcade Rigidbody driver for the tuk-tuk. Forces and yaw are applied in
/// FixedUpdate. The vehicle transform is never moved directly.
/// </summary>
[RequireComponent(typeof(Rigidbody))]
public class TukTukController : MonoBehaviour
{
    [Header("Speed")]
    [Tooltip("Top forward speed in meters per second.")]
    [SerializeField] float maxForwardSpeed = 12f;

    [Tooltip("Top reverse speed in meters per second.")]
    [SerializeField] float maxReverseSpeed = 4.5f;

    [Tooltip("Acceleration while the throttle is held, in m/s^2.")]
    [SerializeField] float acceleration = 8f;

    [Tooltip("Deceleration when braking against forward motion, in m/s^2.")]
    [SerializeField] float brakeDeceleration = 18f;

    [Tooltip("Deceleration when no drive input is held, in m/s^2.")]
    [SerializeField] float coastDeceleration = 4f;

    [Tooltip("Deceleration while the handbrake is held, in m/s^2.")]
    [SerializeField] float handbrakeDeceleration = 36f;

    [Header("Steering")]
    [Tooltip("Yaw rate at full steering lock, in degrees per second.")]
    [SerializeField] float steerSpeed = 85f;

    [Tooltip("How quickly the yaw rate catches the stick, in degrees per second squared.")]
    [SerializeField] float steerResponse = 180f;

    [Tooltip("How quickly a spin the driver is not asking for is stopped (for example after a bump), in degrees per second squared.")]
    [SerializeField] float yawStopResponse = 1080f;

    [Tooltip("Forward speed where steering reaches full strength, in m/s.")]
    [SerializeField] float steerFullSpeed = 3.5f;

    [Tooltip("Below this speed the tuk-tuk does not yaw, in m/s.")]
    [SerializeField] float minimumSteerSpeed = 0.6f;

    [Header("Grip and stability")]
    [Tooltip("How quickly sideways slide is removed, in m/s^2.")]
    [SerializeField] float lateralGrip = 14f;

    [Tooltip("Rigidbody center of mass in local space. A lower value resists tipping.")]
    [SerializeField] Vector3 centerOfMass = new Vector3(0f, 0.35f, -0.15f);

    [Tooltip("Strength of the upright correction. Pitch and roll stay unlocked.")]
    [SerializeField] float uprightStrength = 10f;

    [Tooltip("Damping applied to pitch and roll rates.")]
    [SerializeField] float uprightDamping = 3.5f;

    [Header("Curb access")]
    [Tooltip("Maximum low obstacle height that receives step assistance.")]
    [SerializeField] float curbProbeHeight = 0.18f;
    [SerializeField] float curbProbeDistance = 1.15f;
    [SerializeField] float curbLiftSpeed = 1.8f;
    [SerializeField] float curbPushAcceleration = 8f;

    [Header("Collision")]
    [Tooltip("Small contact distance prevents adjacent road tiles from behaving like invisible steps.")]
    [SerializeField, Min(0.001f)] float hullContactOffset = 0.005f;

    Rigidbody body;
    TukTukFuelSystem fuel;
    InputActionMap actions;
    InputAction moveAction;
    InputAction handbrakeAction;
    PhysicsMaterial driveSurface;
    Vector2 moveInput;
    bool handbrakeHeld;
#if UNITY_EDITOR
    InputSettings.EditorInputBehaviorInPlayMode previousEditorInput;
    bool changedEditorInput;
#endif

    /// <summary>Current ground speed in km/h, read by the HUD speedometer and the speed radars.</summary>
    public float SpeedKmh
    {
        get
        {
            if (body == null) return 0f;
            return Vector3.ProjectOnPlane(body.linearVelocity, Vector3.up).magnitude * 3.6f;
        }
    }

    void Awake()
    {
        body = GetComponent<Rigidbody>();
        body.centerOfMass = centerOfMass;
        fuel = GetComponent<TukTukFuelSystem>();
        ConfigureRoundedHull();
        // Ground friction was cancelling the small speed added each physics
        // step, so the tuk-tuk never left its spot. Grip is applied below.
        ApplyDriveSurface();

        actions = new InputActionMap("TukTuk");
        moveAction = actions.AddAction("Move", InputActionType.Value);
        BindMove("<Keyboard>/w", "<Keyboard>/s", "<Keyboard>/a", "<Keyboard>/d");
        BindMove("<Keyboard>/upArrow", "<Keyboard>/downArrow", "<Keyboard>/leftArrow", "<Keyboard>/rightArrow");
        handbrakeAction = actions.AddAction("Handbrake", InputActionType.Button, "<Keyboard>/space");
    }

    void BindMove(string up, string down, string left, string right)
    {
        moveAction.AddCompositeBinding("2DVector")
            .With("up", up)
            .With("down", down)
            .With("left", left)
            .With("right", right);
    }

    void ApplyDriveSurface()
    {
        Collider[] hulls = GetComponents<Collider>();
        if (hulls.Length == 0)
            return;

        driveSurface = new PhysicsMaterial("TukTukDrive");
        driveSurface.staticFriction = 0f;
        driveSurface.dynamicFriction = 0f;
        driveSurface.bounciness = 0f;
        driveSurface.frictionCombine = PhysicsMaterialCombine.Multiply;
        driveSurface.bounceCombine = PhysicsMaterialCombine.Minimum;
        for (int i = 0; i < hulls.Length; i++)
        {
            if (hulls[i].enabled && !hulls[i].isTrigger)
                hulls[i].sharedMaterial = driveSurface;
        }
    }

    /// <summary>
    /// Replaces the flat-bottomed authoring box with two overlapping vertical
    /// capsules. The city road is assembled from many coplanar MeshColliders;
    /// a box catches their internal triangle/tile edges as if they were small
    /// invisible walls. Rounded contact patches cross those seams cleanly.
    /// </summary>
    void ConfigureRoundedHull()
    {
        BoxCollider authoringBox = GetComponent<BoxCollider>();
        if (authoringBox == null)
            return;

        Vector3 boxSize = authoringBox.size;
        Vector3 boxCenter = authoringBox.center;
        float radius = Mathf.Min(boxSize.x * 0.425f, boxSize.y * 0.5f);
        float centerSpacing = Mathf.Max(0f, boxSize.z * 0.5f - radius);

        authoringBox.enabled = false;
        CreateHullCapsule(boxCenter + Vector3.forward * centerSpacing, boxSize.y, radius);
        CreateHullCapsule(boxCenter - Vector3.forward * centerSpacing, boxSize.y, radius);
    }

    void CreateHullCapsule(Vector3 center, float height, float radius)
    {
        CapsuleCollider capsule = gameObject.AddComponent<CapsuleCollider>();
        capsule.direction = 1;
        capsule.center = center;
        capsule.radius = radius;
        capsule.height = Mathf.Max(height, radius * 2f);
        capsule.contactOffset = hullContactOffset;
    }

    void OnEnable()
    {
        actions.Enable();
#if UNITY_EDITOR
        if (Application.isPlaying && InputSystem.settings != null)
        {
            previousEditorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode =
                InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            changedEditorInput = true;
        }
#endif
    }

    void Update()
    {
        Vector2 move = moveAction.ReadValue<Vector2>();
        bool handbrake = handbrakeAction.IsPressed();
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            float x = 0f;
            float y = 0f;
            if (keyboard.dKey.isPressed || keyboard.rightArrowKey.isPressed)
                x += 1f;
            if (keyboard.aKey.isPressed || keyboard.leftArrowKey.isPressed)
                x -= 1f;
            if (keyboard.wKey.isPressed || keyboard.upArrowKey.isPressed)
                y += 1f;
            if (keyboard.sKey.isPressed || keyboard.downArrowKey.isPressed)
                y -= 1f;
            if (x != 0f || y != 0f)
                move = new Vector2(Mathf.Clamp(x, -1f, 1f), Mathf.Clamp(y, -1f, 1f));
            handbrake = handbrake || keyboard.spaceKey.isPressed;
        }

        moveInput = move;
        handbrakeHeld = handbrake;
    }

    void OnDisable()
    {
        if (actions != null)
            actions.Disable();
#if UNITY_EDITOR
        if (changedEditorInput && InputSystem.settings != null)
        {
            InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInput;
            UnityEditor.EditorUtility.ClearDirty(InputSystem.settings);
            changedEditorInput = false;
        }
#endif
    }

    void OnDestroy()
    {
        if (actions != null)
        {
            actions.Disable();
            actions.Dispose();
            actions = null;
        }

        if (driveSurface != null)
        {
            Collider[] hulls = GetComponents<Collider>();
            for (int i = 0; i < hulls.Length; i++)
            {
                if (hulls[i] != null && hulls[i].sharedMaterial == driveSurface)
                    hulls[i].sharedMaterial = null;
            }
            Destroy(driveSurface);
            driveSurface = null;
        }
    }

    void FixedUpdate()
    {
        float throttle = Mathf.Clamp(moveInput.y, -1f, 1f);
        float steer = Mathf.Clamp(moveInput.x, -1f, 1f);
        bool handbrake = handbrakeHeld;
        if (throttle != 0f || steer != 0f || handbrake)
            body.WakeUp();

        Vector3 forward = Vector3.ProjectOnPlane(transform.forward, Vector3.up);
        if (forward.sqrMagnitude < 0.0001f)
            return;

        forward.Normalize();
        Vector3 right = Vector3.Cross(Vector3.up, forward);

        Vector3 velocity = body.linearVelocity;
        Vector3 flatVelocity = Vector3.ProjectOnPlane(velocity, Vector3.up);
        float forwardSpeed = Vector3.Dot(flatVelocity, forward);
        float sideSpeed = Vector3.Dot(flatVelocity, right);
        bool canPropel = fuel == null || fuel.HasFuel;

        float targetSpeed;
        float speedChangeRate;
        GetLongitudinalTarget(throttle, handbrake, forwardSpeed, canPropel, out targetSpeed, out speedChangeRate);

        float deltaTime = Time.fixedDeltaTime;
        float newForwardSpeed = Mathf.MoveTowards(forwardSpeed, targetSpeed, speedChangeRate * deltaTime);
        float grip = handbrake ? lateralGrip + handbrakeDeceleration : lateralGrip;
        float newSideSpeed = Mathf.MoveTowards(sideSpeed, 0f, grip * deltaTime);

        Vector3 flatVelocityAfter = forward * newForwardSpeed + right * newSideSpeed;
        Vector3 velocityAfter = new Vector3(flatVelocityAfter.x, velocity.y, flatVelocityAfter.z);
        body.linearVelocity = velocityAfter;
        ApplyCurbAssist(throttle, forward, flatVelocity.magnitude);
        if (fuel != null && IsEnginePropelling(throttle, handbrake, forwardSpeed, canPropel))
            fuel.ConsumePropulsion(throttle, flatVelocity.magnitude, deltaTime);

        ApplySteering(steer, newForwardSpeed, deltaTime);
        ApplyUprightTorque();
    }

    void ApplyCurbAssist(float throttle, Vector3 forward, float speed)
    {
        if (Mathf.Abs(throttle) < 0.1f || speed > 6f || body.linearVelocity.y > 1f)
            return;

        Vector3 direction = throttle >= 0f ? forward : -forward;
        Vector3 lowOrigin = transform.position + Vector3.up * curbProbeHeight + direction * 0.65f;
        RaycastHit lowHit;
        if (!TryCurbProbe(lowOrigin, 0.07f, direction, curbProbeDistance, out lowHit))
            return;
        if (lowHit.normal.y > 0.55f)
            return;

        Vector3 highOrigin = lowOrigin + Vector3.up * 0.42f;
        RaycastHit highHit;
        if (TryCurbProbe(highOrigin, 0.09f, direction, curbProbeDistance, out highHit))
            return;

        Vector3 velocity = body.linearVelocity;
        velocity.y = Mathf.Max(velocity.y, curbLiftSpeed);
        body.linearVelocity = velocity;
        body.AddForce(direction * curbPushAcceleration, ForceMode.Acceleration);
    }

    bool TryCurbProbe(Vector3 origin, float radius, Vector3 direction, float distance, out RaycastHit bestHit)
    {
        RaycastHit[] hits = Physics.SphereCastAll(origin, radius, direction, distance,
            Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        bestHit = new RaycastHit();
        float nearest = float.MaxValue;
        bool found = false;
        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i].transform == null || hits[i].transform.root == transform.root)
                continue;
            if (hits[i].distance >= nearest)
                continue;
            nearest = hits[i].distance;
            bestHit = hits[i];
            found = true;
        }
        return found;
    }

    bool IsEnginePropelling(float throttle, bool handbrake, float forwardSpeed, bool canPropel)
    {
        if (handbrake || !canPropel)
            return false;
        if (throttle > 0.01f)
            return true;

        return throttle < -0.01f && forwardSpeed <= minimumSteerSpeed;
    }

    void GetLongitudinalTarget(float throttle, bool handbrake, float forwardSpeed, bool canPropel, out float targetSpeed, out float speedChangeRate)
    {
        if (handbrake)
        {
            targetSpeed = 0f;
            speedChangeRate = handbrakeDeceleration;
            return;
        }

        if (throttle > 0.01f)
        {
            if (!canPropel)
            {
                targetSpeed = 0f;
                speedChangeRate = coastDeceleration;
                return;
            }

            targetSpeed = maxForwardSpeed * throttle;
            bool opposing = forwardSpeed < -0.2f || forwardSpeed > targetSpeed;
            speedChangeRate = opposing ? brakeDeceleration : acceleration;
            return;
        }

        if (throttle < -0.01f)
        {
            if (forwardSpeed > minimumSteerSpeed)
            {
                targetSpeed = 0f;
                speedChangeRate = brakeDeceleration;
                return;
            }

            if (!canPropel)
            {
                targetSpeed = 0f;
                speedChangeRate = coastDeceleration;
                return;
            }

            targetSpeed = -maxReverseSpeed * -throttle;
            bool opposing = forwardSpeed < targetSpeed;
            speedChangeRate = opposing ? brakeDeceleration : acceleration;
            return;
        }

        targetSpeed = 0f;
        speedChangeRate = coastDeceleration;
    }

    void ApplySteering(float steer, float forwardSpeed, float deltaTime)
    {
        float direction = 0f;
        if (forwardSpeed > minimumSteerSpeed)
            direction = 1f;
        else if (forwardSpeed < -minimumSteerSpeed)
            direction = -1f;

        float speedFactor = Mathf.Clamp01(Mathf.Abs(forwardSpeed) / Mathf.Max(0.01f, steerFullSpeed));
        float desiredYaw = steer * steerSpeed * Mathf.Deg2Rad * speedFactor * direction;

        Vector3 angular = body.angularVelocity;
        Vector3 yaw = Vector3.Project(angular, Vector3.up);
        Vector3 tilt = angular - yaw;
        // Never yaw faster than full steering lock, and remove any spin the
        // driver is not asking for (a knock from traffic or a pole) quickly,
        // so a bump can no longer turn the tuk-tuk around.
        float maxYaw = steerSpeed * Mathf.Deg2Rad;
        float currentYaw = Mathf.Clamp(yaw.y, -maxYaw, maxYaw);
        bool opposing = currentYaw * desiredYaw < 0f;
        bool unwanted = Mathf.Abs(desiredYaw) < 0.01f || opposing || Mathf.Abs(currentYaw) > Mathf.Abs(desiredYaw);
        float response = unwanted ? yawStopResponse : steerResponse;
        float newYaw = Mathf.MoveTowards(currentYaw, desiredYaw, response * Mathf.Deg2Rad * deltaTime);
        body.angularVelocity = tilt + Vector3.up * newYaw;
    }

    void ApplyUprightTorque()
    {
        Vector3 tiltAxis = Vector3.Cross(transform.up, Vector3.up);
        Vector3 tiltRate = Vector3.ProjectOnPlane(body.angularVelocity, Vector3.up);
        body.AddTorque(tiltAxis * uprightStrength - tiltRate * uprightDamping, ForceMode.Acceleration);
    }
}
