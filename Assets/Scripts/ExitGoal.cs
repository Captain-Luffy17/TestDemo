using UnityEngine;
using UnityEngine.UI;

namespace YesterdaysMe
{
    public class ExitGoal : MonoBehaviour
    {
        [SerializeField] private Text messageText;

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<PlayerController>() == null)
                return;

            if (messageText == null)
                return;

            messageText.text = "Level 1 Complete\nYou left a little help behind.";
            messageText.gameObject.SetActive(true);
        }
    }
}
