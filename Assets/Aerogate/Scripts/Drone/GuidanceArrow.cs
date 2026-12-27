using UnityEngine;

public class GuidanceArrow : MonoBehaviour
{
    public Transform currentTarget; // Next gate or FinishPad
    public float turnSpeed = 8f;
    public bool keepHorizontal = false;

    private void LateUpdate()
    {
        if (currentTarget == null)
        {
            gameObject.SetActive(false);
            return;
        }

        Vector3 direction = currentTarget.position - transform.position;
        if (keepHorizontal)
        {
            direction.y = 0f;
        }

        if (direction.sqrMagnitude < 0.01f) return;

        Quaternion goalRotation = Quaternion.LookRotation(direction.normalized);
        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            goalRotation,
            turnSpeed * Time.deltaTime
        );
    }

    public void SetTarget(Transform newTarget)
    {
        currentTarget = newTarget;
        gameObject.SetActive(newTarget != null);
    }
}