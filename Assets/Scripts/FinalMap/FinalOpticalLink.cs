using UnityEngine;

namespace YesterdaysMe.FinalMap
{
    // A powered control circuit drives a second optical link. Both the original input
    // and the unobstructed output must reach their receivers to actuate the device.
    public sealed class FinalOpticalLink : MonoBehaviour
    {
        public FinalBeam Beam { get; private set; }
        public Transform Emitter { get; private set; }
        public Transform Receiver { get; private set; }
        public static FinalOpticalLink Mount(Transform floor, string device, Vector3 emitter, Vector3 receiver)
        {
            var root = new GameObject(device + " optical interlock");
            root.transform.SetParent(floor, true);
            var link = root.AddComponent<FinalOpticalLink>();
            link.Emitter = link.Port("Emitter", emitter, receiver, .25f);
            link.Receiver = link.Port("Photocell", receiver, emitter, .32f);
            link.Beam = root.AddComponent<FinalBeam>();
            return link;
        }
        Transform Port(string title, Vector3 at, Vector3 toward, float diameter)
        {
            var port = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            port.name = title;
            port.GetComponent<Collider>().enabled = false;
            var body = port.GetComponent<Renderer>();
            var finish = new MaterialPropertyBlock();
            finish.SetColor("_Color", new Color(.24f,.28f,.30f));
            body.SetPropertyBlock(finish);
            port.transform.position = at;
            port.transform.up = (toward - at).normalized;
            port.transform.localScale = new Vector3(diameter, .10f, diameter);
            port.transform.SetParent(transform, true);
            return port.transform;
        }
        public bool Transmit(bool powered, Color color)
        {
            bool reaches = powered && FinalOptics.TraceBeam(Emitter.position, Receiver.position, Emitter, Receiver, .12f);
            Beam.SetPath(Emitter.position, Receiver.position, reaches, color);
            return reaches;
        }
    }
}
