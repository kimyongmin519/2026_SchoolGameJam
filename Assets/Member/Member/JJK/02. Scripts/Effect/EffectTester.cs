using System;
using GGMLib.EventSystem;
using UnityEngine;

namespace JJK.Effect
{
    // EffectTest 씬 전용: 화면을 클릭하면 선택한 타입과 색으로 이펙트를 호출
    public class EffectTester : MonoBehaviour
    {
        [SerializeField] private GameEventChannelSO effectChannel;
        [SerializeField] private Color[] colors = { Color.white, Color.red, Color.yellow, Color.green, Color.cyan, Color.magenta };

        private EffectType _type;
        private Color _color = Color.white;
        private Vector2? _dragStart;

        // OnGUI 입력은 프로젝트의 Input 설정(구/신)과 상관없이 동작함
        private void OnGUI()
        {
            GUILayout.Label("클릭: 이펙트 재생 / 드래그: 그 방향으로 재생");

            GUILayout.BeginHorizontal();
            foreach (EffectType type in Enum.GetValues(typeof(EffectType)))
            {
                if (GUILayout.Toggle(_type == type, type.ToString(), GUI.skin.button, GUILayout.Height(40)))
                    _type = type;
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            foreach (Color color in colors)
            {
                GUI.backgroundColor = color;
                if (GUILayout.Button(_color == color ? "선택" : "", GUILayout.Width(50), GUILayout.Height(40)))
                    _color = color;
            }
            GUI.backgroundColor = Color.white;
            GUILayout.EndHorizontal();

            Event evt = Event.current;
            if (evt.type == EventType.MouseDown)
            {
                _dragStart = evt.mousePosition;
            }
            else if (evt.rawType == EventType.MouseUp && _dragStart.HasValue)
            {
                Spawn(_dragStart.Value, evt.mousePosition);
                _dragStart = null;
            }
        }

        private void Spawn(Vector2 guiStart, Vector2 guiEnd)
        {
            Vector3 position = ToWorld(guiStart);
            Vector2 direction = ToWorld(guiEnd) - position;
            effectChannel.RaiseEvent(new PlayEffectEvent(position, _color, _type, direction));
        }

        private static Vector3 ToWorld(Vector2 guiPosition)
        {
            // GUI 좌표는 y가 위에서 아래로 증가하므로 뒤집음
            Vector3 position = Camera.main.ScreenToWorldPoint(new Vector3(guiPosition.x, Screen.height - guiPosition.y));
            position.z = 0f;
            return position;
        }
    }
}
