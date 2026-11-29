using UnityEngine;

namespace YesterdaysMe.Game
{
    public class RoomGoals : MonoBehaviour
    {
        public Mechanism ExitGate;
        public MirrorLightPuzzle LightPuzzle;
        public EchoPlate HeldPlate;
        public EchoPlate ReleasedPlate;
        public EchoPlate WeightPlate;
        public Mechanism CheckpointGate;
        public FerryPlatform Ferry;
        public Renderer[] Indicators;
        public Renderer[] CeilingPanels;
        public Material ReadyMaterial;
        public Material WaitingMaterial;
        public bool RequireAttempt = true;

        private bool _crossed;
        private bool _enteredCheckpoint;
        private bool _usedFerry;

        public bool ExitReady => (LightPuzzle == null || LightPuzzle.ReceiverLit) &&
            (HeldPlate == null || HeldPlate.Pressed) &&
            (ReleasedPlate == null || ReleasedPlate.Released) &&
            (WeightPlate == null || WeightPlate.Pressed) &&
            (CheckpointGate == null || _crossed) &&
            (Ferry == null || _usedFerry);

        public void Tick()
        {
            GameApp app = GameApp.Instance;
            if (app != null && app.InLevel && app.Recording.State == RecState.Attempt)
            {
                if (CheckpointGate != null)
                    CheckCrossing(app.Player.transform.position);
                if (Ferry != null && Ferry.ArrivedWithPassenger)
                    _usedFerry = true;
            }

            UpdateIndicators();
        }

        private void CheckCrossing(Vector3 feet)
        {
            Bounds passage = CheckpointGate.ClosedBounds;
            if (feet.z < passage.min.z || feet.z > passage.max.z || feet.y < -0.1f || feet.y > 0.65f)
            {
                _enteredCheckpoint = false;
                return;
            }

            if (CheckpointGate.IsOpen && feet.x >= passage.min.x && feet.x <= passage.max.x)
                _enteredCheckpoint = true;
            if (_enteredCheckpoint && feet.x > passage.max.x)
                _crossed = true;
        }

        public void SetOverview(bool enabled, Camera camera, Vector3 player)
        {
            if (CeilingPanels == null)
                return;
            Vector3 head = player + Vector3.up * 1.55f;
            Vector3 foot = player + Vector3.up * 0.05f;
            foreach (Renderer panel in CeilingPanels)
                panel.enabled = !enabled || (!Between(camera, panel.bounds, head) && !Between(camera, panel.bounds, foot));
        }

        private static bool Between(Camera camera, Bounds bounds, Vector3 point)
        {
            Vector3 origin = point - camera.transform.forward * 100f;
            return bounds.IntersectRay(new Ray(origin, camera.transform.forward), out float d) && d < 100f;
        }

        public string Status()
        {
            if (LightPuzzle != null && !LightPuzzle.ReceiverLit)
                return LightPuzzle.LampDocked ? "光路未命中 · 检查镜面" : "等待工作灯入座";
            if (HeldPlate != null && !HeldPlate.Pressed)
                return "等待占住 " + HeldPlate.Id;
            if (ReleasedPlate != null && !ReleasedPlate.Released)
                return "等待 " + ReleasedPlate.Id + " 压下后释放";
            if (WeightPlate != null && !WeightPlate.Pressed)
                return "等待箱 07 到秤";
            if (CheckpointGate != null && !_crossed)
                return "请先穿过检修闸";
            if (Ferry != null && !_usedFerry)
                return Ferry.Missed ? "错过渡车 · T 重试" : "请搭渡车到岸";
            return "出口条件齐全";
        }

        private void UpdateIndicators()
        {
            if (Indicators == null || Indicators.Length != 4)
                return;
            SetIndicator(0, LightPuzzle != null && LightPuzzle.ReceiverLit);
            SetIndicator(1, WeightPlate != null && WeightPlate.Pressed);
            SetIndicator(2, HeldPlate != null && HeldPlate.Pressed);
            SetIndicator(3, ReleasedPlate != null && ReleasedPlate.Released);
        }

        private void SetIndicator(int index, bool ready)
        {
            if (Indicators[index] != null)
                Indicators[index].sharedMaterial = ready ? ReadyMaterial : WaitingMaterial;
        }

        public void ResetState()
        {
            _crossed = false;
            _enteredCheckpoint = false;
            _usedFerry = false;
            if (CeilingPanels != null)
                foreach (Renderer panel in CeilingPanels)
                    panel.enabled = true;
        }
    }
}
