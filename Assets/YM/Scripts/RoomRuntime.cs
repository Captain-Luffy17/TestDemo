// 从原多类文件中拆出：Unity 要求 MonoBehaviour 与文件名同名，否则存场景时脚本引用会丢失。
using System;
using System.Collections.Generic;
using UnityEngine;

namespace YesterdaysMe.Game
{
        public class RoomRuntime : MonoBehaviour
        {
            public readonly List<EchoPlate> Plates = new List<EchoPlate>();
            public readonly List<Mechanism> Mechanisms = new List<Mechanism>();
            public readonly List<CrateController> Crates = new List<CrateController>();
            public ExitZone Exit;
            public MirrorLightPuzzle MirrorLight { get; private set; }
            public FerryPlatform Ferry { get; private set; }
            public RelayFeedback Relay { get; private set; }
            public Vector3 Anchor;
            public float AnchorYaw;
            public Bounds OverviewBounds;
            public bool InteractionArtBaked;

            public EchoPlate FindPlate(string id)
            {
                for (int i = 0; i < Plates.Count; i++)
                {
                    if (Plates[i].Id == id)
                        return Plates[i];
                }
                return null;
            }

            private void Awake()
            {
                Collect();
            }

            /// <summary>
            /// 从自己的子物体里收集机关。烘焙成场景后由这里接管；运行时现建的房间调用它也不会有副作用（先清空再扫）。
            /// 这样“场景里摆的东西”和“脚本生成的房间”走同一条驱动路径。
            /// </summary>
            public void Collect()
            {
                Plates.Clear();
                Mechanisms.Clear();
                Crates.Clear();
                Plates.AddRange(GetComponentsInChildren<EchoPlate>(true));
                Mechanisms.AddRange(GetComponentsInChildren<Mechanism>(true));
                Crates.AddRange(GetComponentsInChildren<CrateController>(true));
                Exit = GetComponentInChildren<ExitZone>(true);
                MirrorLight = GetComponentInChildren<MirrorLightPuzzle>(true);
                Ferry = GetComponentInChildren<FerryPlatform>(true);
                Relay = GetComponentInChildren<RelayFeedback>(true);
            }

            private void Update()
            {
                if (Time.timeScale <= 0f)
                    return;

                MirrorLight?.Tick();
                float now = Time.time;
                for (int i = 0; i < Plates.Count; i++)
                    Plates[i].Tick(now);
                Relay?.Tick();

                for (int i = 0; i < Mechanisms.Count; i++)
                {
                    Mechanism mechanism = Mechanisms[i];
                    if (MirrorLight != null && mechanism == MirrorLight.Gate)
                    {
                        mechanism.Tick(MirrorLight.ReceiverLit, false, now);
                        continue;
                    }
                    EchoPlate plate = FindPlate(mechanism.PlateId);
                    mechanism.Tick(plate != null && plate.Pressed, plate != null && plate.WasPressed, now);
                }
            }

            public void ResetState()
            {
                MirrorLight?.ResetState();
                Relay?.ResetState();
                for (int i = 0; i < Plates.Count; i++)
                    Plates[i].ResetState();
                Ferry?.ResetState();
                for (int i = 0; i < Mechanisms.Count; i++)
                    Mechanisms[i].ResetState();
                for (int i = 0; i < Crates.Count; i++)
                    Crates[i].ResetState();
                if (Exit != null)
                    Exit.ResetState();
            }
        }
}
