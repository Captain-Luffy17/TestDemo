// 从原多类文件中拆出：Unity 要求 MonoBehaviour 与文件名同名，否则存场景时脚本引用会丢失。
using UnityEngine;

namespace YesterdaysMe.Game
{
    /// <summary>脚下的小圆影：让人和影子落在哪个面上更清楚，不影响物理。</summary>
        public class GroundShadow : MonoBehaviour
        {
            public Transform Target;

            private void LateUpdate()
            {
                if (Target == null) return;
                RaycastHit hit;
                if (Physics.Raycast(Target.position + Vector3.up * 0.2f, Vector3.down, out hit, 20f, 1 << 0,
                        QueryTriggerInteraction.Ignore))
                {
                    transform.position = new Vector3(Target.position.x, hit.point.y + 0.015f, Target.position.z);
                    transform.rotation = Quaternion.FromToRotation(Vector3.up, hit.normal);
                }
            }
        }
}
