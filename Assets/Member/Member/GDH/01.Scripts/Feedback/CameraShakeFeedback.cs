using GGMLib.CoreLibrary;
using Unity.Cinemachine;
using UnityEngine;

namespace GDH
{
    public class CameraShakeFeedback : AbstractFeedback
    {
        [SerializeField, Min(0f)] private float shakeRangeX = 0.3f;
        [SerializeField, Min(0f)] private float shakeRangeY = 0.3f;
        [SerializeField, Min(0f)] private float shakeStrength = 0.3f;
        [SerializeField, Min(0f)] private float shakeDuration = 0.3f;

        private CinemachineImpulseSource impulseSource;
        public override void CreateFeedback()
        {
            ShakeCamera();
        }
        private void ShakeCamera()
        {
            if (shakeStrength <= 0f || shakeDuration <= 0f) return;
            if (impulseSource == null) impulseSource = CreateImpulseSource();

            impulseSource.ImpulseDefinition.ImpulseDuration = shakeDuration;
            float x = Random.Range(-shakeRangeX, shakeRangeX);
            float y = Random.Range(-shakeRangeY, shakeRangeY);
            impulseSource.GenerateImpulseWithVelocity(new Vector3(x, y) * shakeStrength);
        }
        private CinemachineImpulseSource CreateImpulseSource()
        {
            CinemachineImpulseSource source = gameObject.AddComponent<CinemachineImpulseSource>();
            source.ImpulseDefinition = new CinemachineImpulseDefinition
            {
                ImpulseChannel = 1,
                ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Rumble,
                // 코드로 만들면 기본값이 신호 에셋이 필요한 Legacy라서 직접 지정해야 한다.
                ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform
            };
            return source;
        }
    }
}
