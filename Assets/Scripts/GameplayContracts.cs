namespace YesterdaysMe
{
    public enum PuzzleItemKind
    {
        Flashlight,
        Mirror,
        Receiver
    }

    public interface IGameplayInteractable
    {
        string GetInteractionPrompt(PlayerInteractor player);
        void Interact(PlayerInteractor player);
    }

    public interface ILightPowerTarget
    {
        void SetPowered(bool powered);
    }

    public interface IPressureTarget
    {
        void SetPressed(bool pressed);
    }
}
