using GGMLib.ModuleSystems;
using UnityEngine;

namespace KYM.Enemies.Bosses
{
    [DisallowMultipleComponent]
    public class BossArenaModule : MonoBehaviour, IModule
    {
        [Tooltip("월드 좌표입니다. 보스 이동을 따라가지 않습니다.")]
        [SerializeField] private Vector2 _center;
        [SerializeField] private Vector2 _size = new Vector2(18f, 10f);

        public Rect Area => new Rect(_center - Size * 0.5f, Size);
        private Vector2 Size => new Vector2(Mathf.Max(0.1f, _size.x), Mathf.Max(0.1f, _size.y));
        public void Initialize(ModuleOwner owner) { }

        public Rect GetHalf(bool right)
        {
            Rect area = Area;
            return new Rect(right ? area.center.x : area.xMin, area.yMin, area.width * 0.5f, area.height);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(_center, Size);
            Rect area = Area;
            Gizmos.DrawLine(new Vector3(_center.x, area.yMin), new Vector3(_center.x, area.yMax));
        }
    }
}
