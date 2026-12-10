
using UnityEngine;
using System.Collections;

public class DayNightBackground : MonoBehaviour
{
    [Header("背景")]
    public SpriteRenderer background1;
    public SpriteRenderer background2;

    [Header("背景画像")]
    public Sprite morning;
    public Sprite evening;
    public Sprite night;
    public Sprite rain;

    [Header("通常ローテーション設定")]
    public float changeInterval = 180f;
    public float rotationFadeDuration = 5f;

    [Header("雨の切り替え設定")]
    public float rainFadeDuration = 10f;

    [Header("雨から通常への復帰設定")]
    public float returnFadeDuration = 8f;

    private Sprite[] backgrounds;

    private int currentIndex = 0;

    private bool rainMode = false;

    private float timer = 0f;

    private Coroutine fadeCoroutine;

    private void Start()
    {
        backgrounds = new Sprite[]
        {
            morning,
            evening,
            night
        };

        background1.sprite = morning;
        background1.color = Color.white;

        background2.color = new Color(1, 1, 1, 0);
    }

    private void Update()
    {
        // 雨の間はローテーションを停止
        if (rainMode)
            return;

        timer += Time.deltaTime;

        if (timer >= changeInterval)
        {
            timer = 0f;

            currentIndex++;

            if (currentIndex >= backgrounds.Length)
                currentIndex = 0;

            // 通常ローテーション用の時間
            StartFade(
                backgrounds[currentIndex],
                rotationFadeDuration
            );
        }
    }

    // =====================================
    // 雨モード切り替え
    // =====================================

    public void SetRainMode(bool enable)
    {
        if (rainMode == enable)
            return;

        rainMode = enable;

        if (rainMode)
        {
            // 雨への切り替え時間
            StartFade(rain, rainFadeDuration);

            Debug.Log("雨モードに変更");
        }
        else
        {
            // 通常背景への復帰時間
            StartFade(
                backgrounds[currentIndex],
                returnFadeDuration
            );

            Debug.Log("通常モードに復帰");
        }
    }

    // =====================================
    // フェード開始
    // =====================================

    private void StartFade(Sprite nextSprite, float duration)
    {
        if (nextSprite == null)
        {
            Debug.LogError("背景画像が設定されていません。");
            return;
        }

        if (fadeCoroutine != null)
        {
            StopCoroutine(fadeCoroutine);
        }

        fadeCoroutine = StartCoroutine(
            FadeBackground(nextSprite, duration)
        );
    }

    // =====================================
    // 背景フェード
    // =====================================

    private IEnumerator FadeBackground(Sprite nextSprite, float duration)
    {
        background2.sprite = nextSprite;
        background2.color = new Color(1, 1, 1, 0);

        float timer = 0f;

        // 0秒なら即座に切り替える
        if (duration <= 0f)
        {
            background1.sprite = nextSprite;
            background1.color = Color.white;
            background2.color = new Color(1, 1, 1, 0);

            fadeCoroutine = null;
            yield break;
        }

        while (timer < duration)
        {
            timer += Time.deltaTime;

            float alpha = Mathf.Clamp01(timer / duration);

            background1.color =
                new Color(1, 1, 1, 1f - alpha);

            background2.color =
                new Color(1, 1, 1, alpha);

            yield return null;
        }

        background1.sprite = nextSprite;
        background1.color = Color.white;

        background2.color = new Color(1, 1, 1, 0);

        fadeCoroutine = null;
    }
}
