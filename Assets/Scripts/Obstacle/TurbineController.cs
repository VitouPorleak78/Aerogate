using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Rigidbody))]
public class TurbineController : MonoBehaviour
{
    public enum RotationDirection
    {
        Clockwise,
        Counterclockwise
    }

    [SerializeField, Min(0f), Tooltip("Rotor speed in revolutions per minute.")]
    private float rpm = 10f;

    [SerializeField, Tooltip("Direction as seen from the front (the prefab's local -Z side).")]
    private RotationDirection direction = RotationDirection.Clockwise;

    [Header("Wind Blow Settings")]
    [SerializeField] private bool enableWind = true;
    [SerializeField, Min(0f)] private float windStrength = 25f;
    [SerializeField, Min(1f)] private float windLength = 25f;
    [SerializeField, Min(0.5f)] private float windRadius = 5.2f;
    [SerializeField, Tooltip("If true, blows out the front (-Z). If false, blows out the back (+Z).")]
    private bool blowOutFront = true;
    [SerializeField] private bool showWindParticles = true;

    private Rigidbody rotor;
    private Transform windAnchor;

    private void Awake()
    {
        rotor = GetComponent<Rigidbody>();
    }

    private void Start()
    {
        if (enableWind)
        {
            SetupWindZone();
        }
    }

    private void FixedUpdate()
    {
        float sign = direction == RotationDirection.Clockwise ? -1f : 1f;
        float degrees = Mathf.Max(0f, rpm) * 6f * sign * Time.fixedDeltaTime;
        rotor.MoveRotation(rotor.rotation * Quaternion.AngleAxis(degrees, Vector3.forward));
    }

    private void SetupWindZone()
    {
        // Attach to non-rotating parent so the wind box and particles don't spin with the blades
        Transform host = transform.parent != null ? transform.parent : transform;
        Vector3 localBlowDir = blowOutFront ? Vector3.back : Vector3.forward;

        GameObject windObj = new GameObject("TurbineWindZone");
        windAnchor = windObj.transform;
        windAnchor.SetParent(host, false);
        windAnchor.localPosition = transform.localPosition;
        windAnchor.localRotation = Quaternion.LookRotation(localBlowDir, Vector3.up);

        BoxCollider box = windObj.AddComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(windRadius * 2f, windRadius * 2f, windLength);
        box.center = new Vector3(0f, 0f, windLength * 0.5f);

        TurbineWindZone zone = windObj.AddComponent<TurbineWindZone>();
        zone.Initialize(windStrength, windLength);

        if (showWindParticles)
        {
            CreateWindParticles(windObj);
        }
    }

    private void CreateWindParticles(GameObject windObj)
    {
        ParticleSystem ps = windObj.AddComponent<ParticleSystem>();
        var main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.simulationSpace = ParticleSystemSimulationSpace.Local;
        main.startSpeed = Mathf.Max(8f, windStrength * 0.6f);
        main.startLifetime = windLength / main.startSpeed.constant;
        main.startSize = 0.14f;
        main.startColor = new Color(0.75f, 0.92f, 1f, 0.45f);
        main.maxParticles = 180;

        var emission = ps.emission;
        emission.rateOverTime = 45f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(windRadius * 1.5f, windRadius * 1.5f, 0.2f);
        shape.position = new Vector3(0f, 0f, 0.5f);

        ParticleSystemRenderer renderer = windObj.GetComponent<ParticleSystemRenderer>();
        if (renderer != null)
        {
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 6f;
            renderer.velocityScale = 0.12f;

            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            if (shader != null)
            {
                Material mat = new Material(shader);
                mat.color = new Color(0.8f, 0.95f, 1f, 0.45f);
                renderer.sharedMaterial = mat;
            }
        }
    }

    private void OnDrawGizmosSelected()
    {
        if (!enableWind) return;

        Transform host = transform.parent != null ? transform.parent : transform;
        Vector3 localDir = blowOutFront ? Vector3.back : Vector3.forward;
        Vector3 worldDir = host.TransformDirection(localDir).normalized;
        Vector3 origin = transform.position;

        Gizmos.color = new Color(0.2f, 0.85f, 1f, 0.35f);
        Matrix4x4 oldMatrix = Gizmos.matrix;
        Gizmos.matrix = Matrix4x4.TRS(
            origin + worldDir * (windLength * 0.5f),
            Quaternion.LookRotation(worldDir, host.up),
            Vector3.one
        );
        Gizmos.DrawWireCube(Vector3.zero, new Vector3(windRadius * 2f, windRadius * 2f, windLength));
        Gizmos.matrix = oldMatrix;

        Gizmos.color = Color.cyan;
        Gizmos.DrawRay(origin, worldDir * Mathf.Min(windLength, 8f));
    }
}

public class TurbineWindZone : MonoBehaviour
{
    private float strength;
    private float length;

    public void Initialize(float windStrength, float windLength)
    {
        strength = windStrength;
        length = Mathf.Max(1f, windLength);
    }

    private void OnTriggerStay(Collider other)
    {
        DroneController drone = other.GetComponentInParent<DroneController>();
        if (drone == null) return;

        // Taper force slightly with distance from the turbine face
        float dist = Mathf.Clamp(transform.InverseTransformPoint(drone.transform.position).z, 0f, length);
        float falloff = Mathf.Lerp(1f, 0.35f, dist / length);

        Vector3 worldForce = transform.forward * (strength * falloff);
        drone.ApplyWindForce(worldForce);
    }
}
