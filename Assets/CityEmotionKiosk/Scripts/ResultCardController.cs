using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 결과 카드 패널 제어.
/// 생성된 result 데이터를 씬에 배치된 카드 UI에 출력하고,
/// 개발자용 JSON 미리보기를 표시한다.
/// </summary>
public class ResultCardController : MonoBehaviour
{
    [SerializeField] private KioskFlowManager flowManager;

    [Header("결과 카드 (씬 배치)")]
    [SerializeField] private TextMeshProUGUI resultTitleText;
    [SerializeField] private TextMeshProUGUI emotionTypeText;
    [SerializeField] private Image selectedColorBlock;
    [SerializeField] private TextMeshProUGUI rgbText;
    [SerializeField] private TextMeshProUGUI shortSentenceText;
    [SerializeField] private TextMeshProUGUI cardBodyText;

    [Header("JSON 미리보기 (개발자용)")]
    [SerializeField] private TextMeshProUGUI jsonPreviewText;

    [Header("버튼")]
    [SerializeField] private Button viewWaveButton;
    [SerializeField] private Button retryButton;
    [SerializeField] private Button homeButton;

    private void Awake()
    {
        viewWaveButton.onClick.AddListener(flowManager.GoToWaveInteraction);
        retryButton.onClick.AddListener(flowManager.RetryExperience);
        homeButton.onClick.AddListener(flowManager.GoToIdle);
    }

    /// <summary>패널이 표시될 때 현재 세션의 결과 데이터를 UI에 출력한다.</summary>
    public void OnPanelShown()
    {
        CityMemoryResult result = flowManager.Result;
        SelectedColorData color = flowManager.SelectedColor;
        if (result == null) return; // 결과 없이 열리는 경우 방어

        resultTitleText.text = result.resultTitle;
        emotionTypeText.text = $"{result.emotionType} · {result.emotionTypeKo}";
        shortSentenceText.text = result.shortSentence;
        cardBodyText.text = result.cardBody;

        // 선택 색상 블록 + RGB / HEX 표시
        selectedColorBlock.color = color.ToColor();
        rgbText.text = $"R {Mathf.RoundToInt(color.r * 255f)} · G {Mathf.RoundToInt(color.g * 255f)} · B {Mathf.RoundToInt(color.b * 255f)}\n{color.hex}";

        // 개발자용: 실제 AI API 응답을 흉내 낸 JSON 미리보기
        jsonPreviewText.text = BuildResultJson(result);
    }

    /// <summary>result를 API 응답 형태의 JSON 문자열로 변환한다. (숫자는 소수 둘째 자리까지)</summary>
    private static string BuildResultJson(CityMemoryResult result)
    {
        return JsonUtility.ToJson(result, true);
    }
}
