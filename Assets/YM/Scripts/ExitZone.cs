// 从原多类文件中拆出：Unity 要求 MonoBehaviour 与文件名同名，否则存场景时脚本引用会丢失。
using UnityEngine;

namespace YesterdaysMe.Game
{
        public class ExitZone : MonoBehaviour
        {
            public Vector3 HalfExtents;
            private bool _triggered;

            public void ResetState()
            {
                _triggered = false;
            }

            private void Update()
            {
                if (_triggered || Time.timeScale <= 0f)
                    return;

                int playerLayer = LayerMask.NameToLayer("Player");
                Collider[] hits = Physics.OverlapBox(transform.position, HalfExtents, Quaternion.identity,
                    1 << Mathf.Max(0, playerLayer), QueryTriggerInteraction.Collide);
                for (int i = 0; i < hits.Length; i++)
                {
                    if (hits[i] != null && hits[i].GetComponentInParent<PlayerActor>() != null)
                    {
                        _triggered = true;
                        if (GameApp.Instance != null)
                            GameApp.Instance.NotifyExitReached();
                        return;
                    }
                }
            }
        }
}
