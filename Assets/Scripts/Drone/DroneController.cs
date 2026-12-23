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
    public float acceleration = 4f;
    public float braking = 7f;
    public float verticalSmoothness = 8f;
    public float rotationSmoothness = 5f;

    [Header("Mouse Control")]
    public bool enableMouseControl = true;
    public float mouseSensitivity = 2.0f;
    public float maxMouseTilt = 20f;
    public bool invertMouseY = false;

    [Header("Camera View (FPV / TPV)")]
    public Transform cameraTransform;
    public Transform fpvCameraAnchor;
    public Vector3 fpvLocalPosition = new Vector3(0f, 0.25f, 0.65f);
    public Vector3 fpvLocalEulerAngles = Vector3.zero;
    public float cameraSwitchSpeed = 10f;

    [Header("Flight Mode")]
    [SerializeField] private bool isEasyMode = true;

    [Header("Drone Physics Preset")]
    [SerializeField] private int dronePreset = 0;

    [Header("Drone Tilt")]
    public Transform visualModel;
    public float easyTilt = 8f;
    public float hardTilt = 20f;
    public float levelSpeed = 5f;

    [Header("Turbo Boost")]
    [SerializeField] private float boostEnergy = 100f;
    [SerializeField] private bool isBoosting;

    public float boostMultiplier = 1.6f;
    public float drainRate = 20f;

    private const float maxBoostEnergy = 100f;

    private float speedMultiplier = 1f;
    private Rigidbody rb;

    private float horizontalInput;
    private float forwardInput;
    private float verticalInput;
    private float rotationInput;

    private float currentRotationSpeed;
    private float pendingMouseYaw;
    private float mousePitch;
    private float pitch;
    private float roll;

    private bool isFPV;
    private Vector3 tpvLocalPosition;
    private Quaternion tpvLocalRotation;

    private bool boostInput;

    private Quaternion originalRotation;

    // Physics settings for each preset
    private struct DroneProfile
    {
        public float speed;
        public float vertical;
        public float rotation;
        public float acceleration;
        public float braking;
        public float mass;
        public float damping;

        public DroneProfile(
            float speed,
            float vertical,
            float rotation,
            float acceleration,
            float braking,
            float mass,
            float damping)
        {
            this.speed = speed;
            this.vertical = vertical;
            this.rotation = rotation;
            this.acceleration = acceleration;
            this.braking = braking;
            this.mass = mass;
            this.damping = damping;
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

        mouseSensitivity = PlayerPrefs.GetFloat("MouseSensitivity", 2.0f);
        speedMultiplier = PlayerPrefs.GetFloat("DroneSpeedMultiplier", 1.0f);

        rb.useGravity = false;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        boostEnergy = maxBoostEnergy;
        isBoosting = false;

        if (visualModel == null)
        {
            visualModel = transform.Find("VisualModel");
        }

        if (visualModel != null)
        {
            originalRotation = visualModel.localRotation;
        }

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
            GameManager.Instance.CurrentState != GameManager.GameState.Playing)
        {
            return false;
        }

        return true;
    }

    private void LockCursor()
    {
        if (Cursor.lockState != CursorLockMode.Locked || Cursor.visible)
        {
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
    }

    private void UnlockCursor()
    {
        if (Cursor.lockState != CursorLockMode.None || !Cursor.visible)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    // AG-5: Load difficulty from Main Menu / Settings
    public void LoadDifficulty()
    {
        int difficulty = PlayerPrefs.GetInt("DifficultyMode", 0);
        SetDifficultyMode(difficulty != 1);
    }

    public void SetDifficultyMode(bool easy)
    {
        isEasyMode = easy;
        Debug.Log(isEasyMode ? "Easy Mode activated" : "Hard Mode activated");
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
        int savedPreset = PlayerPrefs.GetInt("DronePreset", 0);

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
                    3f,
                    2f,
                    45f,
                    2.5f,
                    9f,
                    2.5f,
                    0.5f
                );

                Debug.Log("Heavy / Stable preset activated");
                break;

            case 2:
                // Agile Racing
                dronePreset = 2;

                profile = new DroneProfile(
                    6f,
                    3.5f,
                    85f,
                    7f,
                    6f,
                    1f,
                    0.1f
                );

                Debug.Log("Agile Racing preset activated");
                break;

            default:
                // Balanced
                dronePreset = 0;

                profile = new DroneProfile(
                    4f,
                    2.5f,
                    60f,
                    4f,
                    7f,
                    1.5f,
                    0f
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
            pendingMouseYaw = 0f;

            UnlockCursor();
            return;
        }

        if (enableMouseControl)
        {
            LockCursor();

            float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
            float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

            pendingMouseYaw += mouseX;

            float pitchDelta = invertMouseY ? mouseY : -mouseY;
            mousePitch = Mathf.Clamp(
                mousePitch + pitchDelta,
                -maxMouseTilt,
                maxMouseTilt
            );
        }
        else
        {
            UnlockCursor();
        }

        // Toggle FPV / TPV camera with Tab
        if (Input.GetKeyDown(KeyCode.Tab))
        {
            isFPV = !isFPV;
        }

        // Horizontal movement
        horizontalInput = Input.GetAxisRaw("Horizontal");
        forwardInput = Input.GetAxisRaw("Vertical");

        // Ascend and descend
        verticalInput = 0f;

        if (Input.GetKey(KeyCode.Space))
        {
            verticalInput = 1f;
        }
        else if (Input.GetKey(KeyCode.LeftControl))
        {
            verticalInput = -1f;
        }

        // Rotation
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
        boostInput = Input.GetKey(KeyCode.LeftShift);

#if UNITY_EDITOR
        // Preset shortcuts for testing in Unity Editor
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
                targetPos = fpvCameraAnchor.localPosition;
                targetRot = fpvCameraAnchor.localRotation;
            }
            else
            {
                targetPos = fpvLocalPosition;
                targetRot = Quaternion.Euler(fpvLocalEulerAngles);
            }
        }

        float t = 1f - Mathf.Exp(-cameraSwitchSpeed * Time.unscaledDeltaTime);
        cameraTransform.localPosition = Vector3.Lerp(cameraTransform.localPosition, targetPos, t);
        cameraTransform.localRotation = Quaternion.Slerp(cameraTransform.localRotation, targetRot, t);
    }

    // AG-6: Check whether Turbo Boost is available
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

    // AG-6: Reduce energy during boost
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

        float currentSpeed = moveSpeed * speedMultiplier;

        // Apply forward Turbo Boost
        if (isBoosting)
        {
            direction.z = 1f;
            currentSpeed = moveSpeed * speedMultiplier * boostMultiplier;
        }

        direction = Vector3.ClampMagnitude(direction, 1f);

        Vector3 targetMovement =
            rb.rotation * direction * currentSpeed;

        Vector3 velocity = rb.linearVelocity;

        Vector3 currentMovement = new Vector3(
            velocity.x,
            0f,
            velocity.z
        );

        float movementRate;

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

        velocity.x = currentMovement.x;
        velocity.z = currentMovement.z;

        rb.linearVelocity = velocity;

        if (isBoosting)
        {
            DrainBoost(drainRate * Time.fixedDeltaTime);
        }
    }

    // Vertical movement and auto-hover
    private void HandleVerticalMovement()
    {
        Vector3 velocity = rb.linearVelocity;

        if (isEasyMode)
        {
            rb.useGravity = false;

            float targetHeightSpeed =
                verticalInput * verticalSpeed;

            velocity.y = Mathf.MoveTowards(
                velocity.y,
                targetHeightSpeed,
                verticalSmoothness * Time.fixedDeltaTime
            );
        }
        else
        {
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
                rb.useGravity = true;
            }
        }

        rb.linearVelocity = velocity;
    }

    // Smooth Q and E rotation
    private void HandleRotation()
    {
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
            currentRotationSpeed * Time.fixedDeltaTime + pendingMouseYaw;
        pendingMouseYaw = 0f;

        Quaternion newRotation =
            rb.rotation * Quaternion.Euler(
                0f,
                rotationAmount,
                0f
            );

        rb.MoveRotation(newRotation);
    }

    // Drone tilt and automatic leveling
    private void HandleTilt()
    {
        if (visualModel == null)
        {
            return;
        }

        float delta = Time.fixedDeltaTime;

        float tiltInput = forwardInput;

        if (isBoosting)
        {
            tiltInput = 1f;
        }

        if (isEasyMode)
        {
            if (Mathf.Abs(Input.GetAxis("Mouse Y")) < 0.01f)
            {
                mousePitch = Mathf.Lerp(mousePitch, 0f, levelSpeed * delta);
            }

            float targetPitch = Mathf.Clamp(
                tiltInput * easyTilt + mousePitch,
                -maxMouseTilt,
                maxMouseTilt
            );

            pitch = Mathf.Lerp(
                pitch,
                targetPitch,
                levelSpeed * delta
            );

            roll = Mathf.Lerp(
                roll,
                -horizontalInput * easyTilt,
                levelSpeed * delta
            );
        }
        else
        {
            pitch += tiltInput * 35f * delta;
            roll -= horizontalInput * 35f * delta;

            pitch = Mathf.Clamp(
                pitch + mousePitch * delta * 5f,
                -hardTilt,
                hardTilt
            );

            roll = Mathf.Clamp(
                roll,
                -hardTilt,
                hardTilt
            );
        }

        Quaternion tiltRotation =
            Quaternion.Euler(pitch, 0f, roll);

        visualModel.localRotation =
            tiltRotation * originalRotation;
    }

    // Wind interaction for Pisoth
    public void ApplyWindForce(Vector3 force)
    {
        if (isEasyMode)
        {
            force = force * 0.5f;
        }

        rb.AddForce(force, ForceMode.Force);
    }

    // Existing collision detection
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

        // Trigger game over
        if (GameManager.Instance != null)
        {
            GameManager.Instance.TriggerGameOver();
        }
    }
}