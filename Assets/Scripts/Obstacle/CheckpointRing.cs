
using UnityEngine;

public class CheckpointRing : MonoBehaviour
{
    [SerializeField] private Collider nextGateTrigger;
    private bool isCleared = false;

    private void OnTriggerEnter(Collider other)
    {
        if (isCleared)
        {
            return;
        }

        if (other.CompareTag("Player"))
        {
            isCleared = true;

            Debug.Log("Entered Checkpoint");

            // Update the checkpoint counter
            GameManager.Instance?.AddRing();

            if (nextGateTrigger != null)
                nextGateTrigger.enabled = true;

            // Hide the checkpoint after collecting it
            gameObject.SetActive(false);
        }
    }
}
