using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace YesterdaysMe
{
    public sealed class TapeShutdownEffect : MonoBehaviour
    {
        public IEnumerator Play()
        {
            yield return new WaitForEndOfFrame();
            Texture2D snapshot = ScreenCapture.CaptureScreenshotAsTexture();
            var layer = new GameObject("CRT", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            layer.transform.SetParent(transform,false);
            var rect = layer.rectTransform;
            rect.anchorMin=Vector2.zero; rect.anchorMax=Vector2.one;
            rect.offsetMin=rect.offsetMax=Vector2.zero;
            layer.raycastTarget=false;
            var material = new Material(Resources.Load<Shader>("TapeCRTShutdown"));
            layer.material=material;
            layer.texture=snapshot;
            float elapsed=0;
            while (elapsed<.6f)
            {
                material.SetFloat("_Elapsed",elapsed);
                yield return null;
                elapsed+=Time.unscaledDeltaTime;
            }
            material.SetFloat("_Elapsed",.6f);
            yield return null;
            yield return new WaitForEndOfFrame();
            Destroy(snapshot);
            Destroy(material);
        }
    }
}
