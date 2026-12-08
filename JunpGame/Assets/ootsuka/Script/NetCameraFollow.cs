
using UnityEngine;
using Unity.Netcode;

public class NetCameraFollow : MonoBehaviour
{
    public Vector3 offset = new Vector3(0f, 0f, -10f);

    private Transform target;

    private void LateUpdate()
    {
        if (target == null)
        {
            FindTarget();
        }

        if (target == null)
            return;

        transform.position = target.position + offset;
    }

    private void FindTarget()
    {
        PlayerMove[] players =
            FindObjectsByType<PlayerMove>(
                FindObjectsSortMode.None
            );

        foreach (PlayerMove player in players)
        {
            // デバッグプレイヤーを優先
            if (player.CompareTag("DebugPlayer"))
            {
                target = player.transform;
                return;
            }

            // 通常のネットワークプレイヤー
            if (player.IsSpawned && player.IsOwner)
            {
                target = player.transform;
                return;
            }
        }
    }
}

