# 도시 감정 기록소

> 빛의 기억: 도시의 하루를 기록하다

사용자가 선택한 색상과 도시 감정 테스트 답변을 Convai 캐릭터가 해석하여 개인화된 도시 기억 카드와 빛의 파형을 생성하는 Unity 전시 키오스크입니다.

![도시 감정 기록소 시작 화면](Assets/CityEmotionKiosk/Documentation/Screenshots/01-idle.png)

## 주요 기능

### 1. 도시 색상 만들기

RGB 슬라이더와 프리셋으로 도시를 대표하는 색상을 선택합니다. 선택한 색상은 HEX 값과 함께 결과 카드 및 파형 연출에 사용됩니다.

![RGB 색상 선택](Assets/CityEmotionKiosk/Documentation/Screenshots/02-color-selection.png)

### 2. 도시 감정 테스트

시간대, 감정, 소리, 빛에 관한 네 가지 질문을 통해 사용자의 도시 기억을 수집합니다.

![도시 감정 테스트](Assets/CityEmotionKiosk/Documentation/Screenshots/03-emotion-test.png)

### 3. Convai AI 결과 생성

선택 색상과 감정 답변을 Convai 캐릭터에 텍스트 프롬프트로 전달합니다. 응답을 기다리는 동안 Loading 화면을 최소 1.5초 표시하며, 통신 또는 JSON 파싱에 실패하면 Mock 결과로 자연스럽게 진행합니다.

![AI 결과 생성 로딩](Assets/CityEmotionKiosk/Documentation/Screenshots/04-ai-loading.png)

### 4. 도시 기억 결과 카드

AI가 생성한 감정 유형, 제목, 한 줄 요약, 본문과 선택 색상을 카드로 표시합니다. 개발 확인용 영역에서는 정규화된 결과 JSON과 결과 출처를 확인할 수 있습니다.

![도시 기억 결과 카드](Assets/CityEmotionKiosk/Documentation/Screenshots/05-result-card.png)

### 5. 빛의 파형

결과의 `emotionType`, `waveKeyword`, 속도, 강도와 선택 색상을 UI 파형 애니메이션에 반영합니다.

![빛의 파형 인터랙션](Assets/CityEmotionKiosk/Documentation/Screenshots/06-wave-interaction.png)

지원 패턴:

| 감정 | 키워드 | 연출 |
|---|---|---|
| Calm | `slow_pulse` | 느린 호흡형 확대·축소 |
| Vital | `bright_wave` | 빠른 진동과 밝은 코어 |
| Lonely | `distant_flicker` | 불규칙한 투명도 깜빡임 |
| Dreamy | `dreamy_orbit` | 회전, 부유, 보라·청록 혼합 |

## 체험 흐름

```text
Idle
  → Color Select
  → Emotion Test
  → Loading
  → Convai AI 응답
  → Result Card
  → Wave Interaction
```

UI는 씬에 미리 배치된 uGUI 오브젝트를 `SerializeField`로 연결하여 제어합니다. 런타임 UI 생성이나 Editor 기반 UI 자동 생성은 사용하지 않습니다.

## Convai 연동 구조

`KioskFlowManager`는 `IAIResultProvider`만 사용하며 Convai SDK 세부 구현은 `ConvaiResultProvider`가 담당합니다.

```text
KioskFlowManager
  └─ IAIResultProvider
      └─ ConvaiResultProvider
          ├─ CityMemoryConvaiRequest
          ├─ ConvaiPlayer.SendTextMessage
          ├─ Convai transcript/event 수신
          ├─ JSON 추출·검증·정규화
          └─ MockAIResultGenerator fallback
```

Convai 응답은 다음 데이터를 포함합니다.

```json
{
  "emotionType": "Calm",
  "emotionTypeKo": "고요한 도시",
  "resultTitle": "고요한 밤의 도시",
  "shortSentence": "당신의 도시는 조용한 빛으로 기억됩니다.",
  "cardBody": "선택한 색은 밤의 거리 위에 번지는 빛을 닮았습니다.",
  "waveKeyword": "slow_pulse",
  "recommendedWaveSpeed": 0.7,
  "recommendedWaveIntensity": 0.4
}
```

수신기는 Convai의 LLM 원문 스트림과 TTS/자막 스트림을 분리해 처리합니다. JSON 앞뒤 텍스트 제거, 필수 필드 검증, 구형 wave 키워드 변환, 수치 범위 제한 및 분할 transcript 누적 방어 로직이 포함되어 있습니다.

## 실행 환경

- Unity `2022.3.62f3`
- Universal Render Pipeline `14.0.12`
- TextMesh Pro `3.0.7`
- Input System `1.19.0`
- Convai SDK for Unity
- Newtonsoft JSON package 포함

메인 씬:

```text
Assets/Scenes/CityEmotionKioskScene.unity
```

## 실행 방법

1. Unity Hub에서 프로젝트를 Unity `2022.3.62f3`로 엽니다.
2. `Assets/Scenes/CityEmotionKioskScene.unity`을 엽니다.
3. Convai 설정 창에서 API Key가 구성되어 있는지 확인합니다.
4. `Managers` 오브젝트의 `ConvaiCharacter`에 Character ID가 설정되어 있는지 확인합니다.
5. Play Mode를 시작합니다.

API Key는 코드 또는 일반 Inspector 문자열에 하드코딩하지 않습니다. 로컬 설정 파일인 `Assets/Resources/ConvaiSettings.asset`은 `.gitignore`에서 제외됩니다.

## 주요 스크립트

| 파일 | 역할 |
|---|---|
| `KioskFlowManager.cs` | 전체 화면 흐름과 세션 데이터 관리 |
| `ColorSelectController.cs` | RGB/HEX 및 프리셋 색상 선택 |
| `EmotionTestController.cs` | 네 문항 감정 테스트 |
| `ConvaiResultProvider.cs` | Convai 연결, 응답 수신, JSON 파싱 |
| `MockAIResultGenerator.cs` | Convai 실패 시 로컬 결과 생성 |
| `ResultCardController.cs` | 결과 카드와 JSON 미리보기 출력 |
| `WaveInteractionController.cs` | 감정 기반 빛의 파형 애니메이션 |

스크립트 경로:

```text
Assets/CityEmotionKiosk/Scripts
```

## 폰트

키오스크 씬의 모든 TextMesh Pro UI는 다음 폰트를 사용합니다.

```text
Assets/Resources/Fonts/Font SDF.asset
```

## 오류 처리

다음 상황에서는 체험을 중단하지 않고 Mock 결과로 전환합니다.

- Convai API Key 또는 Character ID 누락
- 캐릭터 연결 실패
- 응답 시간 초과
- JSON 객체 미수신
- 필수 필드 또는 허용 값 오류
- JSON 파싱 실패

실패 원인은 Unity Console에 기록되며 결과 JSON의 `source`가 `convai`, `mock`, 또는 `mock-fallback`으로 표시됩니다.

---

# 남겨진 것들의 방

> 사물을 선택하고 남겨진 흔적을 해석해 하나의 기억 기록으로 완성하는 Convai 기반 전시 키오스크

`RemnantsRoomPrototypeScene`은 사용자가 하나의 사물을 고르고, 표면의 흔적·사용 방식·머문 장소·남은 감정·물건의 의미에 관한 질문에 답하면 그 선택을 분석해 개인화된 기록 보고서를 생성합니다.

![남겨진 것들의 방 시작 화면](Assets/RemnantsRoom/Documentation/Screenshots/01-idle-1.png)

## 체험 흐름

```text
Idle
  → 체험 안내
  → 물건 선택
  → 특징 질문 5문항
  → Convai 결과 생성
  → 기록 보고서
  → 선택 내용 비교
```

모든 UI는 씬의 `Canvas` 아래에 미리 배치되어 있으며, `RemnantsRoomFlowController`가 패널 활성 상태와 페이드 전환을 관리합니다.

## 주요 화면과 기능

### 1. 체험 안내

결과가 정답이나 진단이 아니라 사용자의 선택을 바탕으로 구성한 가상의 기록임을 안내합니다.

![체험 안내 화면](Assets/RemnantsRoom/Documentation/Screenshots/02-intro.png)

### 2. 물건 선택

필름 카메라, 작은 열쇠, 접힌 우산, 봉투에 든 편지, 손목시계, 낡은 오르골 중 하나를 선택합니다. 선택한 물건의 ID, 이름, 아이콘은 이후 질문과 결과 화면에 전달됩니다.

![물건 선택 화면](Assets/RemnantsRoom/Documentation/Screenshots/03-object-selection.png)

### 3. 사물 특징 질문

다섯 단계의 질문을 통해 사물에 남은 흔적을 수집합니다.

- 표면에 남은 흔적
- 사용 방식
- 오래 머물렀던 장소
- 사물에 남은 감정
- 사용자에게 갖는 의미

각 답변은 사용성, 보존성, 이동성, 감정성, 메시지성, 비밀성 점수에 반영됩니다.

![사물 특징 질문 화면](Assets/RemnantsRoom/Documentation/Screenshots/04-feature-test.png)

### 4. Convai 기록 생성

선택한 사물과 답변, 계산된 점수를 `RemnantsStoryPromptBuilder`가 텍스트 프롬프트로 구성하고 `ConvaiPlayer.SendTextMessage`로 전달합니다.

![Convai 결과 생성 대기 화면](Assets/RemnantsRoom/Documentation/Screenshots/05-loading.png)

Loading 화면은 최소 연출 시간이 지나고 결과 생성 Task가 완료될 때까지 유지됩니다. `CharacterTurnCompleted` 이벤트만으로 완료하지 않으며 다음 조건을 모두 만족해야 결과 화면으로 이동합니다.

- Convai 응답에서 완전한 JSON 객체를 찾음
- 모든 필수 결과 필드가 채워짐
- 허용된 `storyType` 값임
- 마지막 transcript 이후 지정된 대기 시간 동안 추가 데이터가 없음

설정 누락, 연결 실패 또는 제한 시간 내 완전한 응답을 받지 못한 경우에만 Mock 생성기로 전환합니다.

### 5. 기록 보고서

Convai 결과를 기록 유형, 제목, 요약, 본문, 마무리 문장과 세 가지 분석 수치로 표시합니다.

![기록 보고서 화면](Assets/RemnantsRoom/Documentation/Screenshots/06-result-report.png)

주요 결과 데이터:

```json
{
  "source": "convai_remnants_story_generator",
  "storyType": "EmotionalEcho",
  "storyTypeKo": "감정의 잔향",
  "emotionalLevel": 74,
  "archiveLevel": 61,
  "interpretationLevel": 68,
  "reportTitle": "남겨진 빛의 기록",
  "shortSentence": "오래 머문 감정이 사물의 표면에서 다시 빛납니다.",
  "reportBody": "선택과 답변을 바탕으로 생성된 기록 본문",
  "finalSentence": "이 기록은 당신이 남긴 감정의 작은 보관함입니다.",
  "visualKeyword": "remnants_archive"
}
```

### 6. 선택 내용 비교

처음 선택한 물건과 다섯 문항의 답변을 한 화면에서 다시 보여주어, 결과가 어떤 선택에서 출발했는지 확인할 수 있습니다.

![선택 내용 비교 화면](Assets/RemnantsRoom/Documentation/Screenshots/07-comparison.png)

## Convai 연동 구조

```text
RemnantsRoomFlowController
  └─ IRemnantsStoryGenerator
      ├─ ConvaiRemnantsStoryGenerator
      │   ├─ RemnantsStoryPromptBuilder
      │   ├─ ConvaiCharacter / ConvaiPlayer
      │   ├─ Transcript 스트림 누적
      │   └─ RemnantsStoryResponseParser
      └─ MockRemnantsStoryGenerator
```

`ConvaiRemnantsStoryGenerator`는 원본 LLM transcript와 subtitle transcript를 각각 누적합니다. 스트리밍 도중 중복되는 조각은 제거하며, 전체 필드가 포함된 JSON이 검증된 후에만 결과를 반환합니다.

현재 씬에 설정된 Convai Character ID:

```text
b474f062-7b5b-11f1-9a3f-42010a7be02f
```

API Key는 코드나 일반 Inspector 문자열에 저장하지 않고 Convai SDK 설정 창에서 관리해야 합니다.

## 실행 방법

1. Unity `2022.3.62f3`에서 프로젝트를 엽니다.
2. `Assets/RemnantsRoom/Scenes/RemnantsRoomPrototypeScene.unity`를 엽니다.
3. Convai SDK 설정에서 API Key가 등록되어 있는지 확인합니다.
4. `ConvaiIntegrationRoot`의 Character ID와 연결 컴포넌트를 확인합니다.
5. Play Mode를 시작합니다.

## 주요 스크립트

| 파일 | 역할 |
|---|---|
| `RemnantsRoomFlowController.cs` | 패널 전환, 세션 데이터, Loading 및 결과 생성 흐름 |
| `RemnantsObjectSelectController.cs` | 사물 선택과 아이콘 관리 |
| `RemnantsFeatureSelectController.cs` | 다섯 문항 진행 및 답변 저장 |
| `RemnantsScoreCalculator.cs` | 답변별 여섯 가지 성향 점수 계산 |
| `RemnantsStoryPromptBuilder.cs` | Convai에 전달할 프롬프트 구성 |
| `ConvaiRemnantsStoryGenerator.cs` | Convai 연결, 메시지 전송, 전체 응답 수집 |
| `RemnantsStoryResponseParser.cs` | JSON 추출, 필수 필드 검증 및 정규화 |
| `MockRemnantsStoryGenerator.cs` | Convai 호출 실패 시 로컬 결과 생성 |
| `RemnantsReportView.cs` | 기록 보고서 출력 |
| `RemnantsCompareView.cs` | 사용자의 선택과 답변 비교 출력 |

스크립트 경로:

```text
Assets/RemnantsRoom/Scripts
```

## 스크린샷

문서용 화면은 다음 경로에 저장되어 있습니다.

```text
Assets/RemnantsRoom/Documentation/Screenshots
```
