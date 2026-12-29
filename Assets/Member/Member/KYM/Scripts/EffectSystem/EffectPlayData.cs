using UnityEngine;

namespace KYM.EffectSystem
{
    public readonly struct EffectPlayData
    {
        public Vector3 Position { get; }
        public Quaternion Rotation { get; }
        public Color Color { get; }

        public EffectPlayData(Vector3 position, Quaternion rotation, Color color)
        {
            Position = position;
            Rotation = rotation;
            Color = color;
        }
    }
}
