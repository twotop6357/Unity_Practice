using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ComparePanel: 처음 선택한 물건(좌측)과
/// 사용자가 부여한 다섯 가지 특징(우측)을 나란히 보여준다.
/// </summary>
public class RemnantsCompareView : MonoBehaviour
{
    [Header("연결 컨트롤러")]
    [SerializeField] private RemnantsRoomFlowController flowController;

    [Header("좌측 카드: 처음 선택한 물건")]
    [SerializeField] private TextMeshProUGUI objectNameText;
    [SerializeField] private Image objectIconImage;

    [Header("우측 카드: 부여된 특징 값")]
    [SerializeField] private TextMeshProUGUI surfaceTraceText;
    [SerializeField] private TextMeshProUGUI usagePatternText;
    [SerializeField] private TextMeshProUGUI stayedPlaceText;
    [SerializeField] private TextMeshProUGUI emotionalToneText;
    [SerializeField] private TextMeshProUGUI objectMeaningText;

    [Header("하단 버튼")]
    [SerializeField] private Button retryButton;
    [SerializeField] private Button homeButton;

    private void Awake()
    {
        retryButton.onClick.AddListener(() => flowController.RetryExperience());
        homeButton.onClick.AddListener(() => flowController.GoToIdle());
    }

    /// <summary>선택 요약을 화면에 반영한다. (FlowController가 패널 진입 전 호출)</summary>
    public void Show(RemnantsExperimentData data, Sprite objectIcon)
    {
        objectNameText.text = data.selectedObjectName;
        if (objectIcon != null) objectIconImage.sprite = objectIcon;

        surfaceTraceText.text = AnswerOrDash(data.surfaceTrace);
        usagePatternText.text = AnswerOrDash(data.usagePattern);
        stayedPlaceText.text = AnswerOrDash(data.stayedPlace);
        emotionalToneText.text = AnswerOrDash(data.emotionalTone);
        objectMeaningText.text = AnswerOrDash(data.objectMeaning);
    }

    private static string AnswerOrDash(FeatureAnswer answer)
    {
        return answer != null ? answer.answerText : "-";
    }
}
