
using UnityEngine;
using Unity.Netcode;

public class NetBouncingBall : MonoBehaviour
{
    [Header("反発する力")]
    public float bounceForce = 10f;

    private void OnCollisionEnter2D(Collision2D collision)
    {
        NetworkManager manager = NetworkManager.Singleton;

        // オンライン時はHostだけが処理
        bool isOnline = manager != null && manager.IsListening;

        if (isOnline && !manager.IsServer)
            return;

        // プレイヤーを取得
        PlayerMove player =
            collision.collider.GetComponentInParent<PlayerMove>();

        if (player == null)
            return;

        Rigidbody2D playerRb =
            player.GetComponent<Rigidbody2D>();

        if (playerRb == null)
            return;

        // ボールの中心位置
        Vector2 ballCenter = transform.position;

        // プレイヤーの中心位置
        Vector2 playerCenter = playerRb.worldCenterOfMass;

        // ボールの中心からプレイヤーの方向を計算
        Vector2 direction =
            (playerCenter - ballCenter).normalized;

        // 反発方向に速度を与える
        playerRb.velocity = Vector2.zero;

        playerRb.AddForce(
            direction * bounceForce,
            ForceMode2D.Impulse
        );
    }
}
