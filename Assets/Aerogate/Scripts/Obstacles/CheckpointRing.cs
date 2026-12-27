
using UnityEngine;

public class CheckpointRing : MonoBehaviour
{
    // The segments sit two local units from the center and are 0.18 units thick.
    private const float OpeningRadius = 1.91f;
    [SerializeField] private Collider nextGateTrigger;
    private bool isCleared = false;

    private void OnTriggerStay(Collider other)
    {
        if (isCleared || GameManager.Instance?.isFreeFlight == true)
        {
            return;
        }

        if (other.CompareTag("Player"))
        {
            // Ignore the corners of the box trigger outside the circular opening.
            Vector3 center = transform.InverseTransformPoint(other.bounds.center);
            if (center.x * center.x + center.y * center.y > OpeningRadius * OpeningRadius)
                return;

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
