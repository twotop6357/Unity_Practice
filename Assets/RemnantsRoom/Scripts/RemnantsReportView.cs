using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ResultReportPanel: 생성된 기록 보고서를 표시한다.
/// 수치 게이지, 보고서 문구, 개발자용 JSON 미리보기를 갱신한다.
/// </summary>
public class RemnantsReportView : MonoBehaviour
{
    [Header("연결 컨트롤러")]
    [SerializeField] private RemnantsRoomFlowController flowController;

    [Header("물건 / 유형")]
    [SerializeField] private TextMeshProUGUI objectNameText;
    [SerializeField] private TextMeshProUGUI storyTypeText;

    [Header("수치 게이지 (Filled Image + 값 텍스트)")]
    [SerializeField] private Image emotionalFill;
    [SerializeField] private TextMeshProUGUI emotionalValueText;
    [SerializeField] private Image archiveFill;
    [SerializeField] private TextMeshProUGUI archiveValueText;
    [SerializeField] private Image interpretationFill;
    [SerializeField] private TextMeshProUGUI interpretationValueText;

    [Header("보고서 문구")]
    [SerializeField] private TextMeshProUGUI reportTitleText;
    [SerializeField] private TextMeshProUGUI shortSentenceText;
    [SerializeField] private TextMeshProUGUI reportBodyText;

    [Header("개발자용 JSON 미리보기")]
    [SerializeField] private TextMeshProUGUI jsonPreviewText;

    [Header("생성 방식 표시")]
    [SerializeField] private TextMeshProUGUI sourceText;

    [Header("하단 버튼")]
    [SerializeField] private Button compareButton;
    [SerializeField] private Button retryButton;
    [SerializeField] private Button homeButton;

    private void Awake()
    {
        compareButton.onClick.AddListener(() => flowController.GoToCompare());
        retryButton.onClick.AddListener(() => flowController.RetryExperience());
        homeButton.onClick.AddListener(() => flowController.GoToIdle());
    }

    /// <summary>결과 데이터를 화면에 반영한다. (FlowController가 로딩 완료 후 호출)</summary>
    public void Show(RemnantsExperimentData data)
    {
        RemnantsResult result = data.result;
        if (result == null) return;

        objectNameText.text = data.selectedObjectName;
        storyTypeText.text = result.storyTypeKo + "  ·  " + result.storyType;

        SetGauge(emotionalFill, emotionalValueText, result.emotionalLevel);
        SetGauge(archiveFill, archiveValueText, result.archiveLevel);
        SetGauge(interpretationFill, interpretationValueText, result.interpretationLevel);

        reportTitleText.text = result.reportTitle;
        shortSentenceText.text = result.shortSentence;
        reportBodyText.text = string.IsNullOrWhiteSpace(result.finalSentence)
            ? result.reportBody
            : result.reportBody + "\n\n" + result.finalSentence;

        if (sourceText != null)
            sourceText.text = "생성 방식: " + FormatSource(result.source);

        // Mock/Convai 어느 쪽이든 최종 RemnantsResult 직렬화 결과가 그대로 표시된다.
        jsonPreviewText.text = JsonUtility.ToJson(result, true);
    }

    private static string FormatSource(string source)
    {
        switch (source)
        {
            case "mock_remnants_story_generator": return "Mock Generator";
            case "convai_remnants_story_generator": return "Convai Character";
            case "convai_parse_failed_fallback": return "Convai Character (원문 표시)";
            default: return string.IsNullOrWhiteSpace(source) ? "알 수 없음" : source;
        }
    }

    private static void SetGauge(Image fill, TextMeshProUGUI valueText, int level)
    {
        if (fill != null) fill.fillAmount = level / 100f;
        if (valueText != null) valueText.text = level + " / 100";
    }
}
