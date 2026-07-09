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
