using UnityEngine;
namespace YesterdaysMe.FinalMap
{
    /// <summary>Calibrated against the delivered prefab meshes (including their FBX import transforms).</summary>
    public static class FinalOpticalMounts
    {
        public static readonly Vector3 LampMouth = new Vector3(0,-.01776f,.21469f);
        public static readonly Vector3 MirrorFace = new Vector3(0,.03196f,.05f);
        public static readonly Vector3 ReceiverFace = new Vector3(0,1.075f,.35073f);
        public static Vector3 Normal(Vector3 from,Vector3 contact,Vector3 toward)
            => ((from-contact).normalized+(toward-contact).normalized).normalized;
        public static void Lamp(FinalSocket socket,Vector3 mouth,Vector3 toward)
            => socket.SetOpticalPose(mouth,(toward-mouth).normalized);
        public static void Mirror(FinalSocket socket,Vector3 contact,Vector3 from,Vector3 toward)
            => socket.SetOpticalPose(contact,Normal(from,contact,toward));
        public static void Receiver(Transform root,Vector3 contact,Vector3 source)
        {
            var face=root.GetComponent<FinalReceiverFace>();
            if(!face) face=root.gameObject.AddComponent<FinalReceiverFace>();
            face.Align(contact,(source-contact).normalized);
        }
        public static void Feedback(Transform root,bool lit){var face=root.GetComponent<FinalReceiverFace>();if(face)face.SetPowered(lit);}
        public static Transform Contact(Transform root,string name,Vector3 local)
        {
            var child=root.Find(name);
            if(!child){child=new GameObject(name).transform;child.SetParent(root,false);}
            child.localPosition=local;return child;
        }
    }
    public sealed class FinalReceiverFace:MonoBehaviour
    {
        Transform visual,contact;
        Transform aperture;
        Material apertureMaterial, lensMaterial;
        public void SetAperture(float radius)
        {
            if(!visual)Initialize();
            if(!aperture){var go=GameObject.CreatePrimitive(PrimitiveType.Cylinder);go.name="Visible photocell aperture";Destroy(go.GetComponent<Collider>());aperture=go.transform;aperture.SetParent(transform,true);apertureMaterial=new Material(Shader.Find("Standard"));apertureMaterial.EnableKeyword("_EMISSION");go.GetComponent<Renderer>().sharedMaterial=apertureMaterial;}
            aperture.position=contact.position;aperture.up=Normal;
            aperture.localScale=Vector3.one;var scale=aperture.lossyScale;aperture.localScale=new Vector3(radius*2/Mathf.Abs(scale.x),.018f/Mathf.Abs(scale.y),radius*2/Mathf.Abs(scale.z));
        }
        public bool Intersects(Vector3 a,Vector3 b,float radius)
        {
            Vector3 d=b-a;float denom=Vector3.Dot(d,Normal);if(Mathf.Abs(denom)<.00001f)return false;
            float t=Vector3.Dot(ContactPoint-a,Normal)/denom;return t>=0&&t<=1&&Vector3.Distance(a+d*t,ContactPoint)<radius;
        }
        public void SetPowered(bool powered){if(lensMaterial)lensMaterial.SetColor("_EmissionColor",powered?new Color(.4f,.3f,.1f):new Color(.02f,.035f,.04f));if(apertureMaterial){apertureMaterial.color=powered?new Color(.6f,.85f,1):new Color(.15f,.25f,.28f);apertureMaterial.SetColor("_EmissionColor",powered?new Color(.25f,.6f,.9f):Color.black);}}
        void OnDestroy(){if(apertureMaterial)Destroy(apertureMaterial);if(lensMaterial)Destroy(lensMaterial);}
        public Vector3 ContactPoint => contact.position;
        public Vector3 Normal => visual.forward;
        void Initialize()
        {
            visual=new GameObject("Calibrated receiver visual").transform;
            visual.SetParent(transform,false);
            // Keep all original meshes/materials/colliders, and leave the gameplay root stable.
            var children=new System.Collections.Generic.List<Transform>();
            foreach(Transform child in transform)if(child!=visual)children.Add(child);
            foreach(var child in children)child.SetParent(visual,false);
            contact=FinalOpticalMounts.Contact(visual,"Photocell contact",FinalOpticalMounts.ReceiverFace);
            foreach(var renderer in visual.GetComponentsInChildren<Renderer>())if(renderer.name.StartsWith("P05_002")){
                lensMaterial=new Material(renderer.sharedMaterial);lensMaterial.EnableKeyword("_EMISSION");lensMaterial.SetTexture("_EmissionMap",null);renderer.sharedMaterial=lensMaterial;
            }
        }
        public void Align(Vector3 point,Vector3 normal)
        {
            if(!visual)Initialize();
            visual.rotation=Quaternion.LookRotation(normal,Vector3.up);
            visual.position+=point-contact.position;
        }
    }
}
