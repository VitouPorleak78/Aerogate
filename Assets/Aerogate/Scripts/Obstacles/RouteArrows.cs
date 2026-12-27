using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
public sealed class RouteArrows : MonoBehaviour
{
    [SerializeField] private Vector3[] waypoints;
    [SerializeField, Min(1f)] private float spacing = 3.6f;
    private Mesh trace;

    private void Awake()
    {
        var vertices = new List<Vector3>();
        var triangles = new List<int>();
        for (int i = 1; i < waypoints.Length; i++)
        {
            Vector3 start = waypoints[i - 1];
            Vector3 segment = waypoints[i] - start;
            int count = Mathf.Max(1, Mathf.RoundToInt(segment.magnitude / spacing));
            Vector3 forward = segment.normalized;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            for (int j = 0; j < count; j++)
            {
                Vector3 center = start + segment * ((j + 0.5f) / count);
                AddArrow(vertices, triangles, center, forward, right);
            }
        }

        trace = new Mesh { name = "Flight route" };
        trace.SetVertices(vertices);
        trace.SetTriangles(triangles, 0);
        trace.RecalculateNormals();
        GetComponent<MeshFilter>().sharedMesh = trace;
    }

    private static void AddArrow(List<Vector3> vertices, List<int> triangles,
        Vector3 center, Vector3 forward, Vector3 right)
    {
        int first = vertices.Count;
        vertices.Add(center + forward * 0.85f);
        vertices.Add(center + right * 0.72f - forward * 0.12f);
        vertices.Add(center + right * 0.2f - forward * 0.12f);
        vertices.Add(center + right * 0.2f - forward * 0.78f);
        vertices.Add(center - right * 0.2f - forward * 0.78f);
        vertices.Add(center - right * 0.2f - forward * 0.12f);
        vertices.Add(center - right * 0.72f - forward * 0.12f);
        triangles.AddRange(new[] { first, first + 1, first + 6,
            first + 2, first + 3, first + 4, first + 2, first + 4, first + 5 });
    }

    private void OnDestroy()
    {
        if (trace != null)
            Destroy(trace);
    }
}
