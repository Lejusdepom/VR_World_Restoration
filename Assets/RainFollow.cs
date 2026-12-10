using UnityEngine;

public class RainFollow : MonoBehaviour
{
    public Transform playerCamera;
    private float heightOffset;

    void Start()
    {
        if (playerCamera == null)
        {
            Debug.LogError("Assign the player camera to RainFollow.", this);
            enabled = false;
            return;
        }

        heightOffset = transform.position.y - playerCamera.position.y;
    }

    void LateUpdate()
    {
        Vector3 position = playerCamera.position;
        position.y += heightOffset;
        transform.position = position;
    }
}