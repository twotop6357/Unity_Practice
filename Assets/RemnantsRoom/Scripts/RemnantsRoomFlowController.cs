using System;
using System.Collections;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 「남겨진 것들의 방」 전체 화면 흐름을 관리한다.
/// 모든 패널은 씬 하이어라키에 미리 배치되어 있으며,
/// 이 컨트롤러는 CanvasGroup 오버레이 페이드 전환, 세션 데이터 보관,
/// 로딩 연출 후 결과 생성만 담당한다. (UI 생성 없음)
/// </summary>
public class RemnantsRoomFlowController : MonoBehaviour
{
    [Header("씬에 배치된 패널")]
    [SerializeField] private GameObject idlePanel;
    [SerializeField] private GameObject introPanel;
    [SerializeField] private GameObject objectSelectPanel;
    [SerializeField] private GameObject featureSelectPanel;
    [SerializeField] private GameObject loadingPanel;
    [SerializeField] private GameObject resultReportPanel;
    [SerializeField] private GameObject comparePanel;

    [Header("페이드 전환 오버레이")]
    [SerializeField] private CanvasGroup overlayGroup;
    [SerializeField] private float fadeDuration = 0.28f;

    [Header("연결 컨트롤러 / 뷰")]
    [SerializeField] private RemnantsObjectSelectController objectSelectController;
    [SerializeField] private RemnantsFeatureSelectController featureSelectController;
    [SerializeField] private RemnantsReportView reportView;
    [SerializeField] private RemnantsCompareView compareView;

    [Header("결과 생성 방식")]
    [Tooltip("Mock: 항상 로컬 생성. ConvaiWithMockFallback: Convai 시도 후 실패하면 Mock으로 대체.")]
    [SerializeField]
    private RemnantsStoryGenerationMode generationMode = RemnantsStoryGenerationMode.ConvaiWithMockFallback;

    [Header("결과 생성기")]
    [SerializeField] private MockRemnantsStoryGenerator mockGenerator;
    [SerializeField] private ConvaiRemnantsStoryGenerator convaiGenerator;

    [Header("Idle 패널")]
    [SerializeField] private Button enterButton;

    [Header("Intro 패널")]
    [SerializeField] private Button introNextButton;
    [SerializeField] private Button introBackButton;

    [Header("로딩 패널")]
    [SerializeField] private RectTransform loadingSpinner;
    [SerializeField] private TextMeshProUGUI loadingDotsText;
    [SerializeField] private float loadingDuration = 2.2f;

    /// <summary>현재 체험 세션 데이터.</summary>
    public RemnantsExperimentData Data { get; private set; } = new RemnantsExperimentData();

    private Coroutine transitionRoutine;

    private void Awake()
    {
        enterButton.onClick.AddListener(GoToIntro);
        introNextButton.onClick.AddListener(GoToObjectSelect);
        introBackButton.onClick.AddListener(GoToIdle);
    }

    private void Start()
    {
        // 항상 IdlePanel부터 시작
        ResetSessionData();
        ActivateOnly(idlePanel);
        overlayGroup.alpha = 0f;
        overlayGroup.blocksRaycasts = false;
    }

    // ---- 화면 이동 ----

    /// <summary>처음으로: 모든 데이터 초기화 후 대기 화면으로.</summary>
    public void GoToIdle()
    {
        ResetSessionData();
        SwitchPanel(idlePanel);
    }

    public void GoToIntro()
    {
        SwitchPanel(introPanel);
    }

    public void GoToObjectSelect()
    {
        SwitchPanel(objectSelectPanel);
    }

    public void GoToFeatureSelect()
    {
        featureSelectController.StartQuestions();
        SwitchPanel(featureSelectPanel);
    }

    /// <summary>다시 하기: 데이터 초기화 후 물건 선택부터 다시 시작.</summary>
    public void RetryExperience()
    {
        ResetSessionData();
        SwitchPanel(objectSelectPanel);
    }

    /// <summary>질문이 모두 끝나면 로딩 연출을 거쳐 결과를 생성하고 보고서를 연다.</summary>
    public void StartLoadingAndGenerate()
    {
        if (transitionRoutine != null) StopCoroutine(transitionRoutine);
        transitionRoutine = StartCoroutine(LoadingRoutine());
    }

    public void GoToCompare()
    {
        compareView.Show(Data, objectSelectController.GetSelectedIcon());
        SwitchPanel(comparePanel);
    }

    // ---- 내부 처리 ----

    private void ResetSessionData()
    {
        Data = new RemnantsExperimentData();
        if (objectSelectController != null) objectSelectController.ResetSelection();
    }

    /// <summary>오버레이 페이드로 화면을 덮은 뒤 패널을 교체하고 다시 걷어낸다.</summary>
    private void SwitchPanel(GameObject target)
    {
        if (transitionRoutine != null) StopCoroutine(transitionRoutine);
        transitionRoutine = StartCoroutine(SwitchRoutine(target));
    }

    private IEnumerator SwitchRoutine(GameObject target)
    {
        overlayGroup.blocksRaycasts = true; // 전환 중 중복 터치 방지
        yield return Fade(overlayGroup.alpha, 1f);

        ActivateOnly(target);

        yield return Fade(1f, 0f);
        overlayGroup.blocksRaycasts = false;
        transitionRoutine = null;
    }

    private IEnumerator LoadingRoutine()
    {
        overlayGroup.blocksRaycasts = true;
        yield return Fade(overlayGroup.alpha, 1f);
        ActivateOnly(loadingPanel);
        yield return Fade(1f, 0f);
        overlayGroup.blocksRaycasts = false;

        // 결과 생성 시작. Convai 응답을 기다리는 동안 LoadingPanel 연출이 유지된다.
        Task<RemnantsResult> generationTask = GenerateResultAsync();

        // 로딩 연출: 스피너 회전 + 점 애니메이션.
        // 최소 loadingDuration 동안 보여주고, 생성이 끝나지 않았으면 끝날 때까지 계속 돈다.
        float elapsed = 0f;
        float dotTimer = 0f;
        int dotCount = 0;
        while (elapsed < loadingDuration || !generationTask.IsCompleted)
        {
            elapsed += Time.unscaledDeltaTime;
            dotTimer += Time.unscaledDeltaTime;

            if (loadingSpinner != null)
            {
                loadingSpinner.Rotate(0f, 0f, -240f * Time.unscaledDeltaTime);
            }
            if (dotTimer >= 0.35f && loadingDotsText != null)
            {
                dotTimer = 0f;
                dotCount = (dotCount + 1) % 4;
                loadingDotsText.text = "흔적을 갈무리하는 중" + new string('.', dotCount);
            }
            yield return null;
        }

        // 정상 완료가 아니면 마지막 안전망으로 Mock 동기 생성.
        // (GenerateResultAsync가 내부에서 fallback을 처리하므로 여기 오는 일은 거의 없다)
        if (generationTask.Status == TaskStatus.RanToCompletion && generationTask.Result != null)
        {
            Data.result = generationTask.Result;
        }
        else
        {
            Debug.LogWarning("[RemnantsRoom] 결과 생성 Task가 비정상 종료되어 Mock으로 대체합니다. " +
                             "상태: " + generationTask.Status);
            Data.result = mockGenerator.Generate(Data);
        }

        reportView.Show(Data);

        overlayGroup.blocksRaycasts = true;
        yield return Fade(overlayGroup.alpha, 1f);
        ActivateOnly(resultReportPanel);
        yield return Fade(1f, 0f);
        overlayGroup.blocksRaycasts = false;
        transitionRoutine = null;
    }

    /// <summary>
    /// 설정된 생성 방식에 따라 결과를 만든다.
    /// Convai 실패(설정 누락/연결 실패/timeout 등) 시 경고를 남기고 Mock으로 대체하므로
    /// 이 Task는 예외를 던지지 않는 것을 목표로 한다.
    /// </summary>
    private async Task<RemnantsResult> GenerateResultAsync()
    {
        if (generationMode == RemnantsStoryGenerationMode.ConvaiWithMockFallback && convaiGenerator != null)
        {
            try
            {
                return await convaiGenerator.GenerateAsync(Data);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("[RemnantsRoom] Convai 결과 생성 실패, Mock으로 대체합니다: " + exception.Message);
            }
        }
        else if (generationMode == RemnantsStoryGenerationMode.ConvaiWithMockFallback)
        {
            Debug.LogWarning("[RemnantsRoom] ConvaiRemnantsStoryGenerator가 연결되지 않아 Mock을 사용합니다.");
        }

        return await mockGenerator.GenerateAsync(Data);
    }

    private void ActivateOnly(GameObject target)
    {
        GameObject[] panels =
        {
            idlePanel, introPanel, objectSelectPanel, featureSelectPanel,
            loadingPanel, resultReportPanel, comparePanel,
        };
        foreach (GameObject panel in panels)
        {
            if (panel != null) panel.SetActive(panel == target);
        }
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
