using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// ObjectSelectPanel: 물건 카드 6개의 표시/선택을 관리한다.
/// 이 단계에서는 물건의 특징을 미리 단정하지 않고,
/// 중립적인 이름과 실루엣만 보여준다.
/// </summary>
public class RemnantsObjectSelectController : MonoBehaviour
{
    // 물건 목록 (프로토타입: 스크립트에 고정)
    private static readonly string[] ObjectIds =
    {
        "film_camera", "small_key", "folded_umbrella",
        "letter_envelope", "wristwatch", "old_music_box",
    };

    private static readonly string[] ObjectNames =
    {
        "필름 카메라", "작은 열쇠", "접힌 우산",
        "봉투에 든 편지", "손목시계", "낡은 오르골",
    };

    [Header("연결 컨트롤러")]
    [SerializeField] private RemnantsRoomFlowController flowController;

    [Header("물건 카드 (순서 일치 필수)")]
    [SerializeField] private Button[] cardButtons;
    [SerializeField] private Image[] cardIconImages;
    [SerializeField] private TextMeshProUGUI[] cardNameTexts;
    [SerializeField] private GameObject[] cardSelectionBorders;

    [Header("물건 실루엣 스프라이트 (카드 순서와 일치)")]
    [SerializeField] private Sprite[] objectIcons;

    [Header("하단 버튼")]
    [SerializeField] private Button backButton;
    [SerializeField] private Button nextButton;

    private int selectedIndex = -1;

    private void Awake()
    {
        for (int i = 0; i < cardButtons.Length; i++)
        {
            int index = i; // 클로저 캡처용
            cardButtons[i].onClick.AddListener(() => OnCardSelected(index));
        }
        backButton.onClick.AddListener(() => flowController.GoToIntro());
        nextButton.onClick.AddListener(OnNext);

        // 카드 UI에 이름/실루엣 반영
        for (int i = 0; i < cardNameTexts.Length && i < ObjectNames.Length; i++)
        {
            cardNameTexts[i].text = ObjectNames[i];
        }
        for (int i = 0; i < cardIconImages.Length && i < objectIcons.Length; i++)
        {
            if (objectIcons[i] != null) cardIconImages[i].sprite = objectIcons[i];
        }
    }

    private void Start()
    {
        ResetSelection();
    }

    /// <summary>선택 상태 초기화. (처음으로 / 다시 하기 시 FlowController가 호출)</summary>
    public void ResetSelection()
    {
        selectedIndex = -1;
        UpdateSelectionVisual();
        if (nextButton != null) nextButton.interactable = false;
    }

    /// <summary>ComparePanel에서 재사용할 선택된 물건의 실루엣.</summary>
    public Sprite GetSelectedIcon()
    {
        if (selectedIndex < 0 || selectedIndex >= objectIcons.Length) return null;
        return objectIcons[selectedIndex];
    }

    private void OnCardSelected(int index)
    {
        selectedIndex = index;
        UpdateSelectionVisual();
        nextButton.interactable = true;
    }

    private void OnNext()
    {
        if (selectedIndex < 0) return;

        flowController.Data.selectedObjectId = ObjectIds[selectedIndex];
        flowController.Data.selectedObjectName = ObjectNames[selectedIndex];
        flowController.GoToFeatureSelect();
    }

    private void UpdateSelectionVisual()
    {
        for (int i = 0; i < cardSelectionBorders.Length; i++)
        {
            if (cardSelectionBorders[i] != null)
            {
                cardSelectionBorders[i].SetActive(i == selectedIndex);
            }
        }
    }
}
