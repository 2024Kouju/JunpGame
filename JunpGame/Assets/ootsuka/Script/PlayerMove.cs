
using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Collider2D))]
public class PlayerMove : NetworkBehaviour
{
    [Header("Move Settings")]
    public float moveSpeed = 5f;
    public float startSpacing = 1f;

    [Header("Jump Settings")]
    public float jumpForce = 7f;

    [Header("Spring Settings")]
    public float springJumpForce = 15f;

    [Header("Fast Fall Settings")]
    public float gravityIncrease = 0.01f;
    public float maxGravityScale = 5f;

    private float normalGravityScale;
    private bool fastFallInput = false;

    [Header("Slippery Floor Settings")]
    public float slipperyAcceleration = 20f;

    private bool isSlippery = false;
    private float slipperyFriction = 0.98f;

    [Header("GameScene Spawn")]
    public float spawnY = -1f;

    [Header("Animation Settings")]
    public float animationPlaybackSpeed = 1f;

    [Header("Stomp Settings")]
    public float stompJumpForce = 9f;
    public float headHuntJumpForce = 15f;
    public float stompTopTolerance = 0.2f;
    public float stompInputBufferTime = 0.15f;
    public float headHuntWindow = 0.15f;

    [Header("Debug Settings")]
    [SerializeField] private bool debugMode = false;

    private float stompInputBufferTimer = 0f;
    private float stompOpportunityTimer = 0f;
    private bool stompOpportunityActive = false;

    private float verticalVelocityBeforePhysics = 0f;

    private HashSet<Collider2D> stompContacts =
        new HashSet<Collider2D>();

    private Rigidbody2D rb;
    private Collider2D playerCollider;
    private Animator animator;
    private SpriteRenderer spriteRenderer;
    private LobbyPlayer lobbyPlayer;

    private Vector2 moveInput;
    private bool isGrounded = false;

    private Vector3 previousPosition;

    private HashSet<Collider2D> groundColliders =
        new HashSet<Collider2D>();

    private NetworkVariable<bool> Grounded =
        new NetworkVariable<bool>(
            false,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    private bool IsGameScene()
    {
        return SceneManager.GetActiveScene().name == "GameScene";
    }

    // 滑る床から呼び出される
    public void SetSlippery(bool slippery, float friction)
    {
        isSlippery = slippery;
        slipperyFriction = Mathf.Clamp01(friction);
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        playerCollider = GetComponent<Collider2D>();
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();
        lobbyPlayer = GetComponent<LobbyPlayer>();

        rb.constraints = RigidbodyConstraints2D.FreezeRotation;

        normalGravityScale = rb.gravityScale;

        if (animator != null)
        {
            animator.speed = animationPlaybackSpeed;
        }
    }

    public override void OnNetworkSpawn()
    {
        previousPosition = transform.position;

        if (IsServer)
        {
            NetworkManager.SceneManager.OnLoadEventCompleted
                -= OnSceneLoadCompleted;

            NetworkManager.SceneManager.OnLoadEventCompleted
                += OnSceneLoadCompleted;
        }
    }

    private void Update()
    {
        if (!IsGameScene())
            return;

        // デバッグモード
        if (debugMode)
        {
            UpdateAnimation();

            float x = 0f;

            if (Input.GetKey(KeyCode.A))
                x = -1f;

            if (Input.GetKey(KeyCode.D))
                x = 1f;

            moveInput = new Vector2(x, 0f);

            fastFallInput = Input.GetKey(KeyCode.S);

            if (Input.GetKeyDown(KeyCode.W))
            {
                if (isGrounded)
                {
                    rb.velocity = new Vector2(
                        rb.velocity.x,
                        jumpForce
                    );

                    ClearGroundContacts();
                }
            }

            return;
        }

        if (!IsSpawned)
            return;

        UpdateAnimation();

        if (!IsOwner)
            return;

        float inputX = 0f;

        if (Input.GetKey(KeyCode.A))
            inputX = -1f;

        if (Input.GetKey(KeyCode.D))
            inputX = 1f;

        fastFallInput = Input.GetKey(KeyCode.S);

        SendInputServerRpc(
            new Vector2(inputX, 0f),
            fastFallInput
        );

        if (Input.GetKeyDown(KeyCode.W))
            JumpServerRpc();
    }

    // アニメーション更新
    private void UpdateAnimation()
    {
        if (animator == null || !animator.enabled)
            return;

        if (spriteRenderer == null)
            return;

        float deltaX =
            transform.position.x - previousPosition.x;

        float speed =
            Mathf.Abs(deltaX) /
            Mathf.Max(Time.deltaTime, 0.0001f);

        animator.SetFloat("Speed", speed);

        animator.SetBool(
            "Grounded",
            debugMode ? isGrounded : Grounded.Value
        );

        bool reverseFlipDirection = false;

        if (lobbyPlayer != null)
        {
            int characterIndex =
                lobbyPlayer.SelectedCharacter.Value;

            reverseFlipDirection =
                characterIndex == 1 ||
                characterIndex == 2;
        }

        if (deltaX > 0.001f)
        {
            spriteRenderer.flipX = !reverseFlipDirection;
        }
        else if (deltaX < -0.001f)
        {
            spriteRenderer.flipX = reverseFlipDirection;
        }

        previousPosition = transform.position;
    }

    // 移動情報をサーバーへ送信
    [ServerRpc(Delivery = RpcDelivery.Unreliable)]
    private void SendInputServerRpc(
        Vector2 input,
        bool fastFall
    )
    {
        if (!IsGameScene())
            return;

        moveInput = input;
        fastFallInput = fastFall;
    }

    // ジャンプ処理
    [ServerRpc]
    private void JumpServerRpc()
    {
        if (!IsGameScene())
            return;

        if (isGrounded)
        {
            rb.velocity = new Vector2(
                rb.velocity.x,
                jumpForce
            );

            ClearGroundContacts();
            return;
        }

        if (stompOpportunityActive &&
            stompOpportunityTimer > 0f)
        {
            HeadHuntJump();
            return;
        }

        stompInputBufferTimer = stompInputBufferTime;
    }

    // 頭狩り成功時の大ジャンプ
    private void HeadHuntJump()
    {
        rb.velocity = new Vector2(
            rb.velocity.x,
            headHuntJumpForce
        );

        stompOpportunityActive = false;
        stompOpportunityTimer = 0f;
        stompInputBufferTimer = 0f;

        Debug.Log("頭狩り成功！大ジャンプ！");
    }

    private void FixedUpdate()
    {
        if (!IsGameScene())
            return;

        if (!debugMode && (!IsSpawned || !IsServer))
            return;

        // Wキー入力の受付時間を減らす
        if (stompInputBufferTimer > 0f)
        {
            stompInputBufferTimer -= Time.fixedDeltaTime;
        }

        // 踏みつけ後の頭狩り受付時間
        if (stompOpportunityActive)
        {
            stompOpportunityTimer -= Time.fixedDeltaTime;

            if (stompOpportunityTimer <= 0f)
            {
                stompOpportunityTimer = 0f;
                stompOpportunityActive = false;
            }
        }

        // 横移動
        if (isSlippery)
        {
            if (Mathf.Abs(moveInput.x) > 0.01f)
            {
                // 氷の上では徐々に加速する
                float targetSpeed =
                    moveInput.x * moveSpeed;

                float newSpeed = Mathf.MoveTowards(
                    rb.velocity.x,
                    targetSpeed,
                    slipperyAcceleration * Time.fixedDeltaTime
                );

                rb.velocity = new Vector2(
                    newSpeed,
                    rb.velocity.y
                );
            }
            else
            {
                // キーを離しても慣性で滑る
                float newSpeed =
                    rb.velocity.x * slipperyFriction;

                if (Mathf.Abs(newSpeed) < 0.05f)
                    newSpeed = 0f;

                rb.velocity = new Vector2(
                    newSpeed,
                    rb.velocity.y
                );
            }
        }
        else
        {
            // 通常の床
            rb.velocity = new Vector2(
                moveInput.x * moveSpeed,
                rb.velocity.y
            );
        }

        // Sキーを押している間、空中で重力を増やす
        if (!isGrounded && fastFallInput)
        {
            rb.gravityScale += gravityIncrease;

            rb.gravityScale = Mathf.Min(
                rb.gravityScale,
                maxGravityScale
            );
        }
        else
        {
            rb.gravityScale = normalGravityScale;
        }

        verticalVelocityBeforePhysics = rb.velocity.y;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if ((!debugMode && !IsServer) || !IsGameScene())
            return;

        if (TryStompPlayer(collision))
            return;

        // バネに着地したとき
        if (collision.collider.CompareTag("Spring"))
        {
            if (rb.velocity.y <= 0f &&
                rb.position.y > collision.transform.position.y)
            {
                rb.velocity = new Vector2(
                    rb.velocity.x,
                    springJumpForce
                );

                ClearGroundContacts();

                Debug.Log("バネでジャンプ！");
            }

            return;
        }

        // 通常の足場
        if (collision.collider.CompareTag("Ground"))
        {
            UpdateGroundContact(collision);
        }
    }

    private void OnCollisionStay2D(Collision2D collision)
    {
        if ((!debugMode && !IsServer) || !IsGameScene())
            return;

        if (TryStompPlayer(collision))
            return;

        if (collision.collider.CompareTag("Ground"))
        {
            UpdateGroundContact(collision);
        }
    }

    private void OnCollisionExit2D(Collision2D collision)
    {
        if ((!debugMode && !IsServer) || !IsGameScene())
            return;

        stompContacts.Remove(collision.collider);

        if (collision.collider.CompareTag("Ground"))
        {
            groundColliders.Remove(collision.collider);
            UpdateGroundedState();
        }
    }

    // プレイヤーを踏みつけたか確認
    private bool TryStompPlayer(Collision2D collision)
    {
        if (!IsServer || !IsGameScene())
            return false;

        PlayerMove otherPlayer =
            collision.collider.GetComponentInParent<PlayerMove>();

        if (otherPlayer == null || otherPlayer == this)
            return false;

        if (!otherPlayer.IsSpawned)
            return false;

        if (otherPlayer.playerCollider == null)
            return false;

        if (verticalVelocityBeforePhysics >= -0.1f)
            return false;

        if (stompContacts.Contains(collision.collider))
            return false;

        float otherTop =
            otherPlayer.playerCollider.bounds.max.y;

        float myBottom =
            playerCollider.bounds.min.y;

        float heightDifference = myBottom - otherTop;

        if (heightDifference < -stompTopTolerance ||
            heightDifference > stompTopTolerance * 2f)
        {
            return false;
        }

        bool fromAbove = false;

        foreach (ContactPoint2D contact in collision.contacts)
        {
            if (contact.normal.y > 0.3f)
            {
                fromAbove = true;
                break;
            }
        }

        if (!fromAbove)
            return false;

        stompContacts.Add(collision.collider);

        ClearGroundContacts();

        // 通常の小さなジャンプ
        rb.velocity = new Vector2(
            rb.velocity.x,
            stompJumpForce
        );

        // 頭狩り受付を開始
        stompOpportunityActive = true;
        stompOpportunityTimer = headHuntWindow;

        // 踏みつけ前にWキーが押されていた場合
        if (stompInputBufferTimer > 0f)
        {
            HeadHuntJump();
        }

        Debug.Log("プレイヤーを踏みつけた！");

        return true;
    }

    // 足場との接触状態を更新
    private void UpdateGroundContact(Collision2D collision)
    {
        bool standingOnGround = false;

        foreach (ContactPoint2D contact in collision.contacts)
        {
            if (contact.normal.y > 0.5f)
            {
                standingOnGround = true;
                break;
            }
        }

        if (rb.velocity.y > 0.1f)
            return;

        if (standingOnGround)
        {
            groundColliders.Add(collision.collider);
        }

        UpdateGroundedState();
    }

    // 接地状態を更新
    private void UpdateGroundedState()
    {
        groundColliders.RemoveWhere(
            collider => collider == null
        );

        isGrounded = groundColliders.Count > 0;

        if (!debugMode)
            Grounded.Value = isGrounded;
    }

    // 接地状態を解除
    private void ClearGroundContacts()
    {
        groundColliders.Clear();

        isGrounded = false;

        if (!debugMode)
            Grounded.Value = false;
    }

    // GameSceneへの移動完了時
    private void OnSceneLoadCompleted(
        string sceneName,
        LoadSceneMode loadSceneMode,
        List<ulong> clientsCompleted,
        List<ulong> clientsTimedOut)
    {
        if (sceneName != "GameScene")
            return;

        if (!IsServer)
            return;

        var connectedIds =
            NetworkManager.Singleton.ConnectedClientsIds;

        ulong[] clientIds =
            new ulong[connectedIds.Count];

        for (int i = 0; i < connectedIds.Count; i++)
        {
            clientIds[i] = connectedIds[i];
        }

        Array.Sort(clientIds);

        int playerIndex =
            Array.IndexOf(clientIds, OwnerClientId);

        // 左から等間隔に配置
        float x =
            (playerIndex - (clientIds.Length - 1) / 2f)
            * startSpacing;

        transform.position = new Vector3(
            x,
            spawnY,
            0f
        );

        rb.velocity = Vector2.zero;
        rb.gravityScale = normalGravityScale;

        moveInput = Vector2.zero;
        fastFallInput = false;

        isSlippery = false;
        slipperyFriction = 0.98f;

        stompInputBufferTimer = 0f;
        stompOpportunityTimer = 0f;
        stompOpportunityActive = false;

        stompContacts.Clear();

        ClearGroundContacts();

        previousPosition = transform.position;
    }

    public override void OnNetworkDespawn()
    {
        if (IsServer &&
            NetworkManager != null &&
            NetworkManager.SceneManager != null)
        {
            NetworkManager.SceneManager.OnLoadEventCompleted
                -= OnSceneLoadCompleted;
        }

        moveInput = Vector2.zero;
        fastFallInput = false;

        isSlippery = false;

        if (rb != null)
            rb.gravityScale = normalGravityScale;

        stompInputBufferTimer = 0f;
        stompOpportunityTimer = 0f;
        stompOpportunityActive = false;

        stompContacts.Clear();

        ClearGroundContacts();
    }
}
