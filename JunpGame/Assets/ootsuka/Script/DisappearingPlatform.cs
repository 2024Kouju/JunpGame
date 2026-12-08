
using UnityEngine;
using Unity.Netcode;
using System.Collections;

public class DisappearingPlatform : NetworkBehaviour
{
    [Header("消えるまでの時間")]
    public float disappearTime = 2f;

    [Header("復活するまでの時間")]
    public float respawnTime = 3f;

    [Header("足場の設定")]
    public Collider2D platformCollider;
    public SpriteRenderer platformRenderer;

    private bool isTriggered = false;

    // 初期位置
    private Vector3 startPosition;

    // 消える状態をネットワーク同期
    private NetworkVariable<bool> isVisible =
        new NetworkVariable<bool>(
            true,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    private Coroutine disappearCoroutine;

    private void Start()
    {
        startPosition = transform.position;

        if (platformCollider == null)
            platformCollider = GetComponent<Collider2D>();

        if (platformRenderer == null)
            platformRenderer = GetComponent<SpriteRenderer>();
    }

    public override void OnNetworkSpawn()
    {
        isVisible.OnValueChanged += OnVisibilityChanged;
        UpdateVisibility(isVisible.Value);
    }

    public override void OnNetworkDespawn()
    {
        isVisible.OnValueChanged -= OnVisibilityChanged;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (!IsAuthority())
            return;

        if (!collision.gameObject.CompareTag("DebugPlayer"))
            return;

        if (isTriggered)
            return;

        // 上から乗った場合だけ反応
        foreach (ContactPoint2D contact in collision.contacts)
        {
            if (contact.normal.y < -0.5f)
            {
                isTriggered = true;
                disappearCoroutine = StartCoroutine(DisappearProcess());
                break;
            }
        }
    }

    private bool IsAuthority()
    {
        NetworkManager manager = NetworkManager.Singleton;

        // オフライン
        if (manager == null || !manager.IsListening)
            return true;

        // オンラインはHostのみ
        return IsServer;
    }

    private IEnumerator DisappearProcess()
    {
        // 消えるまで待機
        yield return new WaitForSeconds(disappearTime);

        // 足場を消す
        if (NetworkManager.Singleton != null &&
            NetworkManager.Singleton.IsListening)
        {
            isVisible.Value = false;
        }
        else
        {
            UpdateVisibility(false);
        }

        // 復活まで待機
        yield return new WaitForSeconds(respawnTime);

        // 初期位置に戻す
        transform.position = startPosition;

        // 足場を復活
        if (NetworkManager.Singleton != null &&
            NetworkManager.Singleton.IsListening)
        {
            isVisible.Value = true;
        }
        else
        {
            UpdateVisibility(true);
        }

        isTriggered = false;
        disappearCoroutine = null;
    }

    private void OnVisibilityChanged(bool oldValue, bool newValue)
    {
        UpdateVisibility(newValue);
    }

    private void UpdateVisibility(bool visible)
    {
        if (platformCollider != null)
            platformCollider.enabled = visible;

        if (platformRenderer != null)
            platformRenderer.enabled = visible;
    }
}
