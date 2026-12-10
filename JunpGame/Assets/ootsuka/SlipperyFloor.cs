
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
public class SlipperyFloor : MonoBehaviour
{
    [Header("ääÇËê›íË")]
    [Range(0f, 1f)]
    public float friction = 0.98f;

    private void OnCollisionStay2D(Collision2D collision)
    {
        PlayerMove player =
            collision.gameObject.GetComponent<PlayerMove>();

        if (player != null)
        {
            player.SetSlippery(true, friction);
        }
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        PlayerMove player =
            collision.gameObject.GetComponent<PlayerMove>();

        if (player != null)
        {
            player.SetSlippery(false, 1f);
        }
    }
}
