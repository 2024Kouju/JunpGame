using UnityEngine;

public class RopeGrabber : MonoBehaviour
{
    private FixedJoint2D grabJoint;

    private void Start()
    {
        grabJoint = gameObject.AddComponent<FixedJoint2D>();
        grabJoint.enabled = false;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Rope"))
        {
            grabJoint.connectedBody =
                other.attachedRigidbody;

            grabJoint.enabled = true;
        }
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.W))
        {
            grabJoint.enabled = false;
        }
    }
}