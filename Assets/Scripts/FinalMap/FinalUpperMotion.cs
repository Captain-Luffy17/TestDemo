using System;
using UnityEngine;

namespace YesterdaysMe.FinalMap
{
    /// <summary>Moves the actual artist-built leaf, leaving its frame in place.</summary>
    public sealed class FinalUpperDoor : MonoBehaviour
    {
        public bool RequestedOpen;
        public bool IsPassable { get; private set; }
        Transform leaf;
        Vector3 shut;
        float travel = 3.2f;
        Collider[] blockers;
        Bounds portal;
        public void Configure(Transform model)
        {
            foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
                if (t != model && t.name == "Door") { leaf = t; break; }
            if (!leaf) leaf = model;
            shut = leaf.localPosition;
            blockers = leaf.GetComponentsInChildren<Collider>(true);
            portal = new Bounds(model.position + Vector3.up * 1.25f, new Vector3(2.4f, 3, 2.4f));
        }
        void Update()
        {
            if (!leaf) return;
            // A closing leaf must never crush or imprison a body standing in its doorway.
            bool occupied = FinalPlayerRig.Instance && portal.Contains(FinalPlayerRig.Instance.Feet + Vector3.up * .8f);
            bool open = RequestedOpen || (IsPassable && occupied);
            leaf.localPosition = Vector3.MoveTowards(leaf.localPosition, shut + Vector3.up * (open ? travel : 0), Time.deltaTime * 5f);
            IsPassable = leaf.localPosition.y > shut.y + 2.05f;
            foreach (var c in blockers) if (c) c.enabled = !IsPassable;
        }
    }

    /// <summary>A platform carries the live body by its displacement; recorded ghosts stay in world space.</summary>
    public sealed class FinalUpperLift : MonoBehaviour
    {
        public Vector3 Bottom, Top;
        public bool WantRaised;
        public float Speed = 2.6f;
        public Vector2 HalfSize = new Vector2(1.5f, 1.5f);
        public bool AtBottom => Vector3.Distance(transform.position, Bottom) < .05f;
        public bool AtTop => Vector3.Distance(transform.position, Top) < .05f;
        public event Action<Vector3> Moved;
        public void Configure(Vector3 bottom, Vector3 top) { Bottom = bottom; Top = top; }
        void Update()
        {
            Vector3 old = transform.position;
            Vector3 next = Vector3.MoveTowards(old, WantRaised ? Top : Bottom, Speed * Time.deltaTime);
            Vector3 delta = next - old;
            transform.position = next;
            if (delta.sqrMagnitude > 0) Moved?.Invoke(delta);
        }
    }

    /// <summary>Retracts only after the player leaves the physical deck, allowing a lamp pickup at the edge.</summary>
    public sealed class FinalUpperBridge : MonoBehaviour
    {
        public bool RequestedExtended;
        public bool Extended { get; private set; }
        public float ReleaseGrace = .2f;
        Renderer[] visuals;
        Collider[] deck;
        Bounds bounds;
        float lastRequested = -100;
        GameObject safetyGrating;
        public void Configure(Transform root)
        {
            visuals = root.GetComponentsInChildren<Renderer>(true);
            deck = root.GetComponentsInChildren<Collider>(true);
            bounds = new Bounds(root.position, Vector3.zero);
            foreach (var r in visuals) bounds.Encapsulate(r.bounds);
            bounds.Expand(new Vector3(.7f, 2f, .7f));
            safetyGrating = GameObject.CreatePrimitive(PrimitiveType.Cube);
            safetyGrating.name = "Retracted bridge safety shutter";
            safetyGrating.transform.position = new Vector3(2.1f,12.7f,-31.7f);
            safetyGrating.transform.localScale = new Vector3(.18f,3.1f,2.8f);
            safetyGrating.transform.SetParent(GameObject.Find("Layer2").transform,true);
            var material = new Material(Shader.Find("Standard"));material.color=new Color(.18f,.2f,.19f);safetyGrating.GetComponent<Renderer>().sharedMaterial=material;
        }
        void Update()
        {
            if (RequestedExtended) lastRequested = Time.time;
            bool onDeck = FinalPlayerRig.Instance && bounds.Contains(FinalPlayerRig.Instance.Feet);
            Extended = RequestedExtended || Time.time - lastRequested < ReleaseGrace || (Extended && onDeck);
            if(safetyGrating) safetyGrating.SetActive(!Extended);
            foreach (var r in visuals) if (r) r.enabled = Extended;
            foreach (var c in deck) if (c) c.enabled = Extended;
        }
    }
}
