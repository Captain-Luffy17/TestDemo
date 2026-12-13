using UnityEngine;

namespace YesterdaysMe.Art
{
    [System.Serializable]
    public struct ClarityValues
    {
        [Min(0)] public float fog, heightFog;
        [Range(-100, 100)] public float saturation;
        [Range(0, 1)] public float vignette, grain, fringe;
        [Min(0)] public float blur, sky;

        public ClarityValues(float fog, float heightFog, float saturation, float vignette,
            float grain, float fringe, float blur, float sky)
        {
            this.fog = fog; this.heightFog = heightFog; this.saturation = saturation;
            this.vignette = vignette; this.grain = grain; this.fringe = fringe;
            this.blur = blur; this.sky = sky;
        }

        public static ClarityValues Blend(ClarityValues a, ClarityValues b, float t) => new ClarityValues(
            Mathf.Lerp(a.fog,b.fog,t), Mathf.Lerp(a.heightFog,b.heightFog,t),
            Mathf.Lerp(a.saturation,b.saturation,t), Mathf.Lerp(a.vignette,b.vignette,t),
            Mathf.Lerp(a.grain,b.grain,t), Mathf.Lerp(a.fringe,b.fringe,t),
            Mathf.Lerp(a.blur,b.blur,t), Mathf.Lerp(a.sky,b.sky,t));
    }
}
