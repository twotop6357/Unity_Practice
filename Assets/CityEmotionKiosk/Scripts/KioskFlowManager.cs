using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 전체 키오스크 화면 흐름을 관리한다.
/// 모든 패널은 씬 하이어라키에 미리 배치되어 있으며,
/// 이 매니저는 SetActive 전환과 세션 데이터 보관만 담당한다. (UI 생성 없음)
/// </summary>
public class KioskFlowManager : MonoBehaviour
{
    [Header("씬에 배치된 패널")]
    [SerializeField] private GameObject idlePanel;
    [SerializeField] private GameObject colorSelectPanel;
    [SerializeField] private GameObject emotionTestPanel;
    [SerializeField] private GameObject loadingPanel;
    [SerializeField] private GameObject resultCardPanel;
    [SerializeField] private GameObject waveInteractionPanel;

    [Header("연결 컨트롤러")]
    [SerializeField] private UITransitionController transitionController;
    [SerializeField] private MockAIResultGenerator resultGenerator;
    [SerializeField] private ConvaiResultProvider convaiResultProvider;
    [SerializeField] private ColorSelectController colorSelectController;
    [SerializeField] private EmotionTestController emotionTestController;
    [SerializeField] private ResultCardController resultCardController;
    [SerializeField] private WaveInteractionController waveInteractionController;

    [Header("Idle 패널")]
    [SerializeField] private Button startButton;

    [Header("로딩 패널")]
    [SerializeField] private TextMeshProUGUI loadingProgressText;
    [SerializeField] private RectTransform[] loadingWaveCircles;
    [SerializeField] private float loadingDuration = 1.5f;

    // ---- 현재 체험 세션 데이터 ----
    public SelectedColorData SelectedColor { get; private set; } = new SelectedColorData();
    public AnswersData Answers { get; private set; } = new AnswersData();
    public CityMemoryResult Result { get; private set; }

    private Coroutine loadingRoutine;

    private void Awake()
    {
        startButton.onClick.AddListener(GoToColorSelect);
    }

    private void Start()
    {
        // 항상 IdlePanel부터 시작
        ResetSessionData();
        ActivateOnly(idlePanel);
    }

    // ---- 화면 이동 ----

    /// <summary>처음으로: 모든 데이터 초기화 후 대기 화면으로.</summary>
    public void GoToIdle()
    {
        ResetSessionData();
        SwitchPanel(idlePanel);
    }

    public void GoToColorSelect()
    {
        SwitchPanel(colorSelectPanel);
    }

    /// <summary>다시 하기: 데이터 초기화 후 색상 선택부터 다시 시작.</summary>
    public void RetryExperience()
    {
        ResetSessionData();
        SwitchPanel(colorSelectPanel);
    }

    public void GoToEmotionTest()
    {
        SwitchPanel(emotionTestPanel);
    }

    public void GoToResultCard()
    {
        SwitchPanel(resultCardPanel);
    }

    public void GoToWaveInteraction()
    {
        SwitchPanel(waveInteractionPanel);
    }

    /// <summary>감정 테스트 완료 → 로딩 화면 → 결과 생성.</summary>
    public void StartLoading()
    {
        SwitchPanel(loadingPanel);
        if (loadingRoutine != null) StopCoroutine(loadingRoutine);
        loadingRoutine = StartCoroutine(LoadingRoutine());
    }

    // ---- 데이터 ----

    public void SetSelectedColor(Color color)
    {
        SelectedColor.SetColor(color);
    }

    private void ResetSessionData()
    {
        SelectedColor.Reset();
        Answers.Reset();
        Result = null;
    }

    // ---- 내부 구현 ----

    private void SwitchPanel(GameObject target)
    {
        transitionController.PlayTransition(() => ActivateOnly(target));
    }

    /// <summary>대상 패널 하나만 켜고, 패널별 진입 훅을 호출한다.</summary>
    private void ActivateOnly(GameObject target)
    {
        idlePanel.SetActive(target == idlePanel);
        colorSelectPanel.SetActive(target == colorSelectPanel);
        emotionTestPanel.SetActive(target == emotionTestPanel);
        loadingPanel.SetActive(target == loadingPanel);
        resultCardPanel.SetActive(target == resultCardPanel);
        waveInteractionPanel.SetActive(target == waveInteractionPanel);

        // 컨트롤러들은 Managers(항상 활성) 아래에 있으므로 OnEnable 대신 명시적 훅 호출
        if (target == colorSelectPanel) colorSelectController.OnPanelShown();
        else if (target == emotionTestPanel) emotionTestController.OnPanelShown();
        else if (target == resultCardPanel) resultCardController.OnPanelShown();
        else if (target == waveInteractionPanel) waveInteractionController.OnPanelShown();
    }

    /// <summary>약 2초간 로딩 연출 후 Mock AI로 결과를 생성한다.</summary>
    private IEnumerator LoadingRoutine()
    {
        float elapsed = 0f;
        bool generationFinished = false;
        CityMemoryResult generatedResult = null;

        if (convaiResultProvider != null)
        {
            StartCoroutine(convaiResultProvider.GenerateResult(
                SelectedColor,
                Answers,
                result =>
                {
                    generatedResult = result;
                    generationFinished = true;
                },
                error =>
                {
                    Debug.Log($"[KioskFlowManager] Convai generation fallback: {error}");
                    if (generationFinished) return;
                    generatedResult = resultGenerator.GenerateResult(SelectedColor, Answers);
                    generatedResult.source = "mock-fallback";
                    generationFinished = true;
                }));
        }
        else
        {
            Debug.LogWarning("[KioskFlowManager] ConvaiResultProvider is not assigned. Using Mock fallback.");
            generatedResult = resultGenerator.GenerateResult(SelectedColor, Answers);
            generatedResult.source = "mock-fallback";
            generationFinished = true;
        }

        while (elapsed < loadingDuration || !generationFinished)
        {
            elapsed += Time.deltaTime;
            float progress = generationFinished
                ? Mathf.Clamp01(elapsed / loadingDuration)
                : Mathf.Min(0.95f, elapsed / Mathf.Max(loadingDuration, 0.01f));

            if (loadingProgressText != null)
                loadingProgressText.text = $"감정 흐름 분석 중... {Mathf.RoundToInt(progress * 100f)}%";

            // 원형 파형 3겹을 서로 다른 위상으로 부드럽게 확장/수축
            for (int i = 0; i < loadingWaveCircles.Length; i++)
            {
                if (loadingWaveCircles[i] == null) continue;
                float pulse = 1f + 0.08f * Mathf.Sin(Time.time * 2.4f + i * 1.1f);
                loadingWaveCircles[i].localScale = new Vector3(pulse, pulse, 1f);
            }
            yield return null;
        }

        // [API 교체 지점] 실제 API로 바꿔도 이 콜백 구조는 그대로 사용 가능
        if (generatedResult == null)
        {
            Debug.LogError("[KioskFlowManager] Result provider completed without a result. Using Mock fallback.");
            generatedResult = resultGenerator.GenerateResult(SelectedColor, Answers);
            generatedResult.source = "mock-fallback";
        }
        OnResultGenerated(generatedResult);
    }

    private void OnResultGenerated(CityMemoryResult result)
    {
        Result = result;
        loadingRoutine = null;
        GoToResultCard();
    }
}
