using UnityEngine;

public sealed class FreeFlightMap : MonoBehaviour
{
    [SerializeField] private Transform map;
    [SerializeField] private Rigidbody drone;
    [SerializeField] private Transform spawnPoint;
    [SerializeField] private Material grid;

    private void Awake()
    {
        // The prototype uses Built-in materials and ships with only two mesh colliders.
        foreach (var surface in map.GetComponentsInChildren<MeshFilter>())
        {
            surface.GetComponent<MeshRenderer>().sharedMaterial = grid;
            if (!surface.TryGetComponent<Collider>(out _))
                surface.gameObject.AddComponent<MeshCollider>().sharedMesh = surface.sharedMesh;
        }

        drone.position = spawnPoint.position;
        drone.rotation = spawnPoint.rotation;
        drone.linearVelocity = Vector3.zero;
        drone.angularVelocity = Vector3.zero;
    }
}
