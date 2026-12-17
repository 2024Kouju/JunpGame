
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

    // =================================
    // ターザンロープ設定
    // =================================

    [Header("Tarzan Rope Settings")]
    public float tarzanSwingForce = 12f;

    private bool debugTarzanSwinging = false;
    private float tarzanInput = 0f;
    private DistanceJoint2D tarzanJoint;

    private Vector2 debugTarzanAnchorPosition;

    private NetworkVariable<bool> TarzanSwinging =
        new NetworkVariable<bool>(
            false,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    private NetworkVariable<Vector2> TarzanAnchorPosition =
        new NetworkVariable<Vector2>(
            Vector2.zero,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    // ロープ描画用の情報
    public bool TarzanSwingingForVisual
    {
        get { return IsTarzanSwinging(); }
    }

    public Vector2 TarzanAnchorForVisual
    {
        get
        {
            return IsSpawned
                ? TarzanAnchorPosition.Value
                : debugTarzanAnchorPosition;
        }
    }

    public Vector2 TarzanPlayerPointForVisual
    {
        get
        {
            return rb != null
                ? rb.worldCenterOfMass
                : (Vector2)transform.position;
        }
    }

    // =================================
    // 内部変数
    // =================================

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

    private Vector2 moveInput;

    private bool isGrounded = false;

    private HashSet<Collider2D> groundColliders =
        new HashSet<Collider2D>();

    // =================================
    // アニメーション同期
    // =================================

    private NetworkVariable<float> NetworkAnimationSpeed =
        new NetworkVariable<float>(
            0f,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    // =================================
    // 接地状態同期
    // =================================

    private NetworkVariable<bool> Grounded =
        new NetworkVariable<bool>(
            false,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    // =================================
    // シーン判定
    // =================================

    private bool IsGameScene()
    {
        return SceneManager.GetActiveScene().name == "GameScene";
    }

    // =================================
    // ターザンロープ状態取得
    // =================================

    private bool IsTarzanSwinging()
    {
        if (IsSpawned)
            return TarzanSwinging.Value;

        return debugTarzanSwinging;
    }

    // =================================
    // 滑る床から呼び出される
    // =================================

    public void SetSlippery(bool slippery, float friction)
    {
        isSlippery = slippery;
        slipperyFriction = Mathf.Clamp01(friction);
    }

    // =================================
    // 初期化
    // =================================

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        playerCollider = GetComponent<Collider2D>();
        animator = GetComponent<Animator>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        rb.constraints = RigidbodyConstraints2D.FreezeRotation;

        normalGravityScale = rb.gravityScale;

        if (animator != null)
            animator.speed = animationPlaybackSpeed;
    }

    // =================================
    // Network Spawn
    // =================================

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            NetworkManager.SceneManager.OnLoadEventCompleted
                -= OnSceneLoadCompleted;

            NetworkManager.SceneManager.OnLoadEventCompleted
                += OnSceneLoadCompleted;
        }
    }

    // =================================
    // Update
    // =================================

    private void Update()
    {
        if (!IsGameScene())
            return;

        // デバッグモード
        if (debugMode)
        {
            float x = 0f;

            if (Input.GetKey(KeyCode.A))
                x = -1f;

            if (Input.GetKey(KeyCode.D))
                x = 1f;

            moveInput = new Vector2(x, 0f);

            if (debugTarzanSwinging)
            {
                tarzanInput = x;
                fastFallInput = false;

                UpdateAnimation();

                if (Input.GetKeyDown(KeyCode.Space))
                    ReleaseTarzanRope();

                return;
            }

            fastFallInput = Input.GetKey(KeyCode.S);

            UpdateAnimation();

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

        // 他プレイヤー
        if (!IsOwner)
        {
            UpdateAnimation();
            return;
        }

        // ターザンロープ中
        if (TarzanSwinging.Value)
        {
            float swingX = 0f;

            if (Input.GetKey(KeyCode.A))
                swingX = -1f;

            if (Input.GetKey(KeyCode.D))
                swingX = 1f;

            moveInput = new Vector2(swingX, 0f);
            tarzanInput = swingX;
            fastFallInput = false;

            UpdateAnimation();

            SendInputServerRpc(
                new Vector2(swingX, 0f),
                false
            );

            if (Input.GetKeyDown(KeyCode.Space))
                ReleaseTarzanRopeServerRpc();

            return;
        }

        // 通常移動入力
        float inputX = 0f;

        if (Input.GetKey(KeyCode.A))
            inputX = -1f;

        if (Input.GetKey(KeyCode.D))
            inputX = 1f;

        moveInput = new Vector2(inputX, 0f);

        UpdateAnimation();

        fastFallInput = Input.GetKey(KeyCode.S);

        SendInputServerRpc(
            new Vector2(inputX, 0f),
            fastFallInput
        );

        // ジャンプ
        if (Input.GetKeyDown(KeyCode.W))
            JumpServerRpc();
    }

    // =================================
    // アニメーション更新
    // =================================

    private void UpdateAnimation()
    {
        if (animator == null)
            return;

        float animationInput;

        if (IsOwner || debugMode)
            animationInput = moveInput.x;
        else
            animationInput = NetworkAnimationSpeed.Value;

        bool grounded = debugMode
            ? isGrounded
            : Grounded.Value;

        animator.SetBool("Grounded", grounded);

        float animationSpeed = 0f;

        if (grounded && !IsTarzanSwinging())
            animationSpeed = Mathf.Abs(animationInput);

        if (animationSpeed < 0.1f)
            animationSpeed = 0f;

        animator.SetFloat(
            "Speed",
            animationSpeed,
            0.15f,
            Time.deltaTime
        );

        if (spriteRenderer != null)
        {
            if (animationInput > 0.01f)
                spriteRenderer.flipX = true;
            else if (animationInput < -0.01f)
                spriteRenderer.flipX = false;
        }
    }

    // =================================
    // 移動情報をサーバーへ送信
    // =================================

    [ServerRpc(Delivery = RpcDelivery.Unreliable)]
    private void SendInputServerRpc(Vector2 input, bool fastFall)
    {
        if (!IsGameScene())
            return;

        moveInput = input;
        fastFallInput = fastFall;
    }

    // =================================
    // ジャンプ処理
    // =================================

    [ServerRpc]
    private void JumpServerRpc()
    {
        if (!IsGameScene())
            return;

        if (IsTarzanSwinging())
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

    // =================================
    // 頭狩り成功時の大ジャンプ
    // =================================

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

    // =================================
    // ターザンロープを掴む
    // =================================

    public bool TryGrabTarzanRope(
        Vector2 anchorPosition,
        float swingForce
    )
    {
        if (!IsGameScene())
            return false;

        if (IsTarzanSwinging())
            return false;

        if (!IsSpawned && !debugMode)
            return false;

        if (IsSpawned && !IsServer)
            return false;

        if (rb.bodyType != RigidbodyType2D.Dynamic)
            return false;

        tarzanSwingForce = swingForce;

        float distance = Vector2.Distance(
            rb.worldCenterOfMass,
            anchorPosition
        );

        tarzanJoint =
            gameObject.AddComponent<DistanceJoint2D>();

        tarzanJoint.autoConfigureConnectedAnchor = false;
        tarzanJoint.connectedBody = null;
        tarzanJoint.connectedAnchor = anchorPosition;
        tarzanJoint.autoConfigureDistance = false;
        tarzanJoint.distance = Mathf.Max(0.1f, distance);
        tarzanJoint.maxDistanceOnly = false;
        tarzanJoint.enableCollision = false;

        if (IsSpawned)
        {
            TarzanAnchorPosition.Value = anchorPosition;
            TarzanSwinging.Value = true;
        }
        else
        {
            debugTarzanAnchorPosition = anchorPosition;
            debugTarzanSwinging = true;
        }

        tarzanInput = 0f;
        moveInput = Vector2.zero;
        fastFallInput = false;

        stompInputBufferTimer = 0f;
        stompOpportunityTimer = 0f;
        stompOpportunityActive = false;

        ClearGroundContacts();

        Debug.Log("ターザンロープを掴みました！");

        return true;
    }

    // =================================
    // ターザンロープを離す
    // =================================

    public void ReleaseTarzanRope()
    {
        if (IsSpawned && !IsServer)
            return;

        if (!IsTarzanSwinging())
            return;

        if (tarzanJoint != null)
        {
            Destroy(tarzanJoint);
            tarzanJoint = null;
        }

        if (IsSpawned)
            TarzanSwinging.Value = false;
        else
            debugTarzanSwinging = false;

        moveInput = Vector2.zero;
        tarzanInput = 0f;

        // 速度を維持して飛び出す
        Debug.Log("ターザンロープを離しました！");
    }

    // =================================
    // オンライン版のロープ解除
    // =================================

    [ServerRpc]
    private void ReleaseTarzanRopeServerRpc()
    {
        ReleaseTarzanRope();
    }

    // =================================
    // 物理処理
    // =================================

    private void FixedUpdate()
    {
        if (!IsGameScene())
            return;

        if (IsSpawned && !IsServer)
            return;

        if (!IsSpawned && !debugMode)
            return;

        // ターザンロープ中
        if (IsTarzanSwinging())
        {
            if (tarzanJoint != null)
            {
                rb.AddForce(
                    Vector2.right *
                    moveInput.x *
                    tarzanSwingForce
                );
            }

            verticalVelocityBeforePhysics = rb.velocity.y;

            if (IsSpawned && IsServer)
                NetworkAnimationSpeed.Value = 0f;

            return;
        }

        // Wキー入力受付時間
        if (stompInputBufferTimer > 0f)
            stompInputBufferTimer -= Time.fixedDeltaTime;

        // 頭狩り受付時間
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
                float targetSpeed = moveInput.x * moveSpeed;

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
                float newSpeed = rb.velocity.x * slipperyFriction;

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
            rb.velocity = new Vector2(
                moveInput.x * moveSpeed,
                rb.velocity.y
            );
        }

        // Sキー高速落下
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

        // アニメーション情報同期
        if (IsSpawned && IsServer)
        {
            float input = moveInput.x;

            if (Mathf.Abs(input) < 0.01f)
                input = 0f;

            NetworkAnimationSpeed.Value = input;
        }
    }

    // =================================
    // 衝突開始
    // =================================

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if ((!debugMode && !IsServer) || !IsGameScene())
            return;

        if (IsTarzanSwinging())
            return;

        if (TryStompPlayer(collision))
            return;

        // バネ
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
            UpdateGroundContact(collision);
    }

    // =================================
    // 衝突継続
    // =================================

    private void OnCollisionStay2D(Collision2D collision)
    {
        if ((!debugMode && !IsServer) || !IsGameScene())
            return;

        if (IsTarzanSwinging())
            return;

        if (TryStompPlayer(collision))
            return;

        if (collision.collider.CompareTag("Ground"))
            UpdateGroundContact(collision);
    }

    // =================================
    // 衝突終了
    // =================================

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

    // =================================
    // プレイヤーを踏みつけたか確認
    // =================================

    private bool TryStompPlayer(Collision2D collision)
    {
        if (!debugMode && !IsServer)
            return false;

        if (!IsGameScene())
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
            return false;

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

        rb.velocity = new Vector2(
            rb.velocity.x,
            stompJumpForce
        );

        stompOpportunityActive = true;
        stompOpportunityTimer = headHuntWindow;

        if (stompInputBufferTimer > 0f)
            HeadHuntJump();

        Debug.Log("プレイヤーを踏みつけた！");

        return true;
    }

    // =================================
    // 足場との接触状態を更新
    // =================================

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
            groundColliders.Add(collision.collider);

        UpdateGroundedState();
    }

    // =================================
    // 接地状態を更新
    // =================================

    private void UpdateGroundedState()
    {
        groundColliders.RemoveWhere(
            collider => collider == null
        );

        isGrounded = groundColliders.Count > 0;

        if (!debugMode && IsSpawned && IsServer)
            Grounded.Value = isGrounded;
    }

    // =================================
    // 接地状態を解除
    // =================================

    private void ClearGroundContacts()
    {
        groundColliders.Clear();
        isGrounded = false;

        if (!debugMode && IsSpawned && IsServer)
            Grounded.Value = false;
    }

    // =================================
    // GameSceneへの移動完了時
    // =================================

    private void OnSceneLoadCompleted(
        string sceneName,
        LoadSceneMode loadSceneMode,
        List<ulong> clientsCompleted,
        List<ulong> clientsTimedOut
    )
    {
        if (sceneName != "GameScene" || !IsServer)
            return;

        var connectedIds =
            NetworkManager.Singleton.ConnectedClientsIds;

        ulong[] clientIds = new ulong[connectedIds.Count];

        for (int i = 0; i < connectedIds.Count; i++)
            clientIds[i] = connectedIds[i];

        Array.Sort(clientIds);

        int playerIndex =
            Array.IndexOf(clientIds, OwnerClientId);

        float x =
            (playerIndex - (clientIds.Length - 1) / 2f)
            * startSpacing;

        transform.position = new Vector3(x, spawnY, 0f);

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

        if (tarzanJoint != null)
        {
            Destroy(tarzanJoint);
            tarzanJoint = null;
        }

        TarzanSwinging.Value = false;
        TarzanAnchorPosition.Value = Vector2.zero;

        tarzanInput = 0f;

        ClearGroundContacts();

        NetworkAnimationSpeed.Value = 0f;
    }

    // =================================
    // Network Despawn
    // =================================

    public override void OnNetworkDespawn()
    {
        if (IsServer &&
            NetworkManager != null &&
            NetworkManager.SceneManager != null)
        {
            NetworkManager.SceneManager.OnLoadEventCompleted
                -= OnSceneLoadCompleted;
        }

        if (tarzanJoint != null)
        {
            Destroy(tarzanJoint);
            tarzanJoint = null;
        }

        moveInput = Vector2.zero;
        fastFallInput = false;

        isSlippery = false;

        debugTarzanSwinging = false;
        tarzanInput = 0f;

        if (rb != null)
            rb.gravityScale = normalGravityScale;

        stompInputBufferTimer = 0f;
        stompOpportunityTimer = 0f;
        stompOpportunityActive = false;

        stompContacts.Clear();

        ClearGroundContacts();
    }
}
