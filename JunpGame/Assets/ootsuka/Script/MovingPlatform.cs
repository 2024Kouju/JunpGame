
using Unity.Netcode;
using UnityEngine;

[RequireComponent(typeof(Rigidbody2D))]
public class MovingPlatform : NetworkBehaviour
{
    public enum StartDirection
    {
        Right,
        Left
    }

    [Header("移動速度")]
    public float moveSpeed = 6f;

    [Header("左右の移動距離")]
    public float rightDistance = 6f;
    public float leftDistance = 7f;

    [Header("最初に動く方向")]
    public StartDirection startDirection = StartDirection.Right;

    private Rigidbody2D rb;

    private float startX;
    private float leftLimit;
    private float totalDistance;

    // HostとClientで共有する開始時刻
    private NetworkVariable<double> startServerTime =
        new NetworkVariable<double>(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    private double localStartTime;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        startX = rb.position.x;

        leftLimit = startX - leftDistance;
        totalDistance = leftDistance + rightDistance;
    }

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            startServerTime.Value =
                NetworkManager.ServerTime.Time;
        }
    }

    private void FixedUpdate()
    {
        if (totalDistance <= 0 || moveSpeed <= 0)
            return;

        double elapsed;

        // ネットワーク接続中
        if (NetworkManager.Singleton != null &&
            NetworkManager.Singleton.IsListening)
        {
            if (!IsSpawned)
                return;

            elapsed =
                NetworkManager.ServerTime.Time -
                startServerTime.Value;
        }
        else
        {
            // オフライン・デバッグ用
            if (localStartTime == 0)
                localStartTime = Time.timeAsDouble;

            elapsed = Time.timeAsDouble - localStartTime;
        }

        // 移動方向を含めた進行距離
        float phase = leftDistance +
                      (float)(elapsed * moveSpeed);

        if (startDirection == StartDirection.Left)
        {
            phase = 2f * totalDistance - leftDistance -
                    (float)(elapsed * moveSpeed);
        }

        // 左右の往復運動
        float cycle = 2f * totalDistance;

        phase = Mathf.Repeat(phase, cycle);

        float offset = phase <= totalDistance
            ? phase
            : cycle - phase;

        float targetX = leftLimit + offset;

        rb.MovePosition(
            new Vector2(targetX, rb.position.y)
        );
    }
}
