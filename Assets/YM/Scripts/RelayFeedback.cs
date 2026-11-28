using UnityEngine;

namespace YesterdaysMe.Game
{
    // The contacts indicate the selected circuit. Door clearance is still set by the moving leaf.
    public class RelayFeedback : MonoBehaviour
    {
        public EchoPlate Source;
        public Transform FirstContact;
        public Transform SecondContact;
        public Renderer FirstLine;
        public Renderer SecondLine;
        public Material Idle;
        public Material Energized;

        private Vector3 _firstRest;
        private Vector3 _secondRest;
        private float _first;
        private float _second;

        private void Awake()
        {
            RememberRest();
        }

        private void RememberRest()
        {
            if (FirstContact == null || SecondContact == null)
                return;
            _firstRest = FirstContact.localPosition;
            _secondRest = SecondContact.localPosition;
        }

        public void Tick()
        {
            bool first = Source.Pressed;
            bool second = Source.Released;
            _first = Mathf.MoveTowards(_first, first ? 1f : 0f, Time.deltaTime * 14f);
            _second = Mathf.MoveTowards(_second, second ? 1f : 0f, Time.deltaTime * 14f);
            Apply();
        }

        public void ResetState()
        {
            _first = 0f;
            _second = 0f;
            Apply();
        }

        private void Apply()
        {
            FirstContact.localPosition = _firstRest + Vector3.back * (0.035f * _first);
            SecondContact.localPosition = _secondRest + Vector3.back * (0.035f * _second);
            Material first = _first >= 0.75f ? Energized : Idle;
            Material second = _second >= 0.75f ? Energized : Idle;
            if (FirstLine.sharedMaterial != first)
                FirstLine.sharedMaterial = first;
            if (SecondLine.sharedMaterial != second)
                SecondLine.sharedMaterial = second;
        }

        public void Init()
        {
            RememberRest();
            Apply();
        }
    }
}
