# Space Debris Collectors: 핵심 시스템 기록

1인 개발 프로젝트 'Space Debris Collectors'에서 구현한 주요 모듈을 선별하여 정리한 저장소입니다.
단순 기능 구현보다는 라이브 서비스 및 유지보수 효율을 고려한 **코드 설계**, **데이터 기반 확장성**, **개발 자동화 도구** 구현에 집중했습니다.

- **개발 기간**: 2024.10 ~ 2025.01 (2.5개월)
- **프로젝트 규모**: 약 170여 개의 스크립트 중 주요 로직 선별

---

## 📂 저장소 구조

```
Assets/
├── Editor/
│   ├── SimpleMCP/            # AI(LLM) 에디터 연동 서버
│   ├── BalanceSimulator/     # 밸런스 시뮬레이션 및 분석기
│   └── ThemeSystem/          # UI 디자인 시스템 관리 도구
├── _Scripts/
│   ├── Common/
│   │   ├── Core/             # EventBus, Singleton 등 기반 유틸
│   │   └── Managers/         # 데이터, 저장소, 설정 관리자들
│   ├── GamePlay/
│   │   └── Entities/         # 적 AI 및 투사체 물리 핵심 로직
│   └── UI/
│       └── ThemeSystem/      # 런타임 UI 테마 동적 바인딩
└── _Project/GameData/        # 게임 수치 밸런싱용 데이터 (CSV/JSON)
```

---

## 1. SimpleMCP: 유니티-LLM 연동 시스템

에디터와 외부 LLM을 연결해 AI가 에디터를 직접 분석하고 제어할 수 있도록 돕는 **HTTP 기반 MCP 서버**를 직접 구현한 결과물입니다.

- **배경**: 반복적인 UI 배치나 수치 조정 등 수동 작업을 줄이고자 AI가 에디터 상황을 직접 이해하도록 환경을 구축함.
- **기능**: AI가 씬 계층 구조를 읽어오거나 명령어로 컴포넌트 수치를 즉시 수정함. 에러 로그를 분석해 직접 원인을 찾는 자율 디버깅 프로세스 포함.

📁 [SimpleMCPServer.cs](Assets/Editor/SimpleMCP/SimpleMCPServer.cs)

---

## 2. 밸런스 분석기 (전투 시뮬레이션)

![Balance Analyzer](docs/밸런스시뮬레이터.png)

기본 데이터가 실제 게임에서 어떻게 작동할지 빌드 없이 미리 검증해보는 전용 툴입니다.

- 수만 번의 전투 루프를 1초 내에 연산하여 적 HP 증가 폭과 플레이어 DPS 추이를 시각화함.
- 업그레이드 항목별 효율을 계산해주어 기획 의도에 맞는 수치 튜닝이 가능함.

📁 [BalanceSimulatorWindow.cs](Assets/Editor/BalanceSimulator/BalanceSimulatorWindow.cs)

---

## 3. 통합 테마 시스템 및 다국어 파이프라인

상용 게임 수준의 디자인 일관성을 유지하고, 해외 출시 확장성을 고려해 구축한 시스템입니다.

| | | |
|:---:|:---:|:---:|
| ![테마 1](docs/theme1.png) | ![테마 2](docs/theme2.png) | ![테마 3](docs/theme3.png) |
| ![테마 4](docs/theme4.png) | ![테마 5](docs/theme5.png) | |

- **UI 테마 매니저**: 색상, 폰트, 스프라이트 등 디자인 요소를 데이터 시트에서 일괄 관리함. 런타임에 데이터만 바꾸면 전체 UI 룩앤필이 즉시 변경됨.
- **현지화(Localization)**: 유니티 공식 패키지를 활용한 키 기반 텍스트 관리. 에디터 툴과 연동하여 기획자가 코드 작업 없이 언어를 즉시 확장할 수 있는 구조임.

📁 [ThemeManager.cs](Assets/_Scripts/UI/ThemeSystem/ThemeManager.cs), [UIThemeBinder.cs](Assets/_Scripts/UI/ThemeSystem/UIThemeBinder.cs), [LocalizedTextUpdater.cs](Assets/_Scripts/UI/Common/LocalizedTextUpdater.cs)

---

## 4. 시스템 초기화 및 안정성 확보

1인 개발 시 빈번하게 발생하는 초기화 순서 꼬임(Race Condition)을 원천 차단하기 위한 설계입니다.

### 핵심 시스템
- **중앙 부트스트랩**: `CoreManager`를 통한 시스템 초기화 및 전역 상태 관리.
- **리소스 및 씬 관리**: `Addressables` 연동 비동기 로딩 및 메모리 최적화 정책.

📁 [CoreManager.cs](Assets/_Scripts/Common/Managers/CoreManager.cs), [SceneTransitionManager.cs](Assets/_Scripts/Common/Managers/SceneTransitionManager.cs), [SaveDataManager.cs](Assets/_Scripts/Common/Managers/SaveDataManager.cs), [AchievementManager.cs](Assets/_Scripts/GamePlay/Achievements/AchievementManager.cs)

> 상세 설계 내용은 **[ARCHITECTURE.md](ARCHITECTURE.md)** 참고.

---

## 5. 이벤트 기반 아키텍처 (EventBus)

시스템 간 참조 관계를 없애고 결합도를 낮춘 **발행/구독(Pub/Sub)** 모델입니다.

```csharp
// 발사 이벤트 발행
EventBus.Publish(new Weapon.Fired { WeaponID = "Laser_MK1" });

// 사운드 시스템에서 구독 (무기를 몰라도 작동)
EventBus.Subscribe<Weapon.Fired>(PlayFireSound);
```

📁 [EventBus.cs](Assets/_Scripts/Common/Core/EventBus.cs), [GameEvents.cs](Assets/_Scripts/Common/Core/GameEvents.cs)

---

## 6. 데이터 기반 투사체 시스템

투사체 물리나 이동 방식을 코드 수정 없이 **JSON 데이터**만으로 교체하는 전략 패턴입니다. 새로운 공격 타입 추가 시 데이터 추가만으로 대응할 수 있습니다.

📁 [ProjectileController.cs](Assets/_Scripts/GamePlay/Entities/ProjectileController.cs), [ProjectileBehaviorFactory.cs](Assets/_Scripts/GamePlay/Entities/ProjectileBehaviors/ProjectileBehaviorFactory.cs)

---

## 7. 행동 조립 기반 적 AI (Composition)

거대 상속 구조 피하고 작은 행동(Behavior) 블록들을 조립해 만드는 방식을 썼습니다. 추적이나 대기 같은 블록 조합만으로 수십 종의 적 패턴 생성이 가능합니다.

📁 [EnemyController.cs](Assets/_Scripts/GamePlay/Entities/EnemyController.cs)

---

## 8. 통합 데이터 처리 레이어

모든 기획 데이터를 외부 데이터(CSV/JSON)로 관리하며 비동기로 로딩/캐싱하는 레이어입니다. 제네릭 사용으로 중복 코드를 제거했습니다.

📁 [DataManager.cs](Assets/_Scripts/Common/Managers/DataManager.cs)

---

## 9. 퀘스트 엔진 및 상태 제어

배달, 수리 등 복잡한 전개과정을 관리하는 상태 머신입니다. 공간 트리거와 연동하여 퀘스트 시퀀스를 유연하게 제어합니다.

📁 [QuestController.cs](Assets/_Scripts/GamePlay/Managers/QuestController.cs)

