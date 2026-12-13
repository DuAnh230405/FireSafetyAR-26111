using UnityEngine;

namespace FireSafety
{
    /// <summary>All spawned objects of one drill run, placed from normalized scenario items onto the calibrated floor.</summary>
    public sealed class ScenarioStage
    {
        public Transform Root { get; private set; }
        public FireVisual Fire { get; private set; }
        public SmokeVisual Smoke { get; private set; }
        public AssemblyVisual Assembly { get; private set; }
        public GameObject Bag { get; private set; }
        public GameObject Extinguisher { get; private set; }

        public static ScenarioStage Build(ScenarioDefinition scenario, RoomFrame frame, DrillVisualKit kit, Transform parent)
        {
            var stage = new ScenarioStage();
            var rootGo = new GameObject("ScenarioStage");
            rootGo.transform.SetParent(parent, false);
            stage.Root = rootGo.transform;

            Quaternion facingB = frame.FacingDoorB;
            Quaternion facingStart = Quaternion.LookRotation(-frame.Forward, Vector3.up);
            Vector3 smokeSource = frame.ToWorld(0f, 0.5f);

            foreach (var item in scenario.items)
            {
                if (item == null) continue;
                Vector3 pos = frame.ToWorld(item);
                switch (item.kind)
                {
                    case ItemKind.Desk:
                        Props.DeskWithChair(stage.Root, item.id, pos, facingB, kit);
                        break;
                    case ItemKind.Bag:
                        stage.Bag = Props.Backpack(stage.Root, item.id, pos, facingStart, kit);
                        break;
                    case ItemKind.Fire:
                        stage.Fire = FireVisual.Create(stage.Root, pos, kit);
                        stage.Fire.SetRadius(frame.Scale(item.radius));
                        break;
                    case ItemKind.SmokeSource:
                        smokeSource = pos;
                        break;
                    case ItemKind.DoorA:
                        // On the wall at u = -0.5, facing into the room (towards +right).
                        Props.DoorA(stage.Root, pos, Quaternion.LookRotation(frame.Right, Vector3.up), kit);
                        break;
                    case ItemKind.DoorB:
                        Props.DoorB(stage.Root, pos, facingB, kit);
                        break;
                    case ItemKind.Assembly:
                        stage.Assembly = AssemblyVisual.Create(stage.Root, pos, frame.Scale(item.radius), frame, kit);
                        break;
                    case ItemKind.Extinguisher:
                        stage.Extinguisher = Props.Extinguisher(stage.Root, pos, facingStart, kit);
                        break;
                }
            }

            stage.Smoke = SmokeVisual.Create(stage.Root, frame, smokeSource, kit);
            stage.Smoke.SetHeight(frame.Start.y + frame.StandingHeight * 1.1f);
            return stage;
        }

        public void Destroy()
        {
            if (Root != null) Object.Destroy(Root.gameObject);
            Root = null;
        }
    }
}
