using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 빛의 파형 인터랙션 패널 제어.
/// 씬에 배치된 파형 이미지들의 색 / 스케일 / 회전 / 알파만 조절해
/// emotionType별로 다른 파형 연출을 재생한다. (오브젝트 생성 없음)
/// </summary>
public class WaveInteractionController : MonoBehaviour
{
    [SerializeField] private KioskFlowManager flowManager;

    [Header("텍스트 (씬 배치)")]
    [SerializeField] private TextMeshProUGUI emotionTypeLabelText;
    [SerializeField] private TextMeshProUGUI resultSentenceText;

    [Header("파형 비주얼 (씬 배치)")]
    [SerializeField] private RectTransform waveVisualGroup;
    [SerializeField] private Image waveCircleOuter;
    [SerializeField] private Image waveCircleMiddle;
    [SerializeField] private Image waveCircleInner;
    [SerializeField] private Image waveCore;
    [SerializeField] private Image lightLine;

    [Header("버튼")]
    [SerializeField] private Button replayButton;
    [SerializeField] private Button backToResultButton;
    [SerializeField] private Button homeButton;

    // 파형 기본 상태 (리셋용)
    private Vector2 baseGroupPosition;
    private Color baseOuterColor, baseMiddleColor, baseInnerColor, baseCoreColor, baseLineColor;
    private Coroutine waveRoutine;

    private void Awake()
    {
        baseGroupPosition = waveVisualGroup.anchoredPosition;

        replayButton.onClick.AddListener(RestartWave);
        backToResultButton.onClick.AddListener(flowManager.GoToResultCard);
        homeButton.onClick.AddListener(flowManager.GoToIdle);
    }

    /// <summary>패널이 표시될 때 결과 데이터 기반으로 파형을 시작한다.</summary>
    public void OnPanelShown()
    {
        CityMemoryResult result = flowManager.Result;
        if (result == null) return;

        emotionTypeLabelText.text = $"{result.emotionType} · {result.emotionTypeKo}";
        resultSentenceText.text = result.shortSentence;

        ApplyWaveColor(flowManager.SelectedColor.ToColor());
        RestartWave();
    }

    /// <summary>다시 재생: 파형 상태를 초기화하고 처음부터 다시 실행한다.</summary>
    public void RestartWave()
    {
        if (waveRoutine != null) StopCoroutine(waveRoutine);
        ResetVisualState();

        CityMemoryResult result = flowManager.Result;
        if (result == null) return;
        waveRoutine = StartCoroutine(WaveRoutine(result));
    }

    // ---- 내부 구현 ----

    /// <summary>선택 색상을 파형 3겹 + 코어 + 라이트 라인에 적용한다.</summary>
    private void ApplyWaveColor(Color color)
    {
        baseOuterColor = WithAlpha(color, 0.28f);
        baseMiddleColor = WithAlpha(color, 0.45f);
        baseInnerColor = WithAlpha(color, 0.62f);
        baseCoreColor = WithAlpha(Color.Lerp(color, Color.white, 0.55f), 0.9f);
        baseLineColor = WithAlpha(Color.Lerp(color, Color.white, 0.3f), 0.55f);

        waveCircleOuter.color = baseOuterColor;
        waveCircleMiddle.color = baseMiddleColor;
        waveCircleInner.color = baseInnerColor;
        waveCore.color = baseCoreColor;
        lightLine.color = baseLineColor;
    }

    private void ResetVisualState()
    {
        waveVisualGroup.localRotation = Quaternion.identity;
        waveVisualGroup.anchoredPosition = baseGroupPosition;

        SetScale(waveCircleOuter, 1f);
        SetScale(waveCircleMiddle, 1f);
        SetScale(waveCircleInner, 1f);
        SetScale(waveCore, 1f);
        lightLine.rectTransform.localScale = Vector3.one;

        waveCircleOuter.color = baseOuterColor;
        waveCircleMiddle.color = baseMiddleColor;
        waveCircleInner.color = baseInnerColor;
        waveCore.color = baseCoreColor;
        lightLine.color = baseLineColor;
    }

    /// <summary>emotionType에 따라 매 프레임 다른 파형 연출을 적용한다.</summary>
    private IEnumerator WaveRoutine(CityMemoryResult result)
    {
        float speed = result.recommendedWaveSpeed;
        float intensity = result.recommendedWaveIntensity;
        float t = 0f;

        // 패널이 꺼지면 루프 종료 (컨트롤러는 Managers 아래라 항상 활성이므로 조건으로 제어)
        while (waveCircleOuter.gameObject.activeInHierarchy)
        {
            t += Time.deltaTime * speed;

            switch (ResolveWavePattern(result))
            {
                case "bright_wave": AnimateVital(t, intensity); break;
                case "distant_flicker": AnimateLonely(t, intensity); break;
                case "dreamy_orbit": AnimateDreamy(t, intensity); break;
                default: AnimateCalm(t, intensity); break;
            }
            yield return null;
        }
        waveRoutine = null;
    }

    private static string ResolveWavePattern(CityMemoryResult result)
    {
        switch (result.waveKeyword)
        {
            case "slow_pulse":
            case "bright_wave":
            case "distant_flicker":
            case "dreamy_orbit":
                return result.waveKeyword;
        }

        switch (result.emotionType)
        {
            case MockAIResultGenerator.TypeVital: return "bright_wave";
            case MockAIResultGenerator.TypeLonely: return "distant_flicker";
            case MockAIResultGenerator.TypeDreamy: return "dreamy_orbit";
            default: return "slow_pulse";
        }
    }

    /// <summary>Calm: 숨결 같은 느린 확장 / 수축.</summary>
    private void AnimateCalm(float t, float intensity)
    {
        float amp = 0.05f + 0.15f * intensity;
        SetScale(waveCircleOuter, 1f + Mathf.Sin(t * 1.5f) * amp);
        SetScale(waveCircleMiddle, 1f + Mathf.Sin(t * 1.5f + 0.9f) * amp * 0.8f);
        SetScale(waveCircleInner, 1f + Mathf.Sin(t * 1.5f + 1.8f) * amp * 0.6f);
        SetScale(waveCore, 1f + Mathf.Sin(t * 3f) * 0.05f);
        lightLine.rectTransform.localScale = new Vector3(1f + Mathf.Sin(t * 1.5f) * 0.08f, 1f, 1f);
    }

    /// <summary>Vital: 빠른 진동과 강한 맥박.</summary>
    private void AnimateVital(float t, float intensity)
    {
        float amp = 0.06f + 0.12f * intensity;
        float fast = t * 6f;
        SetScale(waveCircleOuter, 1f + Mathf.Sin(fast) * amp);
        SetScale(waveCircleMiddle, 1f + Mathf.Sin(fast * 1.3f + 1.1f) * amp);
        SetScale(waveCircleInner, 1f + Mathf.Sin(fast * 1.7f + 2.2f) * amp);
        SetScale(waveCore, 1f + Mathf.Abs(Mathf.Sin(fast * 2f)) * 0.16f * intensity);
        lightLine.rectTransform.localScale = new Vector3(1f + Mathf.Abs(Mathf.Sin(fast)) * 0.2f, 1f + Mathf.Sin(fast * 2f) * 0.3f, 1f);
    }

    /// <summary>Lonely: 멀리서 드문드문 깜빡이는 작은 빛.</summary>
    private void AnimateLonely(float t, float intensity)
    {
        float flicker = Mathf.PerlinNoise(t * 3.5f, 0.37f);
        float flicker2 = Mathf.PerlinNoise(t * 3.1f, 3.7f);

        waveCircleOuter.color = WithAlpha(baseOuterColor, baseOuterColor.a * (0.35f + 0.65f * flicker));
        waveCircleMiddle.color = WithAlpha(baseMiddleColor, baseMiddleColor.a * (0.3f + 0.7f * flicker2));
        waveCircleInner.color = WithAlpha(baseInnerColor, baseInnerColor.a * (0.4f + 0.6f * flicker));
        waveCore.color = WithAlpha(baseCoreColor, baseCoreColor.a * (0.5f + 0.5f * flicker2));
        lightLine.color = WithAlpha(baseLineColor, baseLineColor.a * (0.3f + 0.7f * flicker));

        float small = 0.94f + 0.05f * Mathf.Sin(t * 2f) * intensity;
        SetScale(waveCircleOuter, small);
        SetScale(waveCircleMiddle, small + 0.02f);
        SetScale(waveCircleInner, small + 0.04f);
        SetScale(waveCore, 0.9f + 0.08f * flicker);
    }

    /// <summary>Dreamy: 부유하듯 천천히 회전하며 흐르는 파형.</summary>
    private void AnimateDreamy(float t, float intensity)
    {
        waveVisualGroup.localRotation = Quaternion.Euler(0f, 0f, t * 18f);
        waveVisualGroup.anchoredPosition = baseGroupPosition + new Vector2(0f, Mathf.Sin(t * 0.9f) * 18f);

        float amp = 0.05f + 0.1f * intensity;
        SetScale(waveCircleOuter, 1f + Mathf.Sin(t * 1.2f) * amp);
        SetScale(waveCircleMiddle, 1f + Mathf.Sin(t * 1.2f + 2.1f) * amp);
        SetScale(waveCircleInner, 1f + Mathf.Sin(t * 1.2f + 4.2f) * amp);
        SetScale(waveCore, 1f + Mathf.Sin(t * 2.4f) * 0.06f);

        Color violet = new Color(0.64f, 0.38f, 1f, baseMiddleColor.a);
        Color cyan = new Color(0.25f, 1f, 0.88f, baseInnerColor.a);
        float blend = 0.25f + 0.2f * intensity;
        waveCircleMiddle.color = Color.Lerp(baseMiddleColor, violet, blend);
        waveCircleInner.color = Color.Lerp(baseInnerColor, cyan, blend);
    }

    private static void SetScale(Image image, float scale)
    {
        image.rectTransform.localScale = new Vector3(scale, scale, 1f);
    }

    private static Color WithAlpha(Color color, float alpha)
    {
        color.a = alpha;
        return color;
    }
}
