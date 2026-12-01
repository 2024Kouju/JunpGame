using UnityEngine;

// 乗ると1秒後に消えて一定時間後に復活するブロック
public class DisappearingBlock : MonoBehaviour
{
    [Header("復活までの時間")]
    public float respawnTime = 3f;

    [Header("消えるまでの時間")]
    public float disappearDelay = 1f;

    [Header("消える時の効果音")]
    public AudioClip disappearSE;

    private SpriteRenderer spriteRenderer;
    private Collider2D blockCollider;

    // 消滅処理中か
    private bool isDisappearing = false;

    void Start()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
        blockCollider = GetComponent<Collider2D>();
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        // プレイヤーが上から乗った時
        if (collision.gameObject.CompareTag("Player") && !isDisappearing)
        {
            foreach (ContactPoint2D point in collision.contacts)
            {
                if (point.normal.y < -0.5f)
                {
                    isDisappearing = true;

                    // 1秒後に消滅
                    Invoke(nameof(StartDisappear), disappearDelay);

                    break;
                }
            }
        }
    }

    // 消滅処理
    void StartDisappear()
    {
        // 効果音再生
        if (disappearSE != null)
        {
            AudioSource.PlayClipAtPoint(
                disappearSE,
                transform.position
            );
        }

        // 見た目を消す
        spriteRenderer.enabled = false;

        // 当たり判定を消す
        blockCollider.enabled = false;

        // 一定時間後に復活
        Invoke(nameof(Respawn), respawnTime);
    }

    // 復活処理
    void Respawn()
    {
        spriteRenderer.enabled = true;
        blockCollider.enabled = true;

        isDisappearing = false;
    }
}