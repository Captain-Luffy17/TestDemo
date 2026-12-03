using UnityEngine;
namespace YesterdaysMe.FinalMap
{
    /// <summary>Collision fitted to the delivered art, whose imported slabs had no collision.</summary>
    public static class FinalUpperGeometry
    {
        public static void Fit()
        {
            foreach(string layer in new[]{"Layer2","Layer3"})
            {
                var root=GameObject.Find(layer).transform;
                foreach(var t in root.GetComponentsInChildren<Transform>(true))
                {
                    if(!t.name.StartsWith("Bulkhead_01"))continue;
                    Bounds wallBounds=new Bounds();bool any=false;
                    foreach(var r in t.GetComponentsInChildren<Renderer>())
                    {if(!any)wallBounds=r.bounds;else wallBounds.Encapsulate(r.bounds);any=true;}
                    if(any) Box("Wall collision",wallBounds.center,new Vector3(.48f,wallBounds.size.y,wallBounds.size.z),t);
                }
            }
            // One structural deck is enough; rivets and thin rail details need no player collision.
            var lift=GameObject.Find("Layer2/UpPlate").transform;
            Box("Lift deck collision",lift.position+Vector3.up*.02f,new Vector3(1.3f,.25f,1.3f),lift);
            var bridge=GameObject.Find("Layer2/BridgeCombine/Bridge").transform;
            Box("Bridge deck collision",bridge.position+Vector3.up*.02f,new Vector3(3.3f,.25f,2.8f),bridge);
            var stairs=GameObject.Find("Layer2/Stairs").transform;
            Vector3 a=new Vector3(-8.72f,11.17f,-35.25f),b=new Vector3(-8.72f,23.43f,-47.8f);
            var ramp=Box("Stair collision ramp",(a+b)*.5f-Vector3.up*.1f,new Vector3(1.1f,.2f,Vector3.Distance(a,b)),GameObject.Find("Layer2").transform);
            ramp.transform.rotation=Quaternion.LookRotation((b-a).normalized,Vector3.up);
            // Existing right lift ends 2m short of the second-floor slab: add a matching service landing.
            var landing=GameObject.CreatePrimitive(PrimitiveType.Cube);landing.name="Layer2 lift landing";
            landing.transform.position=new Vector3(14.29f,11.06f,-18.9f);landing.transform.localScale=new Vector3(1.6f,.24f,2.6f);
            landing.transform.SetParent(GameObject.Find("Layer2").transform,true);
            var mat=new Material(Shader.Find("Standard"));mat.color=new Color(.18f,.21f,.21f);landing.GetComponent<Renderer>().sharedMaterial=mat;
        }
        static GameObject Box(string name,Vector3 center,Vector3 size,Transform parent)
        {
            var go=new GameObject(name);go.transform.position=center;go.transform.rotation=Quaternion.identity;
            var c=go.AddComponent<BoxCollider>();c.size=size;go.transform.SetParent(parent,true);return go;
        }
    }
}
