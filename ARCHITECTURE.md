# 시스템 아키텍처 명세 (Architecture Specification)

본 문서는 프로젝트의 핵심 아키텍처 설계와 각 시스템 간의 상호작용 구조를 상세히 기술합니다.

---

## 1. 전역 생명주기 제어 (System Lifecycle)

유니티 엔진의 불확정적인 실행 순서를 제어하고, 초기화 레이스 컨디션을 원천 차단하기 위해 **중앙 집중형 부트스트래핑(Bootstrapping)** 구조를 채택했습니다.

*   **진입점(Entry Point)**: `Boot` 씬에서 `CoreManager`를 생성하며 모든 시스템을 수동으로 깨움.
*   **초기화 순서**:
    1.  `DataManager` (CSV/JSON 기반 기반 데이터 로드)
    2.  `SaveDataManager` (로컬 저장소 복구)
    3.  `SceneTransitionManager` (글로벌 씬 제어 준비)
    4.  `AchievementManager` (전역 업적 시스템 초기화)
*   **📁 노출 파일**: [CoreManager.cs](Assets/_Scripts/Common/Managers/CoreManager.cs), [SaveDataManager.cs](Assets/_Scripts/Common/Managers/SaveDataManager.cs), [SceneTransitionManager.cs](Assets/_Scripts/Common/Managers/SceneTransitionManager.cs)

---

## 2. 데이터 구동형 파이프라인 (Data-Driven Pipeline)

하드코딩을 배제하고 모든 게임 수치와 리소스를 외부 시트에서 관리하며, 비동기 로딩을 통해 런타임 성능을 확보합니다.

*   **통합 데이터 액세스**: `DataManager`를 통해 CSV/JSON 데이터를 통합적으로 읽고 캐싱하며, 제네릭 DTO를 활용해 타입 안전성을 확보함.
*   **에셋 관리**: `Addressables` 시스템과 연동하여 리소스 로드/해제를 관리함.
*   **📁 노출 파일**: [DataManager.cs](Assets/_Scripts/Common/Managers/DataManager.cs)

---

## 3. 비결합형 이벤트 아키텍처 (Pub/Sub)

시스템 간 직접 참조(Direct Reference)를 차단하여 결합도를 낮추고, 확장성을 극대화한 통신 구조입니다.

*   **전역 이벤트 버스**: `EventBus`를 통해 `Enemy.Death`, `Weapon.Fired` 등의 구조체 이벤트를 발행하고 구독함.
*   **안정성**: 씬 전환 시 구독 자동 해지 및 예외 처리 로직이 포함됨.
*   **📁 노출 파일**: [EventBus.cs](Assets/_Scripts/Common/Core/EventBus.cs), [GameEvents.cs](Assets/_Scripts/Common/Core/GameEvents.cs)

---

## 4. 컴포지션 기반 개체 제어 (Composition-based Core)

거대 상속 구조를 지양하고, 독립적인 행동 모듈(Behavior)을 조립하여 콘텐츠를 확장하는 구조입니다.

*   **AI 프레임워크**: `EnemyController`는 `BehaviorBase`를 상속받은 이동/공격 모듈들을 부착하여 기믹을 완성함.
*   **투사체 엔진**: 이동 로직과 충돌 로직을 분리(`ProjectileBehaviorFactory`)하여 다양한 무기 효과를 즉시 조합함.
*   **미션 엔진**: `QuestController`를 통해 단계별 상태 전이를 관리하며 전역 이벤트와 연동됨.
*   **📁 노출 파일**: [EnemyController.cs](Assets/_Scripts/GamePlay/Entities/EnemyController.cs), [ProjectileController.cs](Assets/_Scripts/GamePlay/Entities/ProjectileController.cs), [ProjectileBehaviorFactory.cs](Assets/_Scripts/GamePlay/Entities/ProjectileBehaviors/ProjectileBehaviorFactory.cs), [QuestController.cs](Assets/_Scripts/GamePlay/Managers/QuestController.cs)

---

## 5. 생산성 및 디자인 시스템 (Productivity Tools)

개발 공정을 자동화하고 데이터 수정을 시각적으로 검증하는 커스텀 에디터 도구입니다.

*   **도구화 역량**: `BalanceSimulatorWindow`를 통한 초당 연산 물리 시뮬레이션 및 데이터 시나리오 검증.
*   **디자인 통합**: `ThemeManager`를 통해 테마 전환과 현지화를 결합하여 UI 대량 수정 업무를 효율화함.
*   **📁 노출 파일**: [BalanceSimulatorWindow.cs](Assets/Editor/BalanceSimulator/BalanceSimulatorWindow.cs), [ThemeManager.cs](Assets/_Scripts/UI/ThemeSystem/ThemeManager.cs), [UIThemeBinder.cs](Assets/_Scripts/UI/ThemeSystem/UIThemeBinder.cs), [SimpleMCPServer.cs](Assets/Editor/SimpleMCP/SimpleMCPServer.cs)
