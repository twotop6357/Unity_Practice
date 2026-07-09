using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// FeatureSelectPanel: 다섯 개의 질문을 단계형으로 진행하며
/// 사용자가 물건의 특징(흔적/사용감/장소/감정/의미)을 직접 부여하게 한다.
/// 하나의 패널 안에서 질문 텍스트와 선택지 버튼만 갱신한다.
/// </summary>
public class RemnantsFeatureSelectController : MonoBehaviour
{
    /// <summary>선택지 정의: 표시 문구, 키워드, 여섯 축 점수.</summary>
    private class ChoiceDef
    {
        public string text;
        public string keyword;
        public int usage;
        public int preservation;
        public int travel;
        public int emotional;
        public int message;
        public int secret;

        public ChoiceDef(string text, string keyword,
            int usage, int preservation, int travel, int emotional, int message, int secret)
        {
            this.text = text;
            this.keyword = keyword;
            this.usage = usage;
            this.preservation = preservation;
            this.travel = travel;
            this.emotional = emotional;
            this.message = message;
            this.secret = secret;
        }
    }

    private class QuestionDef
    {
        public string id;
        public string title;
        public ChoiceDef[] choices;

        public QuestionDef(string id, string title, ChoiceDef[] choices)
        {
            this.id = id;
            this.title = title;
            this.choices = choices;
        }
    }

    [Header("연결 컨트롤러")]
    [SerializeField] private RemnantsRoomFlowController flowController;

    [Header("질문 UI")]
    [SerializeField] private TextMeshProUGUI progressText;
    [SerializeField] private TextMeshProUGUI questionText;

    [Header("선택지 버튼 (최대 6개, 순서 일치 필수)")]
    [SerializeField] private Button[] choiceButtons;
    [SerializeField] private TextMeshProUGUI[] choiceLabels;

    [Header("하단 버튼")]
    [SerializeField] private Button backButton;

    private QuestionDef[] questions;
    private int currentIndex;

    private void Awake()
    {
        questions = BuildQuestions();

        for (int i = 0; i < choiceButtons.Length; i++)
        {
            int index = i; // 클로저 캡처용
            choiceButtons[i].onClick.AddListener(() => OnChoiceSelected(index));
        }
        backButton.onClick.AddListener(OnBack);
    }

    /// <summary>첫 질문부터 다시 시작한다. (FlowController가 패널 진입 시 호출)</summary>
    public void StartQuestions()
    {
        currentIndex = 0;
        ShowCurrentQuestion();
    }

    private void ShowCurrentQuestion()
    {
        QuestionDef question = questions[currentIndex];

        progressText.text = (currentIndex + 1) + " / " + questions.Length;
        questionText.text = question.title;

        for (int i = 0; i < choiceButtons.Length; i++)
        {
            bool used = i < question.choices.Length;
            choiceButtons[i].gameObject.SetActive(used);
            if (used) choiceLabels[i].text = question.choices[i].text;
        }
    }

    private void OnChoiceSelected(int choiceIndex)
    {
        QuestionDef question = questions[currentIndex];
        if (choiceIndex >= question.choices.Length) return;

        ChoiceDef choice = question.choices[choiceIndex];
        var answer = new FeatureAnswer
        {
            questionId = question.id,
            answerText = choice.text,
            keyword = choice.keyword,
            usageScore = choice.usage,
            preservationScore = choice.preservation,
            travelScore = choice.travel,
            emotionalScore = choice.emotional,
            messageScore = choice.message,
            secretScore = choice.secret,
        };
        flowController.Data.SetAnswer(currentIndex, answer);

        if (currentIndex >= questions.Length - 1)
        {
            flowController.StartLoadingAndGenerate();
        }
        else
        {
            currentIndex++;
            ShowCurrentQuestion();
        }
    }

    /// <summary>이전 질문으로, 첫 질문에서는 물건 선택 화면으로 돌아간다.</summary>
    private void OnBack()
    {
        if (currentIndex > 0)
        {
            currentIndex--;
            ShowCurrentQuestion();
        }
        else
        {
            flowController.GoToObjectSelect();
        }
    }

    // ---- 질문/선택지 데이터 (프로토타입: 스크립트에 고정) ----
    // 점수 순서: usage, preservation, travel, emotional, message, secret

    private static QuestionDef[] BuildQuestions()
    {
        return new[]
        {
            new QuestionDef("surface_trace",
                "이 물건의 표면에는 어떤 흔적이 남아 있을 것 같나요?",
                new[]
                {
                    new ChoiceDef("자주 만져 닳은 부분", "손때", 3, 0, 0, 1, 0, 0),
                    new ChoiceDef("오래 보관되어 바랜 부분", "바램", 0, 3, 0, 1, 0, 0),
                    new ChoiceDef("어딘가에 부딪혀 생긴 흠집", "흠집", 0, 0, 3, 0, 0, 1),
                    new ChoiceDef("물이나 습기가 스민 얼룩", "얼룩", 0, 0, 1, 2, 1, 0),
                    new ChoiceDef("거의 손상되지 않은 깨끗한 표면", "무결", 0, 1, 0, 0, 1, 2),
                }),

            new QuestionDef("usage_pattern",
                "이 물건은 어떻게 사용되었을 것 같나요?",
                new[]
                {
                    new ChoiceDef("매일 반복해서 사용되었다", "일상", 3, 0, 0, 1, 0, 0),
                    new ChoiceDef("중요한 순간에만 꺼내졌다", "의례", 0, 1, 0, 2, 0, 1),
                    new ChoiceDef("오랫동안 잊힌 채 보관되었다", "침잠", 0, 3, 0, 0, 0, 1),
                    new ChoiceDef("여러 장소를 이동하며 함께했다", "동행", 1, 0, 3, 0, 0, 0),
                    new ChoiceDef("누군가에게 전달되기 위해 남겨졌다", "전달", 0, 0, 0, 0, 3, 1),
                }),

            new QuestionDef("stayed_place",
                "이 물건은 어디에 가장 오래 머물렀을 것 같나요?",
                new[]
                {
                    new ChoiceDef("책상 서랍 안쪽", "서랍", 1, 2, 0, 0, 0, 1),
                    new ChoiceDef("가방 깊은 곳", "가방", 1, 0, 2, 0, 0, 1),
                    new ChoiceDef("비 오는 거리", "빗길", 0, 0, 2, 2, 0, 0),
                    new ChoiceDef("침대 옆 작은 자리", "머리맡", 2, 0, 0, 2, 0, 0),
                    new ChoiceDef("낡은 상자 안", "상자", 0, 3, 0, 0, 0, 1),
                    new ChoiceDef("누군가의 주머니 속", "주머니", 0, 0, 1, 0, 1, 2),
                }),

            new QuestionDef("emotional_tone",
                "이 물건에는 어떤 감정이 가장 많이 남아 있을 것 같나요?",
                new[]
                {
                    new ChoiceDef("그리움", "그리움", 0, 1, 0, 3, 0, 0),
                    new ChoiceDef("기다림", "기다림", 0, 1, 0, 1, 2, 0),
                    new ChoiceDef("안도감", "안도", 2, 1, 0, 1, 0, 0),
                    new ChoiceDef("후회", "후회", 0, 0, 0, 2, 2, 0),
                    new ChoiceDef("설렘", "설렘", 0, 0, 2, 1, 1, 0),
                    new ChoiceDef("조용한 체념", "체념", 0, 2, 0, 1, 0, 1),
                }),

            new QuestionDef("object_meaning",
                "이 물건은 누군가에게 어떤 의미였을 것 같나요?",
                new[]
                {
                    new ChoiceDef("다시 돌아갈 수 없는 시간의 증거", "증거", 0, 2, 0, 2, 0, 0),
                    new ChoiceDef("누군가를 기억하기 위한 작은 표식", "표식", 0, 1, 0, 2, 1, 0),
                    new ChoiceDef("평범한 일상을 지탱하던 도구", "도구", 3, 0, 0, 0, 0, 0),
                    new ChoiceDef("끝내 전하지 못한 마음", "미전", 0, 0, 0, 1, 3, 0),
                    new ChoiceDef("새로운 곳으로 떠나기 전의 흔적", "여정", 0, 0, 3, 0, 0, 0),
                    new ChoiceDef("아무도 모르게 간직한 비밀", "비밀", 0, 1, 0, 0, 0, 3),
                }),
        };
    }
}
