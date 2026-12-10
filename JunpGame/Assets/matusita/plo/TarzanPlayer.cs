using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class TarzanPlayer : MonoBehaviour
{
    private Rigidbody2D rb;
    private DistanceJoint2D ropeJoint;

    private void Start()
    {
        rb = GetComponent<Rigidbody2D>();

        // ÉvÉåÉCÉÑÅ[Ç…JointÇí«â¡
        ropeJoint = gameObject.AddComponent<DistanceJoint2D>();
        ropeJoint.enabled = false;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Rope"))
        {
            GrabRope(other.transform);
        }
    }

    void GrabRope(Transform rope)
    {
        ropeJoint.connectedBody = rope.GetComponent<Rigidbody2D>();
        ropeJoint.autoConfigureDistance = true;
        ropeJoint.enabled = true;
    }

    private void Update()
    {
        // WÇ≈ó£Ç∑
        if (Input.GetKeyDown(KeyCode.W))
        {
            ropeJoint.enabled = false;
        }

        if (Input.GetKey(KeyCode.A))
        {
            rb.AddForce(Vector2.left * 15f);
        }

        if (Input.GetKey(KeyCode.D))
        {
            rb.AddForce(Vector2.right * 15f);
        }

        if (Input.GetKeyDown(KeyCode.W))
        {
            ropeJoint.enabled = false;
        }
    }


}