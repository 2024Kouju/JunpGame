
using UnityEngine;

public class MovingPlatform : MonoBehaviour
{
    public enum StartDirection
    {
        Right,
        Left
    }

    [Header("移動速度")]
    public float moveSpeed = 2f;

    [Header("左右の移動距離")]
    public float rightDistance = 5f;
    public float leftDistance = 2f;

    [Header("最初に動く方向")]
    public StartDirection startDirection = StartDirection.Right;

    private Vector3 startPosition;

    private int direction;

    void Start()
    {
        startPosition = transform.position;

        // 最初の移動方向を設定
        direction = startDirection == StartDirection.Right ? 1 : -1;
    }

    void Update()
    {
        transform.Translate(
            Vector3.right * direction * moveSpeed * Time.deltaTime
        );

        // 右端に到達
        if (transform.position.x >= startPosition.x + rightDistance)
        {
            direction = -1;
        }

        // 左端に到達
        if (transform.position.x <= startPosition.x - leftDistance)
        {
            direction = 1;
        }
    }
}
