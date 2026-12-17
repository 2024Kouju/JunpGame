
using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class TarzanRopeTrigger : MonoBehaviour
{
    [Header("ロープ設定")]
    public Transform ropeAnchor;

    public float swingForce = 12f;

    private BoxCollider2D triggerCollider;

    private void Awake()
    {
        triggerCollider = GetComponent<BoxCollider2D>();
        triggerCollider.isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryGrab(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryGrab(other);
    }

    private void TryGrab(Collider2D other)
    {
        if (ropeAnchor == null)
            return;

        PlayerMove player =
            other.GetComponentInParent<PlayerMove>();

        if (player == null)
            return;

        // オンライン版はサーバーだけで掴む
        if (player.IsSpawned && !player.IsServer)
            return;

        player.TryGrabTarzanRope(
            ropeAnchor.position,
            swingForce
        );
    }
}
