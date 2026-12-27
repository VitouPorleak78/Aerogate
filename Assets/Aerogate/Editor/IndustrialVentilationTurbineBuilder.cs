using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class IndustrialVentilationTurbineBuilder
{
    private const string PrefabFolder = "Assets/Aerogate/Prefabs/Environment";
    private const string AssetFolder = PrefabFolder + "/IndustrialVentilationTurbine";
    private const string PrefabPath = PrefabFolder + "/IndustrialVentilationTurbine.prefab";
    private const int RingSegments = 80;
    private const float OuterRadius = 6f;
    private const float InnerRadius = 5.05f;
    private const float CenterHeight = 7.2f;

    [MenuItem("Aerogate/Industrial Zone/Generate Ventilation Turbine")]
    public static void Generate()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            Debug.LogError("The turbine requires the project's Universal Render Pipeline/Lit shader.");
            return;
        }

        if (!AssetDatabase.IsValidFolder(AssetFolder))
            AssetDatabase.CreateFolder(PrefabFolder, "IndustrialVentilationTurbine");

        var steel = CreateMaterial(shader, "Gunmetal", new Color32(58, 64, 70, 255), 0.75f, 0.38f);
        var trim = CreateMaterial(shader, "Machined Steel", new Color32(141, 151, 158, 255), 0.8f, 0.48f);
        var silver = CreateMaterial(shader, "Blade Silver", new Color32(173, 182, 187, 255), 0.66f, 0.42f);
        var black = CreateMaterial(shader, "Hazard Black", new Color32(28, 29, 28, 255), 0.12f, 0.28f);
        var yellow = CreateMaterial(shader, "Hazard Yellow", new Color32(246, 184, 29, 255), 0.12f, 0.33f);

        // Profile coordinates are radius and depth. Walk from the inner front edge
        // around the steel cross section so the mesh leaves the opening empty.
        var frameMesh = SaveAsset(BuildLathe("Housing", RingSegments, true, new[]
        {
            new Vector2(InnerRadius, -0.78f), new Vector2(5.19f, -0.95f),
            new Vector2(5.87f, -0.95f), new Vector2(OuterRadius, -0.82f),
            new Vector2(OuterRadius, -0.63f), new Vector2(5.77f, -0.55f),
            new Vector2(5.77f, 0.55f), new Vector2(OuterRadius, 0.63f),
            new Vector2(OuterRadius, 0.82f), new Vector2(5.87f, 0.95f),
            new Vector2(5.19f, 0.95f), new Vector2(InnerRadius, 0.78f)
        }, new[] { 1, 0, 1, 0, 0, 0, 0, 0, 1, 0, 1, 0 }));

        var bandMesh = SaveAsset(BuildHazardBands());
        var bladeMesh = SaveAsset(BuildPrism("Swept Blade", new[]
        {
            new Vector2(0.55f, -0.36f), new Vector2(1.65f, -0.80f),
            new Vector2(3.55f, -0.87f), new Vector2(4.65f, -0.57f),
            new Vector2(4.87f, -0.20f), new Vector2(4.80f, 0.18f),
            new Vector2(4.49f, 0.49f), new Vector2(2.70f, 0.66f),
            new Vector2(0.70f, 0.34f)
        }, 0.20f, 0.36f));

        var hubMesh = SaveAsset(BuildLathe("Motor Hub", 24, false, new[]
        {
            new Vector2(0f, -0.68f), new Vector2(0.54f, -0.68f),
            new Vector2(0.96f, -0.48f), new Vector2(1.12f, -0.22f),
            new Vector2(1.12f, 0.25f), new Vector2(0.89f, 0.58f),
            new Vector2(0f, 0.58f)
        }, new[] { 0, 1, 0, 0, 1, 0 }));

        var boltMesh = SaveAsset(BuildLathe("Hex Bolt", 6, false, new[]
        {
            new Vector2(0f, -0.10f), new Vector2(0.07f, -0.10f),
            new Vector2(0.10f, -0.07f), new Vector2(0.10f, 0.02f),
            new Vector2(0f, 0.02f)
        }, new[] { 0, 0, 0, 0 }));

        var baseMesh = SaveAsset(BuildPrism("Base Plate", new[]
        {
            new Vector2(-4.65f, 0f), new Vector2(4.65f, 0f),
            new Vector2(4.85f, 0.12f), new Vector2(4.85f, 0.28f),
            new Vector2(4.65f, 0.40f), new Vector2(-4.65f, 0.40f),
            new Vector2(-4.85f, 0.28f), new Vector2(-4.85f, 0.12f)
        }, 3.15f));
        var legMesh = SaveAsset(BuildPrism("Support Leg", new[]
        {
            new Vector2(-0.65f, 0.32f), new Vector2(0.65f, 0.32f),
            new Vector2(0.48f, 2.63f), new Vector2(0.29f, 2.99f),
            new Vector2(-0.42f, 2.99f), new Vector2(-0.58f, 2.60f)
        }, 1.48f));

        // Assemble outside the map the user currently has open.
        Scene preview = EditorSceneManager.NewPreviewScene();
        try
        {
            var root = new GameObject("IndustrialVentilationTurbine");
            SceneManager.MoveGameObjectToScene(root, preview);
            var center = Vector3.up * CenterHeight;

            var housing = AddMesh(root.transform, "Steel Housing", frameMesh, steel, trim);
            housing.transform.localPosition = center;
            AddMeshCollider(housing, frameMesh, false);
            AddMesh(housing.transform, "Hazard Stripes", bandMesh, black, yellow);
            AddBoltCircle(housing.transform, "Flange Bolts", boltMesh, trim, 20, 5.87f, -0.95f);
            AddBoltCircle(housing.transform, "Rear Flange Bolts", boltMesh, trim, 20, 5.87f, 0.95f);

            var supports = AddObject(root.transform, "Supports");
            var basePlate = AddMesh(supports.transform, "Base Plate", baseMesh, steel, trim);
            AddMeshCollider(basePlate, baseMesh, true);
            foreach (int side in new[] { -1, 1 })
            {
                var leg = AddMesh(supports.transform, side < 0 ? "Left Leg" : "Right Leg", legMesh, steel, trim);
                leg.transform.localPosition = Vector3.right * (side * 3.48f);
                AddMeshCollider(leg, legMesh, true);

                foreach (int end in new[] { -1, 1 })
                {
                    var anchor = AddMesh(basePlate.transform, "Anchor Bolt", boltMesh, trim);
                    anchor.transform.localPosition = new Vector3(side * 3.84f, 0.40f, end * 1.20f);
                    anchor.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                    anchor.transform.localScale = Vector3.one * 1.5f;
                }
            }

            var rotor = AddObject(root.transform, "Rotor");
            rotor.transform.localPosition = center;
            var body = rotor.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            rotor.AddComponent<TurbineController>();

            var hub = AddMesh(rotor.transform, "Motor Hub", hubMesh, steel, trim);
            AddMeshCollider(hub, hubMesh, true);
            AddBoltCircle(hub.transform, "Hub Bolts", boltMesh, trim, 6, 0.39f, -0.68f);
            for (int i = 0; i < 4; i++)
            {
                var blade = AddMesh(rotor.transform, $"Blade {i + 1}", bladeMesh, silver, trim);
                blade.transform.localRotation = Quaternion.AngleAxis(i * 90f, Vector3.forward);
                AddMeshCollider(blade, bladeMesh, true);
            }

            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath, out bool saved);
            if (!saved)
                throw new System.InvalidOperationException($"Could not save {PrefabPath}.");
            AssetDatabase.SaveAssets();
            Debug.Log($"Generated {PrefabPath}");
        }
        finally
        {
            EditorSceneManager.ClosePreviewScene(preview);
        }
    }

    private static GameObject AddObject(Transform parent, string name)
    {
        var child = new GameObject(name);
        SceneManager.MoveGameObjectToScene(child, parent.gameObject.scene);
        child.transform.SetParent(parent, false);
        return child;
    }

    private static GameObject AddMesh(Transform parent, string name, Mesh mesh, params Material[] materials)
    {
        var child = AddObject(parent, name);
        child.AddComponent<MeshFilter>().sharedMesh = mesh;
        child.AddComponent<MeshRenderer>().sharedMaterials = materials;
        return child;
    }

    private static void AddMeshCollider(GameObject part, Mesh mesh, bool convex)
    {
        var collider = part.AddComponent<MeshCollider>();
        collider.convex = convex;
        collider.sharedMesh = mesh;
    }

    private static void AddBoltCircle(Transform parent, string name, Mesh mesh, Material material,
        int count, float radius, float depth)
    {
        var bolts = AddObject(parent, name);
        for (int i = 0; i < count; i++)
        {
            float angle = 2f * Mathf.PI * i / count;
            var bolt = AddMesh(bolts.transform, $"Bolt {i + 1:00}", mesh, material);
            bolt.transform.localPosition = Polar(radius, angle, depth);
            bolt.transform.localRotation = Quaternion.Euler(0f, depth > 0f ? 180f : 0f,
                angle * Mathf.Rad2Deg);
        }
    }

    private static Material CreateMaterial(Shader shader, string name, Color color, float metal, float smoothness)
    {
        var material = new Material(shader) { name = name };
        material.SetColor("_BaseColor", color);
        material.SetFloat("_Metallic", metal);
        material.SetFloat("_Smoothness", smoothness);
        return SaveAsset(material, ".mat");
    }

    private static T SaveAsset<T>(T asset, string extension = ".asset") where T : Object
    {
        string path = $"{AssetFolder}/{asset.name}{extension}";
        var existing = AssetDatabase.LoadAssetAtPath<T>(path);
        if (existing == null)
        {
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        EditorUtility.CopySerialized(asset, existing);
        EditorUtility.SetDirty(existing);
        Object.DestroyImmediate(asset);
        return existing;
    }

    private static Mesh BuildLathe(string name, int segments, bool closed, Vector2[] profile, int[] materials)
    {
        var mesh = new MeshBuilder(System.Array.IndexOf(materials, 1) < 0 ? 1 : 2);
        int strips = closed ? profile.Length : profile.Length - 1;
        for (int strip = 0; strip < strips; strip++)
        {
            Vector2 a = profile[strip];
            Vector2 b = profile[(strip + 1) % profile.Length];
            for (int segment = 0; segment < segments; segment++)
            {
                float start = 2f * Mathf.PI * segment / segments;
                float end = 2f * Mathf.PI * ((segment + 1) % segments) / segments;
                Vector3 a0 = Polar(a.x, start, a.y);
                Vector3 a1 = Polar(a.x, end, a.y);
                Vector3 b0 = Polar(b.x, start, b.y);
                Vector3 b1 = Polar(b.x, end, b.y);
                if (a.x == 0f)
                    mesh.Triangle(a0, b1, b0, materials[strip]);
                else if (b.x == 0f)
                    mesh.Triangle(a0, a1, b0, materials[strip]);
                else
                    mesh.Quad(a0, a1, b1, b0, materials[strip]);
            }
        }
        return mesh.Build(name);
    }

    private static Mesh BuildHazardBands()
    {
        var mesh = new MeshBuilder(2);
        const float inner = 5.30f;
        const float outer = 5.73f;
        const float depth = 0.953f;
        float step = 2f * Mathf.PI / RingSegments;
        for (int i = 0; i < RingSegments; i++)
        {
            float start = i * step;
            float end = ((i + 1) % RingSegments) * step;
            int material = (i / 2) % 2;
            mesh.Quad(Polar(inner, start, -depth), Polar(inner, end, -depth),
                Polar(outer, end + step, -depth), Polar(outer, start + step, -depth), material);
            mesh.Quad(Polar(inner, end, depth), Polar(inner, start, depth),
                Polar(outer, start - step, depth), Polar(outer, end - step, depth), material);
        }
        return mesh.Build("Hazard Bands");
    }

    private static Vector3 Polar(float radius, float angle, float depth)
    {
        return new Vector3(radius * Mathf.Cos(angle), radius * Mathf.Sin(angle), depth);
    }

    // Extrude a convex counterclockwise outline. Pitch shifts both blade faces
    // along Z across the width, giving them a metallic highlight at an angle.
    private static Mesh BuildPrism(string name, Vector2[] outline, float depth, float pitch = 0f)
    {
        var mesh = new MeshBuilder(2);
        var front = new Vector3[outline.Length];
        var back = new Vector3[outline.Length];
        for (int i = 0; i < outline.Length; i++)
        {
            Vector2 point = outline[i];
            front[i] = new Vector3(point.x, point.y, point.y * pitch - depth / 2f);
            back[i] = front[i] + Vector3.forward * depth;
        }
        for (int i = 1; i < outline.Length - 1; i++)
        {
            mesh.Triangle(front[0], front[i + 1], front[i], 0);
            mesh.Triangle(back[0], back[i], back[i + 1], 0);
        }
        for (int i = 0; i < outline.Length; i++)
        {
            int next = (i + 1) % outline.Length;
            mesh.Quad(front[i], front[next], back[next], back[i], 1);
        }
        return mesh.Build(name);
    }

    private sealed class MeshBuilder
    {
        private readonly List<Vector3> vertices = new();
        private readonly List<int>[] triangles;

        public MeshBuilder(int materialCount)
        {
            triangles = new List<int>[materialCount];
            for (int i = 0; i < materialCount; i++)
                triangles[i] = new List<int>();
        }

        public void Triangle(Vector3 a, Vector3 b, Vector3 c, int material)
        {
            int first = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            triangles[material].AddRange(new[] { first, first + 1, first + 2 });
        }

        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int material)
        {
            int first = vertices.Count;
            vertices.Add(a);
            vertices.Add(b);
            vertices.Add(c);
            vertices.Add(d);
            triangles[material].AddRange(new[] { first, first + 1, first + 2, first, first + 2, first + 3 });
        }

        public Mesh Build(string name)
        {
            var mesh = new Mesh { name = name, subMeshCount = triangles.Length };
            mesh.SetVertices(vertices);
            for (int i = 0; i < triangles.Length; i++)
                mesh.SetTriangles(triangles[i], i);
            mesh.RecalculateNormals();
            return mesh;
        }
    }
}
