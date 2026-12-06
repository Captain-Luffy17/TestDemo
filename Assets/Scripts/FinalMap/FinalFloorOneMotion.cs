using UnityEngine;

namespace YesterdaysMe.FinalMap
{
    /// <summary>Moves an authored lift. The live capsule follows its supporting transform in FinalPlayerRig;
    /// echoes intentionally remain at their recorded absolute positions.</summary>
    public sealed class FinalFloorOneMotion : MonoBehaviour
    {
        public Vector3 Bottom, Top;
        public bool WantRaised;
        public bool Cycle;
        public float Speed = 2.8f;
        public float Dwell = 6f;
        public bool AtBottom => Vector3.Distance(transform.position, Bottom) < .04f;
        public bool AtTop => Vector3.Distance(transform.position, Top) < .04f;
        public System.Func<bool> MayMove;
        float pause;
        bool cycleAscending = true;
        public void Configure(Vector3 bottom, Vector3 top) { Bottom = bottom; Top = top; }
        public void Step(float dt)
        {
            if(MayMove!=null&&!MayMove())return;
            Vector3 target = WantRaised ? Top : Bottom;
            if (Cycle && WantRaised)
            {
                if (pause > 0) { pause -= dt; return; }
                target = cycleAscending ? Top : Bottom;
                if (Vector3.Distance(transform.position, target) < .04f)
                { cycleAscending = !cycleAscending; pause = Dwell; return; }
            }
            else { cycleAscending = true; pause = 0; }
            transform.position = Vector3.MoveTowards(transform.position, target, Speed * dt);
        }
    }

    /// <summary>Plate-controlled physical bridge with a short release delay and a body-safety hold.</summary>
    public sealed class FinalFloorOneBridge : MonoBehaviour
    {
        public bool RequestedOpen;
        public bool Open { get; private set; }
        public float ReleaseGrace = 1.4f;
        Renderer[] renderers;
        Collider[] colliders;
        Bounds crossing;
        float hold;
        public void Configure(Transform model, Bounds deck)
        {
            renderers = model.GetComponentsInChildren<Renderer>(true);
            colliders = model.GetComponentsInChildren<Collider>(true);
            crossing = deck;
        }
        public void Step(float dt)
        {
            if (RequestedOpen) hold = ReleaseGrace; else hold = Mathf.Max(0, hold - dt);
            bool occupied = FinalPlayerRig.Instance && crossing.Contains(FinalPlayerRig.Instance.Feet);
            Open = RequestedOpen || hold > 0 || (Open && occupied);
            if (renderers != null) foreach (var r in renderers) if (r) r.enabled = Open;
            if (colliders != null) foreach (var c in colliders) if (c) c.enabled = Open;
        }
    }

    /// <summary>A movable box stays on the lower bank. It blocks a lift by weight, never supports a ghost.</summary>
    public sealed class FinalFloorOneCrate : MonoBehaviour
    {
        public Vector3 RecoveryPosition;
        Rigidbody body;
        float lastPush;
        void Awake() { body = GetComponent<Rigidbody>(); }
        public void PushFromPlayer(Vector3 direction)
        {
            if(!body) return;
            direction.y=0;
            if(direction.sqrMagnitude<.01f)return;
            lastPush=Time.time;
            Vector3 v=direction.normalized*1.8f;v.y=body.velocity.y;body.velocity=v;
        }
        void FixedUpdate()
        {
            if (!body) return;
            if(Time.time-lastPush>.08f){Vector3 v=body.velocity;v.x=0;v.z=0;body.velocity=v;}
            // Falling outside the map returns only the lost movable prop, preserving all puzzle state.
            if (transform.position.y < RecoveryPosition.y - 8)
            { body.position = RecoveryPosition; body.velocity = Vector3.zero; body.angularVelocity = Vector3.zero; }
        }
    }
}
