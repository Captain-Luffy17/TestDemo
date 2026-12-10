using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace YesterdaysMe
{
    public sealed class BagPage : MonoBehaviour
    {
        public BagCell[] cells;
        public TMP_Text activeHand, header, title, type, description, weight, durability, notice, installed;
        public RectTransform weightFill, conditionFill, cursor;
        public string[] types = {"LIGHT SOURCE", "REFLECTOR", "RECEIVER"};
        [TextArea] public string[] descriptions = {"安装到灯座后，光束沿灯座的方向射出。", "装上镜面支架，改变光束的行进方向。", "安装在接收位置后，用光束照亮它来触发机关。"};
        public float weightScaleKg = 2f;
        public BagCell Source { get; private set; }
        public bool Dragging => Source;
        PlayerInteractor player;
        BagCell inspected;
        bool? metersVisible;
        public void Open(PlayerInteractor owner)
        {
            player = owner;
            inspected = cells[owner.RightActive ? 31 : 30];
            notice.text = string.Empty;
            Refresh();
        }
        void Refresh()
        {
            var inv = player.inventory;
            activeHand.text = player.RightActive ? "当前手 · R" : "当前手 · L";
            float kilograms = 0; int occupied = 0;
            foreach(var cell in cells)
            {
                var item = cell.IsHand ? inv.hands.Get(cell.Right) : inv.slots[cell.index];
                cell.graphic.item = item;
                cell.graphic.SetVerticesDirty();
                cell.count.text = item && !cell.graphic.dragged ? "1" : "";
                if (!item) continue;
                kilograms += item.Weight;
                if (!cell.IsHand) occupied++;
            }
            header.text = string.Format(CultureInfo.InvariantCulture,"INVENTORY · {0} / 30 · {1:0.0} kg",occupied,kilograms);
            var lines = new List<string>();
            foreach(var item in inv.installed) if(item && item.CurrentPlace) lines.Add(MistInterface.Current.itemNames[(int)item.ItemKind]+" · "+item.CurrentPlace.name);
            installed.text = lines.Count == 0 ? "" : "INSTALLED\n"+string.Join("\n",lines);
            Inspect(inspected);
        }
        public void Inspect(BagCell cell)
        {
            if(!player || !cell || Dragging) return;
            inspected = cell;
            var item = cell.graphic.item;
            int kind = item ? (int)item.ItemKind : 0;
            title.text = item ? MistInterface.Current.itemNames[kind] : cell.IsHand ? "空手" : "空格";
            type.text = item ? types[kind] : cell.IsHand ? (cell.Right ? "RIGHT HAND" : "LEFT HAND") : "STORAGE";
            description.text = item ? "<line-height=19.8px>"+descriptions[kind] : "";
            weight.text = item ? $"重量   {item.Weight:0.0} kg" : "";
            durability.text = item ? $"耐久   {item.Durability:P0}" : "";
            bool visible = item != null;
            if (metersVisible != visible) {
                metersVisible = visible;
                foreach (var meter in new[] { weightFill.parent, conditionFill.parent })
                    UIInterference.Instance.Reveal((RectTransform)meter, visible, meter.gameObject.SetActive);
            }
            weightFill.anchorMax = new Vector2(item ? Mathf.Clamp01(item.Weight/Mathf.Max(.01f,weightScaleKg)) : 0,1);
            conditionFill.anchorMax = new Vector2(item ? item.Durability : 0,1);
        }
        public void Click(BagCell cell)
        {
            if (!player) return;
            notice.text = "";
            if (cell.IsHand && cell.graphic.item) {
                bool ok = player.Unequip(cell.Right);
                UIAudio.Play(ok ? UICue.Unequip : UICue.Full);
                if (!ok) notice.text = "FULL";
            } else UIAudio.Play(UICue.Inspect);
            inspected = cell; Refresh();
        }
        public void StartDrag(BagCell cell, PointerEventData e)
        {
            UIAudio.Play(UICue.Drag); Inspect(cell); Source = cell; cell.graphic.dragged = true; cell.graphic.SetVerticesDirty(); cell.count.text = "";
            UIInterference.Instance?.SetBagDragging(true);
            cursor.gameObject.SetActive(true); MoveDrag(e);
        }
        public void MoveDrag(PointerEventData e)
        {
            var parent = (RectTransform)cursor.parent;
            if(RectTransformUtility.ScreenPointToWorldPointInRectangle(parent,e.position,e.pressEventCamera,out var point)) cursor.position = point;
        }
        public void DropOn(BagCell cell)
        {
            if (!Source) return;
            UIAudio.Play(player.EquipSlot(Source.index,cell.Right) ? UICue.Equip : UICue.CancelDrag);
            inspected = cell; notice.text = ""; FinishDrag();
        }
        public void StopDrag() { if (Source) UIAudio.Play(UICue.CancelDrag); FinishDrag(); }
        void FinishDrag()
        {
            if (!Source) return;
            Source.graphic.dragged = false; Source = null;
            cursor.gameObject.SetActive(false); UIInterference.Instance?.SetBagDragging(false);
            Refresh();
        }
        void OnDisable() { StopDrag(); }
    }
}
