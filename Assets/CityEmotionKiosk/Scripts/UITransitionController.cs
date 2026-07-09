using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// 패널 전환 시 부드러운 페이드를 담당한다.
/// 씬에 미리 배치된 CommonTransitionOverlay의 CanvasGroup 알파만 제어하며,
/// 오브젝트를 생성하지 않는다.
/// </summary>
public class UITransitionController : MonoBehaviour
{
    [Header("씬에 배치된 CommonTransitionOverlay의 CanvasGroup")]
    [SerializeField] private CanvasGroup overlayGroup;

    [Header("페이드 시간(초, 편도)")]
    [SerializeField] private float fadeDuration = 0.28f;

    private Coroutine currentRoutine;

    /// <summary>
    /// 오버레이가 화면을 완전히 덮은 시점에 onCovered를 호출한 뒤 다시 걷어낸다.
    /// 패널 SetActive 전환은 onCovered 안에서 수행한다.
    /// </summary>
    public void PlayTransition(Action onCovered)
    {
        if (overlayGroup == null)
        {
            onCovered?.Invoke();
            return;
        }

        if (currentRoutine != null) StopCoroutine(currentRoutine);
        currentRoutine = StartCoroutine(FadeRoutine(onCovered));
    }

    private IEnumerator FadeRoutine(Action onCovered)
    {
        overlayGroup.blocksRaycasts = true; // 전환 중 중복 터치 방지

        yield return Fade(overlayGroup.alpha, 1f);
        onCovered?.Invoke();
        yield return Fade(1f, 0f);

        overlayGroup.blocksRaycasts = false;
        currentRoutine = null;
    }

    private IEnumerator Fade(float from, float to)
    {
        float elapsed = 0f;
        while (elapsed < fadeDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            overlayGroup.alpha = Mathf.Lerp(from, to, Mathf.Clamp01(elapsed / fadeDuration));
            yield return null;
        }
        overlayGroup.alpha = to;
    }
}
