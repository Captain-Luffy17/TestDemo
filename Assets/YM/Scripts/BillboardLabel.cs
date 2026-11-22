// 从原多类文件中拆出：Unity 要求 MonoBehaviour 与文件名同名，否则存场景时脚本引用会丢失。
using System;
using System.Collections.Generic;
using UnityEngine;

namespace YesterdaysMe.Game
{
        public class BillboardLabel : MonoBehaviour
        {
            private void LateUpdate()
            {
                Camera cam = Camera.main;
                if (cam == null) return;
                Vector3 toCamera = transform.position - cam.transform.position;
                if (toCamera.sqrMagnitude < 0.001f) return;
                transform.rotation = Quaternion.LookRotation(toCamera.normalized, Vector3.up);
            }
        }
}
