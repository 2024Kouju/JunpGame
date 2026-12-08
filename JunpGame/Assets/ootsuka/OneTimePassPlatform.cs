
using UnityEngine;

[RequireComponent(typeof(Collider2D))]
[RequireComponent(typeof(PlatformEffector2D))]
public class OneTimePassPlatform : MonoBehaviour
{
    private PlatformEffector2D effector;
    private Collider2D platformCollider;

    private bool hasLanded = false;

    private void Awake()
    {
        effector = GetComponent<PlatformEffector2D>();
        platformCollider = GetComponent<Collider2D>();

        // 最初は下からすり抜け可能
        effector.useOneWay = true;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        // すでに乗ったことがある場合は何もしない
        if (hasLanded)
            return;

        // Playerタグのオブジェクトだけ判定
        if (!collision.gameObject.CompareTag("Player"))
            return;

        // プレイヤーが足場の上側にいるか確認
        if (collision.collider.bounds.min.y >=
            platformCollider.bounds.max.y - 0.15f)
        {
            hasLanded = true;

            // 一方通行を解除して普通の足場にする
            effector.useOneWay = false;

            Debug.Log("足場が通常の足場に変化しました！");
        }
    }
}
