// 从原多类文件中拆出：Unity 要求 MonoBehaviour 与文件名同名，否则存场景时脚本引用会丢失。
using UnityEngine;

namespace YesterdaysMe.Game
{
    /// <summary>残影：按录像的“共同时间”取位；播完留在最后一帧，不消失、不循环。</summary>
        public class GhostActor : MonoBehaviour
        {
            public Light Glow;
            public Renderer[] Visuals;
            public Collider BodyCollider;
            public TextMesh Tag;

            public bool Present { get; private set; }

            public void SetPresent(bool present)
            {
                Present = present;
                if (Visuals != null)
                {
                    for (int i = 0; i < Visuals.Length; i++)
                        if (Visuals[i] != null) Visuals[i].enabled = present;
                }
                if (BodyCollider != null)
                    BodyCollider.enabled = present;
                if (Glow != null)
                    Glow.enabled = present;
                if (Tag != null)
                    Tag.gameObject.SetActive(present);
            }

            public void Apply(Vector3 position, Quaternion rotation)
            {
                transform.position = position;
                transform.rotation = rotation;
            }
        }
}
