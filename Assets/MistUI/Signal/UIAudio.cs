namespace YesterdaysMe
{
    public enum UICue { Focus, Open, Back, Enter, SnapBegin, SnapEnd, Adjust, Inspect, Drag, Equip, Unequip, Full, CancelDrag, Advance, ConfirmExit, Home, View, Slot, Record, SaveRecording, Playback }
    public static class UIAudio
    {
        // Central audio handoff. The project has no interaction clips assigned yet.
        public static void Play(UICue cue) { }
        public static void PlayShutdown() { }
    }
}

