// 从原多类文件中拆出：Unity 要求 MonoBehaviour 与文件名同名，否则存场景时脚本引用会丢失。
using UnityEngine;

namespace YesterdaysMe.Game
{
    /// <summary>让静态人物模型始终以 Y 轴朝向当前相机，并叠加呼吸/步幅摆动。</summary>
        public class AvatarActor : MonoBehaviour
        {
            public Camera TargetCamera;
            public Transform ModelRoot;
            public float YawOffset;
            public float BobAmplitude = 0.026f;
            public float BobSpeed = 7f;

            private float _phase;
            private float _speed;

            public void SetSpeed(float speed)
            {
                _speed = speed;
            }

            private void LateUpdate()
            {
                Camera camera = TargetCamera != null ? TargetCamera : (GameApp.Instance != null ? GameApp.Instance.ActiveCamera : null);
                if (camera == null)
                    return;

                Vector3 toCamera = camera.transform.position - transform.position;
                toCamera.y = 0f;
                if (toCamera.sqrMagnitude > 0.0001f)
                    transform.rotation = Quaternion.LookRotation(toCamera.normalized, Vector3.up) * Quaternion.Euler(0f, YawOffset, 0f);

                float moving = Mathf.Clamp01(_speed / 3f);
                _phase += Time.deltaTime * Mathf.Lerp(1.5f, BobSpeed, moving);
                float bob = Mathf.Sin(_phase) * BobAmplitude * (0.22f + 0.78f * moving);
                float lean = Mathf.Sin(_phase * 0.5f) * 1.5f * moving;
                if (ModelRoot != null)
                {
                    ModelRoot.localPosition = new Vector3(0f, bob, 0f);
                    ModelRoot.localRotation = Quaternion.Euler(lean, 0f, Mathf.Cos(_phase) * 1.2f * moving);
                }
            }
        }
}
