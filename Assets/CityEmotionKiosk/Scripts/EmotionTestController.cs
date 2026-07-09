using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 감정 테스트 패널 제어.
/// 질문 4개를 한 패널 안에서 순서대로 표시하며,
/// 씬에 배치된 선택지 버튼 4개의 텍스트만 바꿔 재사용한다. (버튼 생성 없음)
/// </summary>
public class EmotionTestController : MonoBehaviour
{
    [SerializeField] private KioskFlowManager flowManager;

    [Header("UI (씬 배치)")]
    [SerializeField] private TextMeshProUGUI progressText;
    [SerializeField] private TextMeshProUGUI questionText;
    [SerializeField] private Button[] choiceButtons;         // 선택지 버튼 4개
    [SerializeField] private TextMeshProUGUI[] choiceLabels; // 각 버튼의 라벨
    [SerializeField] private Button prevButton;

    // 질문 / 선택지 데이터 (프로토타입: 내부 고정)
    private static readonly string[] Questions =
    {
        "Q1. 당신이 가장 오래 바라보고 싶은 도시는 언제인가요?",
        "Q2. 도시를 떠올리면 가장 먼저 드는 감정은?",
        "Q3. 당신이 기억하는 도시는 어떤 소리에 가까운가요?",
        "Q4. 도시의 빛은 당신에게 어떤 느낌인가요?"
    };

    private static readonly string[][] Choices =
    {
        new[] { "새벽", "낮", "저녁", "밤" },
        new[] { "고요함", "설렘", "외로움", "활기" },
        new[] { "지하철이 멀어지는 소리", "사람들의 대화", "빗소리", "자동차 불빛과 바람" },
        new[] { "차분히 스며드는 빛", "빠르게 지나가는 빛", "멀리서 깜빡이는 빛", "강하게 번지는 빛" }
    };

    private int currentQuestion;

    private void Awake()
    {
        for (int i = 0; i < choiceButtons.Length; i++)
        {
            int choiceIndex = i; // 클로저 캡처용 지역 변수
            choiceButtons[i].onClick.AddListener(() => OnChoiceSelected(choiceIndex));
        }
        prevButton.onClick.AddListener(OnPrevClicked);
    }

    /// <summary>패널이 표시될 때 항상 1번 질문부터 시작한다.</summary>
    public void OnPanelShown()
    {
        currentQuestion = 0;
        ShowQuestion();
    }

    /// <summary>현재 질문 인덱스에 맞춰 진행도 / 질문 / 선택지 텍스트를 갱신한다.</summary>
    private void ShowQuestion()
    {
        progressText.text = $"{currentQuestion + 1} / {Questions.Length}";
        questionText.text = Questions[currentQuestion];

        for (int i = 0; i < choiceLabels.Length; i++)
            choiceLabels[i].text = Choices[currentQuestion][i];
    }

    /// <summary>선택지 클릭: 답변 저장 후 다음 질문 또는 로딩으로.</summary>
    private void OnChoiceSelected(int choiceIndex)
    {
        flowManager.Answers.SetAnswer(currentQuestion, choiceIndex, Choices[currentQuestion][choiceIndex]);

        if (currentQuestion >= Questions.Length - 1)
        {
            flowManager.StartLoading(); // 4문항 완료 → 로딩
            return;
        }

        currentQuestion++;
        ShowQuestion();
    }

    /// <summary>이전 버튼: 이전 질문으로, 첫 질문이면 색상 선택 화면으로.</summary>
    private void OnPrevClicked()
    {
        if (currentQuestion > 0)
        {
            currentQuestion--;
            ShowQuestion();
        }
        else
        {
            flowManager.GoToColorSelect();
        }
    }
}
