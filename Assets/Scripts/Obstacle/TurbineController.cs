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

    private Rigidbody rotor;

    private void Awake()
    {
        rotor = GetComponent<Rigidbody>();
    }

    private void FixedUpdate()
    {
        float sign = direction == RotationDirection.Clockwise ? -1f : 1f;
        float degrees = Mathf.Max(0f, rpm) * 6f * sign * Time.fixedDeltaTime;
        rotor.MoveRotation(rotor.rotation * Quaternion.AngleAxis(degrees, Vector3.forward));
    }
}
