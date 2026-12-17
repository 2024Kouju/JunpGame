using System.Collections;
using System.Collections.Generic;

using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class TarzanRopeVisual : MonoBehaviour
{
    [Header("ÉçÅ[Évê›íË")]
    public Transform ropeAnchor;

    [Header("å©ÇΩñ⁄")]
    [Range(2, 30)]
    public int segmentCount = 16;

    [Range(0f, 1f)]
    public float bendAmount = 0.12f;

    private LineRenderer lineRenderer;
    private PlayerMove targetPlayer;

    private void Awake()
    {
        lineRenderer = GetComponent<LineRenderer>();

        lineRenderer.useWorldSpace = true;
        lineRenderer.positionCount = segmentCount;
        lineRenderer.enabled = false;
    }

    private void Update()
    {
        if (ropeAnchor == null)
        {
            lineRenderer.enabled = false;
            return;
        }

        FindSwingingPlayer();

        if (targetPlayer == null)
        {
            lineRenderer.enabled = false;
            return;
        }

        DrawRope();
    }

    private void FindSwingingPlayer()
    {
        if (targetPlayer != null &&
            targetPlayer.TarzanSwingingForVisual)
        {
            return;
        }

        targetPlayer = null;

        PlayerMove[] players =
            FindObjectsOfType<PlayerMove>();

        foreach (PlayerMove player in players)
        {
            if (player.TarzanSwingingForVisual)
            {
                targetPlayer = player;
                break;
            }
        }
    }

    private void DrawRope()
    {
        Vector2 start =
            targetPlayer.TarzanAnchorForVisual;

        Vector2 end =
            targetPlayer.TarzanPlayerPointForVisual;

        Vector2 direction = end - start;

        Vector2 perpendicular =
            new Vector2(-direction.y, direction.x).normalized;

        Vector2 controlPoint =
            (start + end) * 0.5f +
            perpendicular * bendAmount;

        for (int i = 0; i < segmentCount; i++)
        {
            float t = i / (float)(segmentCount - 1);

            Vector2 point =
                Mathf.Pow(1f - t, 2f) * start +
                2f * (1f - t) * t * controlPoint +
                Mathf.Pow(t, 2f) * end;

            lineRenderer.SetPosition(i, point);
        }

        lineRenderer.enabled = true;
    }
}

