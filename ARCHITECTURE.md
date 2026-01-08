# System Architecture Deep Dive

이 문서는 'Space Debris Collectors'의 안정적이고 확장 가능한 실행을 보장하는 **핵심 기반 시스템(Core Foundation)**에 대한 기술 명세서입니다.

---

## 1. Game Lifecycle & Bootstrapping

Unity의 `Awake`/`Start` 실행 순서 불확실성(Race Condition)을 원천 차단하기 위해 **엄격한 초기화 시퀀스**를 설계했습니다.

### 초기화 프로세스
1.  **Entry Point**: `Boot` 씬 진입 시 전역 싱글톤인 `CoreManager`가 생성됩니다.
2.  **Explicit Initialization**: `CoreManager`는 사전에 정의된 우선순위에 따라 하위 시스템들을 순차적으로 초기화합니다.
    *   **Phase 1**: 핵심 데이터 및 환경 설정 (`DataManager`, `SettingsManager`, `SaveDataManager`)
    *   **Phase 2**: 베이스 시스템 (`SceneTransitionManager`, `SoundManager`, `InputManager`)
    *   **Phase 3**: UI 및 게임 로직 매니저 (`UIManager`, `QuestController`, `ScenarioManager`)
3.  **Completion**: 모든 초기화가 완료된 후 `SceneTransitionManager`를 호출하여 타이틀 씬(TitleScene)으로 안전하게 전환합니다.

### 설계 원칙
*   **Single Entry Point**: 모든 시스템은 한 곳에서 통제된 순서로 시작됩니다.
*   **Dependency Resolution**: 매니저 간의 데이터 의존성을 초기화 순서를 통해 명시적으로 해결했습니다.

---

## 2. Memory & Asset Management Strategy

**Addressables** 기반의 비동기 리소스 관리와 수명 주기 관리 전략을 채택했습니다.

### 에셋 로딩 파이프라인
*   **Data Driven**: CSV 파일을 파싱하여 DTO 객체로 변환하고, 해당 데이터 내의 주소(Address)를 참조하여 실제 에셋 번들을 로드합니다.
*   **Generic Caching**: `Dictionary<Type, IDictionary>` 구조를 사용하여 수십 종의 게임 데이터를 타입 세이프하게 단일 파이프라인에서 캐싱 및 관리합니다.
*   **On-Demand Loading**: 모든 무거운 에셋(프리팹, 오디오 등)은 `AssetReference`를 통해 필요한 시점에 비동기로 로드되며, 참조 카운팅(Reference Counting)에 의해 사용되지 않을 때 자동으로 메모리에서 해제됩니다.

---

## 3. Async Scene Transition & GC 정책

끊김 없는 사용자 경험과 메모리 안정성을 위해 **상태 기반 비동기 씬 전환 시스템**을 구축했습니다.

### 전환 시퀀스 로직
1.  **Preparation**: 페이드 아웃(Fade Out) 후 `EventBus.Clear()`를 호출하여 이벤트 리스너의 좀비 참조(Dangling References)를 제거합니다.
2.  **Resource Release**: 사용이 완료된 에셋들을 `Addressables.Release`하고, 화면이 검은 시점에 `System.GC.Collect()`를 강제 호출하여 프레임 드랍을 사용자에게서 숨깁니다.
3.  **Async Load**: `LoadSceneAsync(AllowActivation=false)`를 통해 백그라운드에서 다음 씬을 로드합니다.
4.  **Init & Activation**: 다음 씬의 `ISceneInitializer` 구현체가 초기화 완료 상태를 보고하면 씬을 활성화하고 페이드 인(Fade In)을 수행합니다.

---

## 4. Centralized Theme & Localization Pipeline

상용 수준의 일관성과 글로벌 대응을 위한 데이터-UI 바인딩 구조를 설계했습니다.

### UI 디자인 시스템
*   **Theme Manager**: Color, Font, Sprite 등 인터페이스의 핵심 토큰들을 `ScriptableObject` 데이터로 관리합니다.
*   **Runtime Binding**: `UIThemeBinder`가 부착된 모든 UI 컴포넌트는 매니저의 테마 변경 이벤트를 구독하여 실시간으로 룩앤필(Look & Feel)을 갱신합니다.

### 다국어 대응
*   **Key-Based Access**: 모든 텍스트는 유니티 `Localization` 패키지를 통해 고유 키로 매핑됩니다.
*   **Sheet Sync**: 소스 데이터 시트(CSV) 수정만으로 로직 변경 없이 수천 개의 텍스트 필드를 일괄 관리할 수 있는 파이프라인을 구축했습니다.

---

## 5. Algorithmic Skill Tree (DFS Layout)

복잡한 계층 구조를 가진 스킬 트리를 유연하게 관리하기 위해 **깊이 우선 탐색(DFS)** 기반의 동적 레이아웃 알고리즘을 사용합니다.

### 레이아웃 알고리즘 흐름
1.  **Data Traversal**: 루트 노드부터 재귀적으로 자식 노드들을 순회합니다.
2.  **Position Calculation**:
    *   **X-Pos**: 노드의 깊이(Depth)에 기반하여 가로 위치를 결정합니다.
    *   **Y-Pos**: 자식 노드가 없는 최하단 노드부터 수직 간격을 누적하며 상향식으로 좌표를 고정합니다.
3.  **UI Construction**: 계산된 좌표를 기반으로 노드 버튼과 연결선(Line Renderer 기반)을 런타임에 동적으로 생성합니다.

---

## 6. Spatial Quest Engine (State Machine)

상태 머신과 공간 트리거를 결합한 객체지향적 퀘스트 엔진입니다.

### 퀘스트 실행 구조
*   **State Management**: `Inactive -> Active -> Processing -> Completed/Failed` 순으로 상태가 전환됩니다.
*   **Condition Check**: 공간 트리거(Zone), 아이템 획득, 적 처치 등 복합 조건을 비동기로 체크합니다.
*   **Event Integration**: 퀘스트 진행 상황은 `EventBus`를 통해 UI와 사운드 시스템에 즉각 전파되어 시각/청각적 피드백을 동기화합니다.
