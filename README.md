# Space Debris Collectors: 핵심 시스템 구현 명세

본 저장소는 1인 개발 프로젝트 'Space Debris Collectors'를 진행하며 설계한 주요 시스템들을 선별해 정리한 것입니다. 단순한 기능 구현보다는 **유지보수가 쉬운 코드 구조**, **데이터 기반의 확장성**, **개발 생산성을 높이는 도구 제작**에 중점을 두었습니다.

> **개발 기간**: 2024.10 ~ 2025.01 (2.5개월)
> **규모**: 전체 170여 개의 스크립트 중 핵심 모듈 위주로 구성

---

## 📂 프로젝트 구조

```
Assets/
├── Editor/
│   ├── SimpleMCP/            # 유니티-LLM 연동용 서버
│   ├── BalanceSimulator/     # 전투 데이터 시뮬레이션 및 분석기
│   └── ThemeSystem/          # UI 디자인 시스템 관리 도구
├── _Scripts/
│   ├── Common/
│   │   ├── Core/             # 이벤트 버스, 싱글톤 등 기반 유틸
│   │   └── Managers/         # 데이터, 저장소, 설정 관리자들
│   ├── GamePlay/
│   │   └── Entities/         # 적 AI와 투사체 물리 등 핵심 로직
│   └── UI/
│       └── ThemeSystem/      # 런타임 UI 테마 동적 바인딩
└── _Project/GameData/        # 게임 수치 밸런싱용 데이터 시트 (CSV/JSON)
```

---

## 1. SimpleMCP: 유니티-LLM 연동 서버

유니티 에디터와 외부 AI(LLM)를 연결하기 위해 **HTTP 기반 MCP 서버**를 직접 개발했습니다.

*   **배경**: AI가 에디터의 상황을 직접 파악하고 조작하게 함으로써, UI 배치나 단순 수치 작업의 자동화를 시도했습니다.
*   **기능**: AI가 씬의 계층 구조를 읽어오거나, 명령어를 통해 컴포너트 수치를 실시간으로 고칠 수 있습니다. 에러 로그를 분석해 직접 문제 원인을 찾는 디버깅 환경도 갖추고 있습니다.

📁 [SimpleMCPServer.cs](Assets/Editor/SimpleMCP/SimpleMCPServer.cs)

---

## 2. 밸런스 분석기 (전투 수치 시뮬레이터)

![Balance Analyzer](docs/밸런스시뮬레이터.png)

기획한 전투 수치가 실제 게임에서 어떻게 작동할지 빌드 없이 미리 검증해 보는 전용 툴입니다.

*   수천 번의 전투 루프를 빠르게 연산해 적의 체력 증가 폭과 플레이어의 성장이 적절한지 분석합니다.
*   업그레이드 항목별 기댓값과 효율을 계산해 주므로, 정교한 밸런싱이 가능합니다.

📁 [BalanceSimulatorWindow.cs](Assets/Editor/BalanceSimulator/BalanceSimulatorWindow.cs)

---

## 3. UI 테마 시스템 및 현지화 파이프라인

상용 게임 수준의 일관성을 유지하고, 해외 출시를 대비한 다국어 작업 흐름을 구축했습니다.

*   **테마 매니저**: 색상, 폰트 등을 중앙에서 데이터로 관리합니다. 데이터 하나만 고치면 게임 전체 UI 스타일이 즉시 바뀝니다.
*   **현지화**: 유니티 `Localization` 패키지를 연동했습니다. 데이터 시트만 수정하면 추가 코드 없이 새로운 언어를 확장할 수 있습니다.

📁 [ThemeManager.cs](Assets/_Scripts/UI/ThemeSystem/ThemeManager.cs), [LocalizedTextUpdater.cs](Assets/_Scripts/UI/Common/LocalizedTextUpdater.cs)

---

## 4. 시스템 초기화 및 안정성 확보

1인 개발 시 발생하기 쉬운 런타임 초기화 꼬임 현상을 방지하기 위해 설계한 기초 장치들입니다.

*   **부트스트랩(Boot Scene)**: `CoreManager`를 통해 모든 시스템의 초기화 순서를 수동으로 엄격하게 통제합니다.
*   **리소스 관리**: 비동기 씬 로드와 수동 가비지 컬렉션(GC) 호출을 적절히 섞어, 씬 전환 시 성능 저하를 방지했습니다.

> 설계 다이어그램과 더 자세한 내용은 **[ARCHITECTURE.md](ARCHITECTURE.md)**에 정리되어 있습니다.

---

## 5. 이벤트 버스 아키텍처 (EventBus)

시스템끼리 서로를 직접 참조하지 않고 통신하게 하는 **발행/구독 모델**입니다.

```csharp
// 무기에서 이벤트를 쏘면
EventBus.Publish(new Weapon.Fired { WeaponID = "Laser_MK1" });

// 사운드 시스템이 받아서 소리를 냅니다 (서로가 누군지 몰라도 됨)
EventBus.Subscribe<Weapon.Fired>(PlayFireSound);
```

📁 [EventBus.cs](Assets/_Scripts/Common/Core/EventBus.cs)

---

## 6. 데이터 기반 투사체 로직

투사체의 이동이나 물리 규칙을 코드가 아닌 **JSON 데이터**만으로 바꿀 수 있는 전략 패턴 시스템입니다.
*   유도탄이나 궤도 폭격 등 새로운 공격 방식을 추가할 때 코드 수정 없이 데이터 추가만으로 대응이 가능합니다.

📁 [ProjectileController.cs](Assets/_Scripts/GamePlay/Entities/ProjectileController.cs)

---

## 7. 행동 조립 기반 적 AI (Composition)

거대하고 복잡한 적 AI 대신, **작은 행동 블록**들을 레고처럼 조립해서 만드는 방식을 썼습니다.
*   추적, 회전, 대기 등 기본적인 블록 몇 개만 조합해도 수십 종의 서로 다른 적 패턴을 만들 수 있습니다.

📁 [EnemyController.cs](Assets/_Scripts/GamePlay/Entities/EnemyController.cs)

---

## 8. 통합 데이터 캐싱 레이어

모든 기획 데이터(CSV/JSON)를 런타임에 비동기로 불러와 관리하는 전용 통로입니다. 제네릭을 활용해 중복 코드를 없애고 로딩 효율을 높였습니다.

📁 [DataManager.cs](Assets/_Scripts/Common/Managers/DataManager.cs)

---

## 9. 퀘스트 엔진 및 상태 제어

배달, 수리, 호위, 점령 같은 복잡한 미션 흐름을 관리하기 위한 상태 머신입니다. 공간 트리거와 연동해 자연스러운 시나리오 진행을 돕습니다.

📁 [QuestController.cs](Assets/_Scripts/GamePlay/Managers/QuestController.cs)

---

## 10. 스킬 트리 자동 배치 알고리즘 (DFS)

복잡한 스킬 상성 데이터를 읽어 UI에 알아서 버튼과 선을 그려주는 기능입니다. **깊이 우선 탐색(DFS)** 방식을 활용해 노드가 많아져도 레이아웃이 깨지지 않게 자동화했습니다.

📁 [SkillTreeManager.cs](Assets/_Scripts/Common/Managers/SkillTreeManager.cs)
