using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody))]
public class DroneController : MonoBehaviour
{
    [Header("Movement Settings")]
    public float moveSpeed = 4f;
    public float verticalSpeed = 2.5f;
    public float rotationSpeed = 60f;

    [Header("Smooth Movement")]
    public float acceleration = 3.6f;
    public float braking = 7.5f;
    public float verticalSmoothness = 9f;
    public float rotationSmoothness = 5f;

    [Header("Mouse Control")]
    public bool enableMouseControl = true;
    public float mouseSensitivity = 1.5f;
    public float maxMouseTilt = 20f;
    public bool invertMouseY = false;

    [Header("Mouse Altitude Control")]
    public float mouseAltitudeSensitivity = 0.04f;
    public float mouseAltitudeSmoothness = 12f;

    [Header("Camera View (FPV / TPV)")]
    public Transform cameraTransform;
    public Transform fpvCameraAnchor;

    public Vector3 fpvLocalPosition =
        new Vector3(0f, 0.25f, 0.65f);

    public Vector3 fpvLocalEulerAngles = Vector3.zero;
    public float cameraSwitchSpeed = 10f;

    [Header("Flight Mode")]
    [SerializeField] private bool isEasyMode = true;

    [Header("Drone Physics Preset")]
    [SerializeField] private int dronePreset = 0;

    [Header("Drone Tilt")]
    public Transform visualModel;
    public float easyTilt = 7f;
    public float hardTilt = 18f;
    public float levelSpeed = 5f;

    [Header("Altitude Nose Tilt")]
    public float altitudeTilt = 15f;
    public float altitudeTiltSmoothness = 6f;

    [Header("Turbo Boost")]
    [SerializeField] private float boostEnergy = 100f;
    [SerializeField] private bool isBoosting;

    public float boostMultiplier = 1.6f;
    public float drainRate = 20f;

    private const float maxBoostEnergy = 100f;
    private const float MouseDeadZone = 0.01f;

    private float speedMultiplier = 1f;
    private Vector3 externalWindVelocity;
    private bool windAppliedThisStep;

    private Rigidbody rb;

    private float horizontalInput;
    private float forwardInput;
    private float verticalInput;
    private float rotationInput;

    private float currentRotationSpeed;

    private float mouseResponse = 1f;
    private float pendingMouseYaw;
    private float mousePitch;
    private float currentMousePitch;

    private bool mouseYawActive;

    private float pitch;
    private float roll;
    private float currentAltitudeTilt;

    private bool isFPV;
    private bool cursorWasLocked;

    private Vector3 tpvLocalPosition;
    private Quaternion tpvLocalRotation;

    private bool boostInput;

    private Quaternion originalRotation;

    // Physics settings for each drone preset
    private struct DroneProfile
    {
        public float speed;
        public float vertical;
        public float rotation;
        public float acceleration;
        public float braking;
        public float mass;
        public float damping;
        public float hoverRate;
        public float easyAngle;
        public float hardAngle;
        public float levelRate;
        public float mouseGain;

        public DroneProfile(
            float speed,
            float vertical,
            float rotation,
            float acceleration,
            float braking,
            float mass,
            float damping,
            float hoverRate,
            float easyAngle,
            float hardAngle,
            float levelRate,
            float mouseGain)
        {
            this.speed = speed;
            this.vertical = vertical;
            this.rotation = rotation;
            this.acceleration = acceleration;
            this.braking = braking;
            this.mass = mass;
            this.damping = damping;
            this.hoverRate = hoverRate;
            this.easyAngle = easyAngle;
            this.hardAngle = hardAngle;
            this.levelRate = levelRate;
            this.mouseGain = mouseGain;
        }
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
    }

    private void Start()
    {
        LoadDifficulty();
        LoadDronePreset();

        mouseSensitivity =
            PlayerPrefs.GetFloat("MouseSensitivity", 1.5f);

        speedMultiplier =
            PlayerPrefs.GetFloat("DroneSpeedMultiplier", 1f);

        rb.useGravity = false;

        rb.interpolation =
            RigidbodyInterpolation.Interpolate;

        boostEnergy = maxBoostEnergy;
        isBoosting = false;

        // Find drone visual model
        if (visualModel == null)
        {
            visualModel = transform.Find("VisualModel");
        }

        if (visualModel != null)
        {
            originalRotation = visualModel.localRotation;
        }

        // Find drone camera
        if (cameraTransform == null)
        {
            Camera childCam = GetComponentInChildren<Camera>();

            if (childCam != null)
            {
                cameraTransform = childCam.transform;
            }
        }

        if (cameraTransform != null)
        {
            tpvLocalPosition = cameraTransform.localPosition;
            tpvLocalRotation = cameraTransform.localRotation;
        }
    }

    private void OnDisable()
    {
        ClearMouseInput();
        cursorWasLocked = false;
        UnlockCursor();
    }

    private bool IsActivelyFlying()
    {
        if (Time.timeScale <= 0f)
        {
            return false;
        }

        if (SceneManager.GetActiveScene().name == "Mainlevel")
        {
            return false;
        }

        if (GameManager.Instance != null &&
            GameManager.Instance.CurrentState !=
            GameManager.GameState.Playing)
        {
            return false;
        }

        return true;
    }

    private void LockCursor()
    {
        if (Cursor.lockState != CursorLockMode.Locked ||
            Cursor.visible)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void UnlockCursor()
    {
        if (Cursor.lockState != CursorLockMode.None ||
            !Cursor.visible)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    // Clear previous mouse movement
    private void ClearMouseInput()
    {
        pendingMouseYaw = 0f;
        mouseYawActive = false;
    }

    // AG-5: Load difficulty from Main Menu
    public void LoadDifficulty()
    {
        int difficulty =
            PlayerPrefs.GetInt("DifficultyMode", 0);

        SetDifficultyMode(difficulty != 1);
    }

    public void SetDifficultyMode(bool easy)
    {
        if (isEasyMode != easy)
        {
            ClearMouseInput();
        }

        isEasyMode = easy;

        Debug.Log(
            isEasyMode
                ? "Easy Mode activated"
                : "Hard Mode activated"
        );

        ApplyDifficultySettings();
    }

    private void ApplyDifficultySettings()
    {
        if (isEasyMode)
        {
            rb.angularDamping = 4f;
        }
        else
        {
            rb.angularDamping = 0.5f;
        }
    }

    // AG-6: Load selected drone preset
    private void LoadDronePreset()
    {
        int savedPreset =
            PlayerPrefs.GetInt("DronePreset", 0);

        ApplyDronePreset(savedPreset);
    }

    public void ApplyDronePreset(int preset)
    {
        DroneProfile profile;

        switch (preset)
        {
            case 1:

                // Heavy / Stable
                dronePreset = 1;

                profile = new DroneProfile(
                    speed: 3f,
                    vertical: 2f,
                    rotation: 45f,
                    acceleration: 2.2f,
                    braking: 9.5f,
                    mass: 2.5f,
                    damping: 0.5f,
                    hoverRate: 8f,
                    easyAngle: 5f,
                    hardAngle: 14f,
                    levelRate: 5f,
                    mouseGain: 0.8f
                );

                Debug.Log("Heavy / Stable preset activated");
                break;

            case 2:

                // Agile Racing
                dronePreset = 2;

                profile = new DroneProfile(
                    speed: 6f,
                    vertical: 3.5f,
                    rotation: 85f,
                    acceleration: 6f,
                    braking: 7f,
                    mass: 1f,
                    damping: 0.1f,
                    hoverRate: 10f,
                    easyAngle: 10f,
                    hardAngle: 22f,
                    levelRate: 7f,
                    mouseGain: 1.1f
                );

                Debug.Log("Agile Racing preset activated");
                break;

            default:

                // Balanced
                dronePreset = 0;

                profile = new DroneProfile(
                    speed: 4f,
                    vertical: 2.5f,
                    rotation: 60f,
                    acceleration: 3.6f,
                    braking: 7.5f,
                    mass: 1.5f,
                    damping: 0f,
                    hoverRate: 9f,
                    easyAngle: 7f,
                    hardAngle: 18f,
                    levelRate: 6f,
                    mouseGain: 1f
                );

                Debug.Log("Balanced preset activated");
                break;
        }

        moveSpeed = profile.speed;
        verticalSpeed = profile.vertical;
        rotationSpeed = profile.rotation;

        acceleration = profile.acceleration;
        braking = profile.braking;

        rb.mass = profile.mass;
        rb.linearDamping = profile.damping;

        verticalSmoothness = profile.hoverRate;

        easyTilt = profile.easyAngle;
        hardTilt = profile.hardAngle;

        levelSpeed = profile.levelRate;
        mouseResponse = profile.mouseGain;
    }

    private void Update()
    {
        if (!IsActivelyFlying())
        {
            boostInput = false;
            isBoosting = false;

            horizontalInput = 0f;
            forwardInput = 0f;
            verticalInput = 0f;
            rotationInput = 0f;

            currentRotationSpeed = 0f;

            ClearMouseInput();
            cursorWasLocked = false;
            UnlockCursor();

            return;
        }

        // Mouse control
        if (enableMouseControl)
        {
            if (cursorWasLocked && Cursor.lockState != CursorLockMode.Locked && Application.isFocused)
            {
                // Unity Editor intercepts ESC to unlock a locked cursor; pause cleanly instead of re-locking
                cursorWasLocked = false;
                if (GameManager.Instance != null &&
                    GameManager.Instance.CurrentState == GameManager.GameState.Playing)
                {
                    GameManager.Instance.TogglePause();
                    return;
                }
            }

            LockCursor();
            cursorWasLocked = Cursor.lockState == CursorLockMode.Locked;
            HandleMouseInput();
        }
        else
        {
            ClearMouseInput();
            cursorWasLocked = false;
            UnlockCursor();
        }

        // Toggle FPV / TPV camera
        if (Input.GetKeyDown(KeyCode.Tab))
        {
            isFPV = !isFPV;
        }

        // Horizontal movement
        horizontalInput =
            Input.GetAxisRaw("Horizontal");

        forwardInput =
            Input.GetAxisRaw("Vertical");

        // Keyboard altitude control
        verticalInput = 0f;

        if (Input.GetKey(KeyCode.Space))
        {
            verticalInput = 1f;
        }
        else if (Input.GetKey(KeyCode.LeftControl))
        {
            verticalInput = -1f;
        }

        // Keyboard rotation
        rotationInput = 0f;

        if (Input.GetKey(KeyCode.Q))
        {
            rotationInput = -1f;
        }
        else if (Input.GetKey(KeyCode.E))
        {
            rotationInput = 1f;
        }

        // Turbo Boost
        boostInput =
            Input.GetKey(KeyCode.LeftShift);

#if UNITY_EDITOR

        // Preset shortcuts for testing
        if (Input.GetKeyDown(KeyCode.Alpha1))
        {
            ApplyDronePreset(0);
        }
        else if (Input.GetKeyDown(KeyCode.Alpha2))
        {
            ApplyDronePreset(1);
        }
        else if (Input.GetKeyDown(KeyCode.Alpha3))
        {
            ApplyDronePreset(2);
        }

#endif
    }

    // Mouse rotation and altitude control
    private void HandleMouseInput()
    {
        float mouseX = Input.GetAxis("Mouse X");
        float mouseY = Input.GetAxis("Mouse Y");

        float gain =
            mouseSensitivity * mouseResponse;

        // Mouse left and right rotate the drone
        if (Mathf.Abs(mouseX) >= MouseDeadZone &&
            gain > 0f)
        {
            mouseYawActive = true;

            pendingMouseYaw += mouseX * gain;
        }

        // Mouse Y selects a pitch that remains until the mouse moves again.
        if (Mathf.Abs(mouseY) >= MouseDeadZone &&
            gain > 0f)
        {
            float mouseDirection =
                invertMouseY ? -mouseY : mouseY;

            mousePitch = Mathf.Clamp(
                mousePitch - mouseDirection * gain *
                mouseAltitudeSensitivity * maxMouseTilt,
                -maxMouseTilt,
                maxMouseTilt
            );
        }
    }

    private void FixedUpdate()
    {
        if (!IsActivelyFlying())
        {
            return;
        }

        ApplyDifficultySettings();

        HandleBoost();
        HandleMovement();
        HandleVerticalMovement();
        HandleRotation();
        HandleTilt();
    }

    // FPV and third-person camera switching
    private void LateUpdate()
    {
        if (cameraTransform == null)
        {
            return;
        }

        Vector3 targetPos = tpvLocalPosition;
        Quaternion targetRot = tpvLocalRotation;

        if (isFPV)
        {
            if (fpvCameraAnchor != null)
            {
                targetPos =
                    fpvCameraAnchor.localPosition;

                targetRot =
                    fpvCameraAnchor.localRotation;
            }
            else
            {
                targetPos = fpvLocalPosition;

                targetRot =
                    Quaternion.Euler(fpvLocalEulerAngles);
            }
        }

        float t = 1f - Mathf.Exp(
            -cameraSwitchSpeed * Time.unscaledDeltaTime
        );

        cameraTransform.localPosition = Vector3.Lerp(
            cameraTransform.localPosition,
            targetPos,
            t
        );

        cameraTransform.localRotation = Quaternion.Slerp(
            cameraTransform.localRotation,
            targetRot,
            t
        );
    }

    // Check whether Turbo Boost is available
    private void HandleBoost()
    {
        if (boostInput && boostEnergy > 0f)
        {
            isBoosting = true;
        }
        else
        {
            isBoosting = false;
        }
    }

    // Reduce boost energy
    public void DrainBoost(float amount)
    {
        if (amount <= 0f)
        {
            return;
        }

        boostEnergy -= amount;

        boostEnergy = Mathf.Clamp(
            boostEnergy,
            0f,
            maxBoostEnergy
        );

        if (boostEnergy <= 0f)
        {
            isBoosting = false;
        }
    }

    // Used by Energy Rings
    public void RefillBoost(float amount)
    {
        if (amount <= 0f)
        {
            return;
        }

        boostEnergy += amount;

        boostEnergy = Mathf.Clamp(
            boostEnergy,
            0f,
            maxBoostEnergy
        );
    }

    // HUD information
    public float GetBoostEnergy()
    {
        return boostEnergy;
    }

    public bool IsBoosting()
    {
        return isBoosting;
    }

    public bool GetEasyMode()
    {
        return isEasyMode;
    }

    public bool IsFPV()
    {
        return isFPV;
    }

    public string GetDronePreset()
    {
        switch (dronePreset)
        {
            case 1:
                return "HEAVY";

            case 2:
                return "AGILE";

            default:
                return "BALANCED";
        }
    }

    public float GetCurrentSpeed()
    {
        return rb.linearVelocity.magnitude;
    }

    public void SetMouseSensitivity(float value)
    {
        mouseSensitivity = Mathf.Max(0.1f, value);
    }

    public void SetSpeedMultiplier(float value)
    {
        speedMultiplier = Mathf.Max(0.1f, value);
    }

    // Smooth horizontal movement
    private void HandleMovement()
    {
        Vector3 direction = new Vector3(
            horizontalInput,
            0f,
            forwardInput
        );

        float currentSpeed =
            moveSpeed * speedMultiplier;

        // Apply forward Turbo Boost
        if (isBoosting)
        {
            direction.z = 1f;

            currentSpeed =
                moveSpeed *
                speedMultiplier *
                boostMultiplier;
        }

        direction = Vector3.ClampMagnitude(
            direction,
            1f
        );

        Vector3 targetMovement =
            rb.rotation * direction * currentSpeed;

        Vector3 velocity = rb.linearVelocity;

        Vector3 currentMovement = new Vector3(
            velocity.x - externalWindVelocity.x,
            0f,
            velocity.z - externalWindVelocity.z
        );

        float movementRate;

        // Acceleration
        if (direction.sqrMagnitude > 0.01f)
        {
            movementRate = acceleration;

            if (!isEasyMode)
            {
                movementRate = acceleration * 1.5f;
            }

            if (isBoosting)
            {
                movementRate *= 2f;
            }
        }
        else
        {
            // Braking
            movementRate = braking;

            if (!isEasyMode)
            {
                movementRate = braking * 0.35f;
            }
        }

        currentMovement = Vector3.MoveTowards(
            currentMovement,
            targetMovement,
            movementRate * Time.fixedDeltaTime
        );

        velocity.x = currentMovement.x + externalWindVelocity.x;
        velocity.z = currentMovement.z + externalWindVelocity.z;

        rb.linearVelocity = velocity;

        // Decay external wind push smoothly once the drone leaves the wind zone
        if (windAppliedThisStep)
        {
            externalWindVelocity *= Mathf.Exp(-1.2f * Time.fixedDeltaTime);
        }
        else
        {
            externalWindVelocity = Vector3.MoveTowards(
                externalWindVelocity,
                Vector3.zero,
                6f * Time.fixedDeltaTime
            );
        }
        windAppliedThisStep = false;

        if (isBoosting)
        {
            DrainBoost(
                drainRate * Time.fixedDeltaTime
            );
        }
    }

    // Vertical movement and mouse altitude control
    private void HandleVerticalMovement()
    {
        Vector3 velocity = rb.linearVelocity;

        float altitudeInput;

        // Keyboard takes priority
        if (verticalInput != 0f)
        {
            altitudeInput = verticalInput;
        }
        else
        {
            altitudeInput = enableMouseControl && maxMouseTilt > 0f
                ? Mathf.Clamp(-currentMousePitch / maxMouseTilt, -1f, 1f)
                : 0f;
        }

        float targetVerticalSpeed =
            altitudeInput * verticalSpeed;

        if (isEasyMode)
        {
            // Easy Mode: automatic hovering
            rb.useGravity = false;

            float smoothness =
                verticalInput != 0f
                    ? verticalSmoothness
                    : mouseAltitudeSmoothness;

            velocity.y = Mathf.MoveTowards(
                velocity.y,
                targetVerticalSpeed,
                smoothness * Time.fixedDeltaTime
            );

            // Prevent unwanted vertical movement
            if (Mathf.Abs(altitudeInput) < 0.01f &&
                Mathf.Abs(velocity.y) < 0.05f)
            {
                velocity.y = 0f;
            }
        }
        else
        {
            // Hard Mode: only Space/Ctrl disables gravity; releasing throttle lets the drone drop naturally
            if (verticalInput != 0f)
            {
                rb.useGravity = false;

                velocity.y = Mathf.MoveTowards(
                    velocity.y,
                    verticalInput * verticalSpeed,
                    verticalSmoothness * Time.fixedDeltaTime
                );
            }
            else
            {
                // Gravity affects the drone
                rb.useGravity = true;
            }
        }

        rb.linearVelocity = velocity;
    }

    // Mouse and keyboard rotation
    private void HandleRotation()
    {
        // Mouse takes priority when turning
        if (mouseYawActive)
        {
            currentRotationSpeed = 0f;

            Quaternion mouseRotation =
                rb.rotation * Quaternion.Euler(
                    0f,
                    pendingMouseYaw,
                    0f
                );

            rb.MoveRotation(mouseRotation);

            pendingMouseYaw = 0f;
            mouseYawActive = false;

            return;
        }

        // Smooth keyboard rotation
        float targetRotationSpeed =
            rotationInput * rotationSpeed;

        if (!isEasyMode)
        {
            targetRotationSpeed *= 1.3f;
        }

        currentRotationSpeed = Mathf.Lerp(
            currentRotationSpeed,
            targetRotationSpeed,
            rotationSmoothness * Time.fixedDeltaTime
        );

        if (Mathf.Abs(currentRotationSpeed) < 0.05f)
        {
            currentRotationSpeed = 0f;
        }

        float rotationAmount =
            currentRotationSpeed * Time.fixedDeltaTime;

        Quaternion newRotation =
            rb.rotation * Quaternion.Euler(
                0f,
                rotationAmount,
                0f
            );

        rb.MoveRotation(newRotation);
    }

    // Visual drone tilt and nose movement
    private void HandleTilt()
    {
        float delta = Time.fixedDeltaTime;

        currentMousePitch = Mathf.Lerp(
            currentMousePitch,
            mousePitch,
            1f - Mathf.Exp(-altitudeTiltSmoothness * delta)
        );

        if (visualModel == null)
        {
            return;
        }

        float tiltInput = forwardInput;

        if (isBoosting)
        {
            tiltInput = 1f;
        }

        // Keyboard altitude adds a temporary nose tilt without changing mouse pitch.
        float targetAltitudeTilt = -verticalInput * altitudeTilt;

        // Smooth nose movement
        currentAltitudeTilt = Mathf.Lerp(
            currentAltitudeTilt,
            targetAltitudeTilt,
            altitudeTiltSmoothness * delta
        );

        if (isEasyMode)
        {
            // Forward and backward movement
            float targetPitch =
                tiltInput * easyTilt;

            // Left and right banking
            float targetRoll =
                -horizontalInput * easyTilt;

            // Smooth automatic leveling
            pitch = Mathf.Lerp(
                pitch,
                targetPitch,
                levelSpeed * delta
            );

            roll = Mathf.Lerp(
                roll,
                targetRoll,
                levelSpeed * delta
            );
        }
        else
        {
            // Hard Mode keeps stronger WASD tilt, but it remains temporary.
            pitch = Mathf.Lerp(
                pitch,
                tiltInput * hardTilt,
                levelSpeed * delta
            );

            roll -= horizontalInput * 35f * delta;

            roll = Mathf.Clamp(
                roll,
                -hardTilt,
                hardTilt
            );
        }

        // Combine temporary movement tilt with the retained mouse pitch.
        float maximumTilt =
            isEasyMode ? maxMouseTilt : hardTilt;

        float finalPitch = Mathf.Clamp(
            pitch + currentAltitudeTilt + currentMousePitch,
            -maximumTilt,
            maximumTilt
        );

        // Rotate only the visual model
        Quaternion tiltRotation =
            Quaternion.Euler(
                finalPitch,
                0f,
                roll
            );

        visualModel.localRotation =
            tiltRotation * originalRotation;
    }

    // Wind interaction
    public void ApplyWindForce(Vector3 accelerationForce)
    {
        windAppliedThisStep = true;
        float multiplier = isEasyMode ? 0.5f : 1f;
        externalWindVelocity += accelerationForce * multiplier * Time.fixedDeltaTime;
        externalWindVelocity = Vector3.ClampMagnitude(externalWindVelocity, 15f);
    }

    // Collision detection
    private void OnCollisionEnter(Collision collision)
    {
        Debug.Log(
            "Hit: " + collision.gameObject.name +
            " | Tag: " + collision.gameObject.tag
        );

        // Ignore safe landing pads
        if (collision.gameObject.CompareTag("SafePad"))
        {
            return;
        }

        // Handle finish landing pad
        if (collision.gameObject.CompareTag("FinishPad"))
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.TriggerWin();
            }

            return;
        }

        // Trigger game over when hitting an obstacle
        if (GameManager.Instance != null)
        {
            GameManager.Instance.TriggerGameOver();
        }
    }
}
