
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

    private Vector2 startPosition;

    private float rightLimit;
    private float leftLimit;

    private int direction;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();

        InitializeMovement();
    }

    private void InitializeMovement()
    {
        startPosition = rb.position;

        rightLimit = startPosition.x + rightDistance;
        leftLimit = startPosition.x - leftDistance;

        direction =
            startDirection == StartDirection.Right ? 1 : -1;
    }

    private void FixedUpdate()
    {
        // ネットワーク接続中はHostだけが移動させる
        if (NetworkManager.Singleton != null &&
            NetworkManager.Singleton.IsListening &&
            !NetworkManager.Singleton.IsServer)
        {
            return;
        }

        float nextX =
            rb.position.x +
            direction * moveSpeed * Time.fixedDeltaTime;

        // 右端
        if (nextX >= rightLimit)
        {
            nextX = rightLimit;
            direction = -1;
        }

        // 左端
        else if (nextX <= leftLimit)
        {
            nextX = leftLimit;
            direction = 1;
        }

        rb.MovePosition(
            new Vector2(nextX, rb.position.y)
        );
    }
}
