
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

    [Header("Y座標固定")]
    public float fixedY;
    public bool useFixedY = true;

    private Rigidbody2D rb;

    private float startX;
    private float leftLimit;
    private float totalDistance;

    private NetworkVariable<double> startServerTime =
        new NetworkVariable<double>(
            0,
            NetworkVariableReadPermission.Everyone,
            NetworkVariableWritePermission.Server
        );

    private double localStartTime;
    private bool localTimerStarted;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        startX = rb.position.x;

        // 最初のY座標を保存
        if (useFixedY)
        {
            fixedY = rb.position.y;
        }

        leftLimit = startX - leftDistance;
        totalDistance = leftDistance + rightDistance;
    }

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            startServerTime.Value =
                NetworkManager.ServerTime.Time;

            // サーバーのY座標を基準にする
            fixedY = rb.position.y;
        }
    }

    private void FixedUpdate()
    {
        if (totalDistance <= 0 || moveSpeed <= 0)
            return;

        double elapsed;

        if (NetworkManager.Singleton != null &&
            NetworkManager.Singleton.IsListening)
        {
            if (!IsSpawned || !IsServer)
                return;

            elapsed =
                NetworkManager.ServerTime.Time -
                startServerTime.Value;
        }
        else
        {
            if (!localTimerStarted)
            {
                localStartTime = Time.timeAsDouble;
                localTimerStarted = true;
            }

            elapsed = Time.timeAsDouble - localStartTime;
        }

        float phase;

        if (startDirection == StartDirection.Right)
        {
            phase = leftDistance +
                    (float)(elapsed * moveSpeed);
        }
        else
        {
            phase = 2f * totalDistance -
                    leftDistance -
                    (float)(elapsed * moveSpeed);
        }

        float cycle = 2f * totalDistance;

        phase = Mathf.Repeat(phase, cycle);

        float offset = phase <= totalDistance
            ? phase
            : cycle - phase;

        float targetX = leftLimit + offset;

        // Y座標を固定
        float targetY = useFixedY
            ? fixedY
            : rb.position.y;

        rb.MovePosition(
            new Vector2(targetX, targetY)
        );
    }
}
