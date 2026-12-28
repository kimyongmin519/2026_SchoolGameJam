using System.IO;
using KYM.CombatSystem;
using UnityEditor;
using UnityEngine;

namespace KYM.Enemies.Bosses.Editor
{
    public static class BossSpikePrefabSetup
    {
        public const string PrefabPath = "Assets/Member/Member/KYM/03.GameAssets/Prefabs/Boss/BossSpike.prefab";
        public const string SpritePath = "Assets/Member/Member/KYM/01.Graphics/Sprites/Boss/BossSpike.png";

        [MenuItem("Tools/KYM/Create Boss Spike Prefab")]
        public static void Create()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) != null)
                return;
            Directory.CreateDirectory(Path.GetDirectoryName(PrefabPath));
            Directory.CreateDirectory(Path.GetDirectoryName(SpritePath));
            if (!File.Exists(SpritePath))
            {
                var texture = new Texture2D(48, 24, TextureFormat.RGBA32, false);
                for (int y = 0; y < texture.height; y++)
                {
                    for (int x = 0; x < texture.width; x++)
                    {
                        float halfHeight = (1f - (x + 0.5f) / texture.width) * 12f;
                        float distance = Mathf.Abs(y + 0.5f - 12f);
                        Color color = distance <= halfHeight
                            ? (distance > halfHeight - 1.5f ? new Color(1f, 0.45f, 0.1f) : new Color(1f, 0.9f, 0.55f))
                            : Color.clear;
                        texture.SetPixel(x, y, color);
                    }
                }
                texture.Apply();
                File.WriteAllBytes(SpritePath, texture.EncodeToPNG());
                Object.DestroyImmediate(texture);
                AssetDatabase.ImportAsset(SpritePath);
                var importer = (TextureImporter)AssetImporter.GetAtPath(SpritePath);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = 48f;
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
            AssetDatabase.Refresh();
            var root = new GameObject("BossSpike", typeof(CircleCollider2D), typeof(Projectile), typeof(SpriteRenderer));
            try
            {
                root.GetComponent<SpriteRenderer>().sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SpritePath);
                root.GetComponent<SpriteRenderer>().sortingOrder = 10;
                var body = root.GetComponent<Rigidbody2D>();
                body.bodyType = RigidbodyType2D.Kinematic;
                body.gravityScale = 0f;
                body.freezeRotation = true;
                var collider = root.GetComponent<CircleCollider2D>();
                collider.isTrigger = true;
                collider.radius = 0.12f;
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"Boss spike prefab created: {PrefabPath}");
        }
    }
}
