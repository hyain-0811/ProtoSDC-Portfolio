# 시스템 설계 상세 (Architecture Deep Dive)

이 문서는 프로젝트의 핵심 아키텍처 설계와 각 시스템 간의 상호작용 구조를 상세히 기술합니다.

---

## 1. 전역 생명주기 제어 (System Lifecycle)

유니티 엔진의 불확정적인 실행 순서를 제어하고, 초기화 레이스 컨디션을 원천 차단하기 위해 **중앙 집중형 부트스트래핑(Bootstrapping)** 구조를 채택했습니다.

```mermaid
graph TD
    A["Boot Scene (Entry Point)"] --> B["CoreManager.Awake()"]
    B --> C["Initialization Task List"]
    C --> D["DataManager (CSV/JSON Load)"]
    D --> E["SaveDataManager (Local Data)"]
    E --> F["SceneTransitionManager (Title Scene)"]
    F --> G["Game Ready"]
```

- **진입점(Boot Scene)**: 게임 실행 시 가장 먼저 `Boot` 씬을 거치며 전역 관리자인 `CoreManager`를 생성함.
- **수동 초기화**: `CoreManager`는 미리 약속된 순서에 따라 하위 매니저들을 깨우며, 의존성이 복잡한 매니저 간의 초기화 순서를 엄격히 제어함.
- **예외 처리**: `Debug.Assert`를 통한 의존성 강제 및 런타임 지연 초기화 금지 정책 적용.

📁 [CoreManager.cs](Assets/_Scripts/Common/Managers/CoreManager.cs) / [SaveDataManager.cs](Assets/_Scripts/Common/Managers/SaveDataManager.cs) / [SceneTransitionManager.cs](Assets/_Scripts/Common/Managers/SceneTransitionManager.cs)

---

## 2. 비결합형 이벤트 아키텍처 (Pub/Sub Flow)

시스템 간 직접 참조(Direct Reference)를 차단하여 결합도를 낮추고, 확장성을 극대화한 통신 구조입니다.

```mermaid
sequenceDiagram
    participant P as Player/Entity
    participant E as EventBus (Generic)
    participant U as UI System
    participant S as Sound System
    participant A as Achievement System

    P->>E: Publish<Player.LevelUp>(data)
    Note over E: Invoke Matching Actions
    E-->>U: OnLevelUp(UI Update)
    E-->>S: PlayLevelUpSound()
    E-->>A: CheckAchievementCondition()
```

- **안정성**: 씬 전환 시 `EventBus`의 구독 리스트를 자동 정리하여 메모리 누수를 방지함.
- **유연성**: 발행자는 구독자가 누구인지 몰라도 되며, 새로운 시스템 추가 시 기존 로직 수정 없이 이벤트만 구독하면 즉각 반응함.

📁 [EventBus.cs](Assets/_Scripts/Common/Core/EventBus.cs) / [GameEvents.cs](Assets/_Scripts/Common/Core/GameEvents.cs)

---

## 3. 에셋 관리 및 데이터 파이프라인

기획 수치가 실제 게임 개체로 변환되는 과정의 무결성과 성능을 관리합니다.

- **Addressables 연동**: 시퀀셜 로딩 화면과 연동되어 리소스 점유율을 관리하고 성능을 유지함.
- **제네릭 데이터 캐시**: 동일 데이터의 중복 로드를 방지하기 위해 타입별 캐시 레이어를 운영함.
- **데이터 무결성**: 엄격한 DTO 정의를 통해 외부 파일(JSON/CSV) 데이터 오염 시 즉각적인 오류 보고를 수행함.

📁 [DataManager.cs](Assets/_Scripts/Common/Managers/DataManager.cs)

---

## 4. 컴포지션 기반 개체 제어 아키텍처

거대 상속 구조를 지양하고, 독립적인 행동 모듈(Behavior)을 조립하여 콘텐츠를 확장하는 구조입니다.

- **AI 프레임워크**: `EnemyController`는 `BehaviorBase`를 상속받은 이동/공격 모듈들을 부착하여 기믹을 완성함.
- **투사체 엔진**: 이동 로직과 충돌 로직을 분리(`ProjectileBehaviorFactory`)하여 다양한 무기 효과를 즉각 조합함.
- **상태 기반 퀘스트**: 호위/수리 등 단계적 퀘스트를 꼬임 없이 관리하며 전역 이벤트와 연동됨.

📁 [EnemyController.cs](Assets/_Scripts/GamePlay/Entities/EnemyController.cs) / [ProjectileController.cs](Assets/_Scripts/GamePlay/Entities/ProjectileController.cs) / [QuestController.cs](Assets/_Scripts/GamePlay/Managers/QuestController.cs)

---

## 🛠️ 알려진 설계적 제약 및 개선 방향 (Known Issues)

*   **Localization 통합**: `QuestController.cs` 등의 하드코딩된 문자열을 Unity Localization Table로 이관하여 글로벌 대응력 확보 예정.
*   **성능 최적화**: 고빈도 생성되는 투사체의 JSON 파싱 비용을 줄이기 위해, 오브젝트 풀링 시점에 파라미터를 프리캐싱하는 데이터 캐시 구조 도입 준비 중.
