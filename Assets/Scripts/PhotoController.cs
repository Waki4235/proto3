using System.Collections;
using UnityEngine;
using UnityEngine.UI;

public class PhotoController : MonoBehaviour
{
    public Image image;
    public CanvasGroup canvasGroup;

    private Coroutine currentRoutine;

    void Awake()
    {
        if (image == null) image = GetComponent<Image>();
        if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
    }

    // セットアップしてフェード表示を開始（duration秒表示してからフェードアウト）
    public void ShowSprite(Sprite sprite, float rotationZ, Vector2 anchoredPos, int siblingIndex, float fadeDuration, float displayDuration)
    {
        image.sprite = sprite;
        rectTransform.anchoredPosition = anchoredPos;
        rectTransform.rotation = Quaternion.Euler(0,0,rotationZ);
        transform.SetSiblingIndex(siblingIndex);

        if (currentRoutine != null) StopCoroutine(currentRoutine);
        currentRoutine = StartCoroutine(DoShow(fadeDuration, displayDuration));
    }

    private RectTransform rectTransform => (RectTransform)transform;

    IEnumerator DoShow(float fadeDuration, float displayDuration)
    {
        // フェードイン
        float t = 0f;
        canvasGroup.alpha = 0f;
        while (t < fadeDuration)
        {
            t += Time.deltaTime;
            canvasGroup.alpha = Mathf.Clamp01(t / fadeDuration);
            yield return null;
        }
        canvasGroup.alpha = 1f;

        // 表示待ち
        yield return new WaitForSeconds(Mathf.Max(0, displayDuration - 2f * fadeDuration));

        // フェードアウト
        t = 0f;
        while (t < fadeDuration)
        {
            t += Time.deltaTime;
            canvasGroup.alpha = Mathf.Clamp01(1f - (t / fadeDuration));
            yield return null;
        }
        canvasGroup.alpha = 0f;
    }

    // 外部から強制停止（プールに返すときなど）
    public void StopAndHide()
    {
        if (currentRoutine != null) StopCoroutine(currentRoutine);
        canvasGroup.alpha = 0f;
        image.sprite = null;
    }
}

