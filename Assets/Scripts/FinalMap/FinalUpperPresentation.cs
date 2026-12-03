using UnityEngine;

namespace YesterdaysMe.FinalMap
{
    /// <summary>Industrial rails make the added receiver travel and linked pedal legible.</summary>
    public sealed class FinalUpperPresentation : MonoBehaviour
    {
        FinalUpperLevels level;
        LineRenderer carriageCable;
        public void Configure(FinalUpperLevels value)
        {
            level = value;
            // The third-floor lamp feeds an overhead pipe before its fixed horizontal beam.
            Rod("Final lamp optical riser", new Vector3(1.48f,24.5f,-59.9573f),new Vector3(1.48f,29.4f,-59.9573f),.055f);
            Rod("Receiver travel rail",new Vector3(11.54f,29f,-62.4f),new Vector3(11.54f,29f,-57.5f),.06f);
            Rod("Receiver rail support A",new Vector3(11.54f,23.35f,-62.4f),new Vector3(11.54f,29f,-62.4f),.065f);
            Rod("Receiver rail support B",new Vector3(11.54f,23.35f,-57.5f),new Vector3(11.54f,29f,-57.5f),.065f);
            var cable = new GameObject("Bridge pedal lift linkage"); cable.transform.SetParent(transform);
            carriageCable = cable.AddComponent<LineRenderer>();
            carriageCable.sharedMaterial = new Material(Shader.Find("Sprites/Default"));
            carriageCable.positionCount=3; carriageCable.startWidth=.07f;carriageCable.endWidth=.07f;
            carriageCable.startColor=carriageCable.endColor=new Color(.43f,.31f,.13f);
            Sign("L2 · DOUBLE ECHO",new Vector3(10.3f,13.4f,-30.2f));
            Sign("MIRROR 1 / RETURN",new Vector3(11.54f,13.6f,-31.49f));
            Sign("TAKE LAMP WHILE CROSSING",new Vector3(4.31f,13.4f,-29.58f));
            Sign("HOLD TO FREEZE / ALIGN THE LIGHT",new Vector3(1.5f,25.5f,-57.2f));
        }
        void LateUpdate()
        {
            if(!level||!carriageCable)return;
            var a=level.BridgeButton.position;
            var b=level.Lift.position;
            carriageCable.SetPosition(0,a+Vector3.up*.1f);
            carriageCable.SetPosition(1,new Vector3(a.x,b.y+.3f,b.z));
            carriageCable.SetPosition(2,b+Vector3.up*.3f);
        }
        void Rod(string label,Vector3 a,Vector3 b,float radius)
        {
            var go=GameObject.CreatePrimitive(PrimitiveType.Cylinder);go.name=label;go.transform.SetParent(transform);
            go.transform.position=(a+b)*.5f;go.transform.up=(b-a).normalized;go.transform.localScale=new Vector3(radius,(b-a).magnitude*.5f,radius);
            Destroy(go.GetComponent<Collider>());
            var mat=new Material(Shader.Find("Standard"));mat.color=new Color(.22f,.19f,.13f);go.GetComponent<Renderer>().sharedMaterial=mat;
        }
        void Sign(string text,Vector3 pos)
        {
            var go=new GameObject(text);go.transform.SetParent(transform);go.transform.position=pos;
            var tm=go.AddComponent<TextMesh>();tm.text=text;tm.fontSize=36;tm.characterSize=.075f;tm.anchor=TextAnchor.MiddleCenter;tm.color=new Color(.9f,.8f,.5f);
            go.AddComponent<FinalUpperSign>();
        }
    }
    public sealed class FinalUpperSign:MonoBehaviour
    {
        void LateUpdate(){if(Camera.main)transform.rotation=Quaternion.LookRotation(transform.position-Camera.main.transform.position);}
    }
}
