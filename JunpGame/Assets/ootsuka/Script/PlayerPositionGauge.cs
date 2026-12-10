
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;
using TMPro;

public class PlayerPositionGauge : MonoBehaviour
{
    [Header("UI")]
    [SerializeField] private RectTransform gaugeRect;
    [SerializeField] private RectTransform markerPrefab;

    [Header("World Y range")]
    [SerializeField] private float minWorldY = -5f;
    [SerializeField] private float maxWorldY = 15f;

    [Header("Marker")]
    [SerializeField] private int fontSize = 18;
    [SerializeField] private float markerOffsetX = -5f;

    [Header("雨の設定")]
    [SerializeField] private DayNightBackground dayNightBackground;
    [SerializeField] private float rainThresholdMeters = 500f;

    [Header("高度設定")]
    [SerializeField] private float startWorldY = 0f;

    // Unityの座標1単位が何mか
    [SerializeField] private float metersPerWorldUnit = 1f;

    [Header("デバッグプレイヤー")]
    [SerializeField] private Transform debugPlayer;

    private readonly Dictionary<ulong, RectTransform> markers =
        new Dictionary<ulong, RectTransform>();

    private readonly Dictionary<ulong, TextMeshProUGUI> markerTexts =
        new Dictionary<ulong, TextMeshProUGUI>();

    private void Awake()
    {
        if (gaugeRect == null)
            gaugeRect = GetComponent<RectTransform>();
    }

    private void Update()
    {
        PlayerMove[] players = FindObjectsOfType<PlayerMove>();

        HashSet<ulong> existingPlayers = new HashSet<ulong>();

        // 現在誰かが500m以上にいるか
        bool shouldRain = false;

        foreach (PlayerMove player in players)
        {
            if (!player.IsSpawned)
                continue;

            ulong clientId = player.OwnerClientId;

            existingPlayers.Add(clientId);

            // 現在の高度を確認
            if (GetHeightMeters(player.transform) >= rainThresholdMeters)
            {
                shouldRain = true;
            }

            // UIが設定されていなければマーカー処理を省略
            if (gaugeRect == null || markerPrefab == null)
                continue;

            if (!markers.ContainsKey(clientId))
                CreateMarker(clientId);

            if (markers.ContainsKey(clientId))
                UpdateMarker(player, clientId);
        }

        // デバッグプレイヤーの高度を確認
        if (debugPlayer != null)
        {
            if (GetHeightMeters(debugPlayer) >= rainThresholdMeters)
            {
                shouldRain = true;
            }
        }

        // 雨モードを切り替える
        if (dayNightBackground != null)
        {
            dayNightBackground.SetRainMode(shouldRain);
        }

        // マーカーが設定されていない場合はここで終了
        if (gaugeRect == null || markerPrefab == null)
            return;

        // 存在しなくなったプレイヤーのマーカーを削除
        List<ulong> removeIds = new List<ulong>();

        foreach (ulong id in markers.Keys)
        {
            if (!existingPlayers.Contains(id))
                removeIds.Add(id);
        }

        foreach (ulong id in removeIds)
        {
            Destroy(markers[id].gameObject);

            markers.Remove(id);
            markerTexts.Remove(id);
        }
    }

    // =====================================
    // 高度をメートルに変換
    // =====================================

    private float GetHeightMeters(Transform target)
    {
        return (target.position.y - startWorldY)
            * metersPerWorldUnit;
    }

    // =====================================
    // マーカー作成
    // =====================================

    private void CreateMarker(ulong clientId)
    {
        RectTransform markerRect =
            Instantiate(markerPrefab, gaugeRect);

        markerRect.gameObject.SetActive(true);

        TextMeshProUGUI markerText =
            markerRect.GetComponent<TextMeshProUGUI>();

        if (markerText == null)
        {
            Debug.LogError(
                "PlayerMarkerにTextMeshProUGUIが付いていません。"
            );

            Destroy(markerRect.gameObject);
            return;
        }

        markerText.text = "▶     P" + (clientId + 1);

        markerText.fontSize = fontSize;

        markerText.alignment =
            TextAlignmentOptions.Left;

        markerText.color = GetPlayerColor(clientId);

        markerText.outlineColor =
            new Color(0f, 0f, 0f, 0.8f);

        markerText.outlineWidth = 0.15f;

        markers.Add(clientId, markerRect);
        markerTexts.Add(clientId, markerText);
    }

    // =====================================
    // プレイヤーの色
    // =====================================

    private Color GetPlayerColor(ulong clientId)
    {
        switch (clientId)
        {
            case 0:
                return new Color(1f, 0.35f, 0.25f);

            case 1:
                return new Color(0.3f, 0.7f, 1f);

            case 2:
                return new Color(1f, 0.85f, 0.25f);

            default:
                return Color.white;
        }
    }

    // =====================================
    // マーカー位置更新
    // =====================================

    private void UpdateMarker(
        PlayerMove player,
        ulong clientId)
    {
        RectTransform marker = markers[clientId];

        float normalizedY = Mathf.InverseLerp(
            minWorldY,
            maxWorldY,
            player.transform.position.y
        );

        normalizedY = Mathf.Clamp01(normalizedY);

        float markerY =
            (normalizedY - 0.5f) * gaugeRect.rect.height;

        marker.anchoredPosition =
            new Vector2(markerOffsetX, markerY);
    }
}
