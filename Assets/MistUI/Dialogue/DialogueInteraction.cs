using UnityEngine;

namespace YesterdaysMe
{
    // Attach to an interactable (or its parent). The id must match an onInteract entry.
    public sealed class DialogueInteraction : MonoBehaviour
    {
        public string dialogueId;
        public void Notify() => DialogueDirector.Current?.Trigger("onInteract", dialogueId);
    }
}
