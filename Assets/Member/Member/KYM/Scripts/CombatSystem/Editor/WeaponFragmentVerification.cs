using System;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace KYM.CombatSystem.Editor
{
    public static class WeaponFragmentVerification
    {
        [MenuItem("Tools/KYM/Verify Weapon Fragments")]
        public static void Run()
        {
            var root = new GameObject("Weapon verification") { hideFlags = HideFlags.HideAndDontSave };
            var texture = new Texture2D(32, 32);
            var source = Sprite.Create(texture, new Rect(8, 8, 16, 8), new Vector2(0.25f, 0.75f), 16f,
                0, SpriteMeshType.FullRect);
            var target = Sprite.Create(texture, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 32f,
                0, SpriteMeshType.FullRect);
            var data = ScriptableObject.CreateInstance<WeaponDataSO>();
            try
            {
                // A packed sub-rectangle and an asymmetric pivot exercise UV clipping.
                texture.Apply(false, true);
                var serializedData = new SerializedObject(data);
                serializedData.FindProperty("_sprite").objectReferenceValue = target;
                serializedData.ApplyModifiedPropertiesWithoutUndo();
                var renderer = root.AddComponent<SpriteRenderer>();
                renderer.sprite = source;
                var module = root.AddComponent<WeaponFragmentModule>();
                var settings = new SerializedObject(module);
                settings.FindProperty("_fragmentMaterial").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Material>(
                    "Assets/Member/Member/KYM/01.Graphics/Materials/WeaponFragments.mat");
                settings.ApplyModifiedPropertiesWithoutUndo();
                module.Initialize(null);
                module.Prewarm(data);
                Require(root.GetComponentsInChildren<MeshFilter>(true).Length == 4, "Prewarm should build both roles once per sprite.");

                for (int flip = 0; flip < 4; flip++)
                {
                    renderer.sprite = source;
                    renderer.flipX = (flip & 1) != 0;
                    renderer.flipY = (flip & 2) != 0;
                    renderer.sortingOrder = 12;
                    Require(module.BeginTransition(data), "Transition did not start.");
                    var filters = root.GetComponentsInChildren<MeshFilter>();
                    Require(filters.Length == 2, "Expected two combined meshes.");
                    VerifyShape(filters[0].sharedMesh, source, renderer);
                    Require(renderer.forceRenderingOff, "Original sprite must be hidden.");
                    module.SetProgress(0.375f);
                    foreach (MeshFilter filter in filters)
                    {
                        Require(filter.GetComponent<MeshRenderer>().sortingOrder == 12, "Sorting order was lost.");
                        foreach (Color color in filter.sharedMesh.colors)
                            Require(Mathf.Abs(color.a - 0.5f) < 0.001f, "Midpoint crossfade is incorrect.");
                        foreach (Vector3 position in filter.sharedMesh.vertices)
                            Require(!float.IsNaN(position.x) && !float.IsNaN(position.y), "Non-finite fragment position.");
                    }
                    module.SetProgress(1f);
                    VerifyShape(filters[1].sharedMesh, target, renderer);
                    module.Show(data);
                    Require(!renderer.forceRenderingOff, "Original visibility was not restored.");
                    Require(root.GetComponentsInChildren<MeshFilter>().Length == 0, "Fragment meshes leaked.");
                    Require(renderer.sprite == target, "Target sprite was not committed.");

                    // The next change with the same geometry must reuse the native meshes.
                    Mesh outgoingMesh = filters[0].sharedMesh;
                    Mesh incomingMesh = filters[1].sharedMesh;
                    renderer.sprite = source;
                    Require(module.BeginTransition(data), "Cached transition did not start.");
                    var reused = root.GetComponentsInChildren<MeshFilter>();
                    Require(reused[0].sharedMesh == outgoingMesh && reused[1].sharedMesh == incomingMesh,
                        "A repeated change rebuilt its meshes.");
                    Vector3 restingVertex = reused[0].sharedMesh.vertices[0];
                    module.SetProgress(0.01f);
                    Require((reused[0].sharedMesh.vertices[0] - restingVertex).sqrMagnitude > 0.000001f,
                        "Fragment motion did not start promptly.");
                    module.Show(data);
                    Require(root.GetComponentsInChildren<MeshFilter>(true).Length == 4, "Cache grew after a repeated change.");
                }

                renderer.forceRenderingOff = true;
                Require(module.BeginTransition(data), "Hidden transition did not start.");
                module.SetProgress(0.5f);
                foreach (MeshRenderer fragment in root.GetComponentsInChildren<MeshRenderer>())
                    Require(!fragment.enabled, "Hidden source produced visible fragments.");
                module.Show(data);
                Require(renderer.forceRenderingOff, "Pre-existing visibility state was lost.");
                var shader = AssetDatabase.LoadAssetAtPath<Shader>(
                    "Assets/Member/Member/KYM/01.Graphics/Shaders/WeaponFragments.shader");
                Require(shader != null && !ShaderUtil.ShaderHasError(shader), "Fragment shader has errors.");
                // Changing the grid must replace just the affected cached geometry.
                settings.Update();
                settings.FindProperty("_columns").intValue = 5;
                settings.ApplyModifiedPropertiesWithoutUndo();
                module.Prewarm(data);
                Require(root.GetComponentsInChildren<MeshFilter>(true).Length == 4, "Grid invalidation leaked cached objects.");
                Debug.Log("WEAPON_FRAGMENT_VERIFICATION_PASSED: clipping, area, UVs, pivots, flips, crossfade, sorting, visibility, cache reuse, invalidation and non-readable textures.");
            }
            finally
            {
                Object.DestroyImmediate(root);
                Object.DestroyImmediate(data);
                Object.DestroyImmediate(source);
                Object.DestroyImmediate(target);
                Object.DestroyImmediate(texture);
            }
        }

        private static void VerifyShape(Mesh mesh, Sprite sprite, SpriteRenderer renderer)
        {
            float area = 0f;
            Vector3[] vertices = mesh.vertices;
            int[] triangles = mesh.triangles;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                Vector3 a = vertices[triangles[i]];
                Vector3 b = vertices[triangles[i + 1]];
                Vector3 c = vertices[triangles[i + 2]];
                area += Vector3.Cross(b - a, c - a).magnitude * 0.5f;
            }
            float expectedArea = sprite.rect.width * sprite.rect.height / (sprite.pixelsPerUnit * sprite.pixelsPerUnit);
            Require(Mathf.Abs(area - expectedArea) < 0.001f, "Clipping changed the sprite area.");
            Vector3 expectedCenter = sprite.bounds.center;
            if (renderer.flipX) expectedCenter.x *= -1f;
            if (renderer.flipY) expectedCenter.y *= -1f;
            var actualBounds = new Bounds(vertices[0], Vector3.zero);
            foreach (Vector3 vertex in vertices)
            {
                actualBounds.Encapsulate(vertex);
                Require(mesh.bounds.Contains(vertex), "Conservative bounds clipped a fragment.");
            }
            Require((actualBounds.center - expectedCenter).sqrMagnitude < 0.00001f, "Pivot or flip was lost.");
            Vector2 uvMin = sprite.rect.min / sprite.texture.width;
            Vector2 uvMax = sprite.rect.max / sprite.texture.width;
            foreach (Vector2 uv in mesh.uv)
                Require(uv.x >= uvMin.x - 0.0001f && uv.y >= uvMin.y - 0.0001f &&
                    uv.x <= uvMax.x + 0.0001f && uv.y <= uvMax.y + 0.0001f, "UV escaped the sprite rectangle.");
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(message);
        }
    }
}
