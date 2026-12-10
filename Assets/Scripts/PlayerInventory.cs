using System;
using System.Collections.Generic;

namespace YesterdaysMe
{
    public sealed class PlayerInventory
    {
        public sealed class Hands
        {
            public CarryablePuzzleItem left, right;
            public CarryablePuzzleItem Get(bool useRight) => useRight ? right : left;
            public void Set(bool useRight, CarryablePuzzleItem item)
            {
                if (useRight) right = item;
                else left = item;
            }
        }

        public readonly CarryablePuzzleItem[] slots = new CarryablePuzzleItem[30];
        public readonly Hands hands = new Hands();
        public readonly List<CarryablePuzzleItem> installed = new List<CarryablePuzzleItem>();
        public int FirstFree() => Array.FindIndex(slots, item => !item);
    }
}
