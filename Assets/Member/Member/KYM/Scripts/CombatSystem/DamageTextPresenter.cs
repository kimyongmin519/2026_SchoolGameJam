using System.Collections.Generic;
using GGMLib.ObjectPool.Runtime;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace KYM.CombatSystem
{
    public sealed class DamageTextPresenter : MonoBehaviour
    {
        private static readonly Dictionary<Scene, DamageTextPresenter> Presenters = new();
        private static DamageTextStyle _settings;

        private Pool _pool;
        private PoolItemSO _poolItem;
        private Material _material;
        private Scene _scene;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Subscribe()
        {
            Presenters.Clear();
            _settings = Resources.Load<DamageTextStyle>("KYM/Damage Text Style");
            if (_settings && _settings._font)
                PlayerDamageFeedback.Applied += HandleApplied;
        }

        private static void HandleApplied(Scene scene, Vector3 hitPoint, Vector2 hitNormal, float damage)
        {
            if (!scene.IsValid() || !scene.isLoaded) return;

            if (!Presenters.TryGetValue(scene, out var presenter) || !presenter)
            {
                var root = new GameObject("Floating Damage Texts");
                SceneManager.MoveGameObjectToScene(root, scene);
                presenter = root.AddComponent<DamageTextPresenter>();
                presenter._scene = scene;
                presenter.Initialize(_settings);
                Presenters[scene] = presenter;
            }

            if (presenter._pool.Pop() is FloatingDamageText text)
                text.Play(presenter._pool, _settings, hitPoint, hitNormal, damage);
        }

        private void Initialize(DamageTextStyle style)
        {
            var template = new GameObject("Damage Text Template");
            template.SetActive(false);
            template.transform.SetParent(transform, false);
            var player = template.AddComponent<FloatingDamageText>();
            var textObject = new GameObject("Number", typeof(TextMeshPro));
            textObject.transform.SetParent(template.transform, false);
            var label = textObject.GetComponent<TextMeshPro>();
            label.font = style._font;
            label.fontSize = style._fontSize;
            label.fontStyle = FontStyles.Bold | FontStyles.Italic;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.rectTransform.sizeDelta = new Vector2(10f, 2f);
            label.renderer.sortingOrder = 200;

            Material source = style._fontMaterial ? style._fontMaterial : style._font.material;
            _material = new Material(source) { name = "Damage Text Outline" };
            if (_material.HasProperty(ShaderUtilities.ID_OutlineColor))
                _material.SetColor(ShaderUtilities.ID_OutlineColor, style._outlineColor);
            if (_material.HasProperty(ShaderUtilities.ID_OutlineWidth))
                _material.SetFloat(ShaderUtilities.ID_OutlineWidth, style._outlineWidth);
            label.fontSharedMaterial = _material;
            label.UpdateMeshPadding();

            SpriteRenderer impact = null;
            if (style._impactSprite)
            {
                var impactObject = new GameObject("Impact", typeof(SpriteRenderer));
                impactObject.transform.SetParent(template.transform, false);
                impact = impactObject.GetComponent<SpriteRenderer>();
                impact.sprite = style._impactSprite;
                impact.sortingOrder = 199;
            }

            player.SetVisuals(label, impact);
            _poolItem = ScriptableObject.CreateInstance<PoolItemSO>();
            _poolItem.itemName = "Damage Text";
            _poolItem.prefab = template;
            _poolItem.initCount = style._prewarmCount;
            _pool = new Pool(player, transform, _poolItem);
        }

        private void OnDestroy()
        {
            if (Presenters.TryGetValue(_scene, out var registered) && registered == this)
                Presenters.Remove(_scene);
            if (_poolItem) Destroy(_poolItem);
            if (_material) Destroy(_material);
        }
    }
}
