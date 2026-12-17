
using Unity.Netcode;
using UnityEngine;

public class NetCloudRotate : NetworkBehaviour
{
    [Header("回転速度")]
    public float rotateSpeed = 120f;

    private void Update()
    {
        // ネットワーク未接続時は通常動作
        if (NetworkManager.Singleton == null ||
            !NetworkManager.Singleton.IsListening)
        {
            RotateCloud();
            return;
        }

        // ネットワーク接続中はServerだけが回転
        if (!IsServer)
            return;

        RotateCloud();
    }

    private void RotateCloud()
    {
        transform.Rotate(
            0f,
            0f,
            rotateSpeed * Time.deltaTime
        );
    }
}
