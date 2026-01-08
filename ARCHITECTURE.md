# System Architecture Deep Dive

이 문서는 'Space Debris Collectors'의 안정적이고 확장 가능한 실행을 보장하는 **핵심 기반 시스템(Core Foundation)**에 대한 기술 명세서입니다.

---

## 1. Game Lifecycle & Bootstrapping

Unity의 `Awake`/`Start` 실행 순서 불확실성(Race Condition)을 원천 차단하기 위해 **엄격한 초기화 시퀀스**를 설계했습니다.

### 🔄 Initialization Flow

```mermaid
sequenceDiagram
    participant BootScene
    participant CoreManager
    participant SubManagers
    participant TitleScene

    Note over BootScene: Game Start
    BootScene->>CoreManager: Awake() (Singleton Init)
    activate CoreManager
    CoreManager->>CoreManager: Initialize()

    rect rgb(30, 30, 40)
        Note right of CoreManager: System Initialization Phase
        CoreManager->>SubManagers: 1. SceneTransitionManager Init
        CoreManager->>SubManagers: 2. SaveDataManager Init
        CoreManager->>SubManagers: 3. SettingsManager Init
        CoreManager->>SubManagers: 4. DataManager Init (Addressables)
        CoreManager->>SubManagers: 5. Sound/Input/UI Managers Init
    end

    CoreManager-->>BootScene: IsInitialized = true
    deactivate CoreManager

    BootScene->>SceneTransitionManager: LoadScene("TitleScene")
    SceneTransitionManager->>TitleScene: Async Load & Enter
```

### Key Design Principles
*   **Single Entry Point:** 모든 시스템은 `Boot` 씬에서 `CoreManager`를 통해 단 한 번 초기화됩니다.
*   **Dependency Resolution:** 매니저 간 의존성(예: `SoundManager`가 `SettingsManager`의 볼륨 데이터를 필요로 함)을 초기화 순서로 명시적 해결했습니다.
*   **Fail-Safe:** 각 단계별 null 체크 및 로그를 통해 초기화 실패 지점을 즉시 파악합니다.

---

## 2. Memory & Asset Management Strategy

모바일 환경을 고려하여 **Addressables** 기반의 비동기 리소스 관리와 공격적인 메모리 해제 전략을 채택했습니다.

### 📦 Asset Loading Pipeline

```mermaid
flowchart LR
    CSV[CSV Data] -->|Parse| DTO[Data Transfer Object]
    DTO -->|Addressable Load| Asset[Asset Bundle]
    Asset -->|Cache| Dictionary[Generic Data Cache]

    subgraph DataManager[DataManager Cache Layer]
        Dictionary
        PrefabCache[Prefab Cache]
        AudioCache[Audio Cache]
    end

    Dictionary -->|Get| InGame[Game Systems]
```

*   **Generic Caching:** `Dictionary<Type, IDictionary>` 구조를 사용하여 수십 종의 게임 데이터(Data)를 단일 파이프라인으로 관리합니다.
*   **Addressables Integration:** 모든 무거운 에셋(프리팹, 오디오)은 `AssetReference`를 통해 **On-Demand**로 로드되며, 사용하지 않을 때 참조 카운팅에 의해 관리됩니다.

---

## 3. Async Scene Transition & GC

끊김 없는 경험과 메모리 안정성을 위해 **비동기 씬 전환 시스템**을 구축했습니다.

### 🎬 Scene Flow

```mermaid
stateDiagram-v2
    [*] --> FadeOut

    state "Transition Routine" as TR {
        FadeOut --> ClearEvents: EventBus.Clear()
        ClearEvents --> Unload: Unload Resources
        Unload --> SceneLoad: LoadSceneAsync (AllowActivation=false)
        SceneLoad --> ForceGC: System.GC.Collect()
        ForceGC --> WaitForInit

        state WaitForInit {
            [*] --> CheckSceneInit
            CheckSceneInit -->|Not Ready| LoadingUI
            LoadingUI --> CheckSceneInit
            CheckSceneInit -->|Ready| ActivateScene
        }
    }

    ActivateScene --> FadeIn
    FadeIn --> [*]
```

*   **Event Cleanup:** 씬 전환 시 `EventBus.Clear()`를 호출하여 **좀비 이벤트 리스너(Dangling References)**로 인한 메모리 누수를 방지합니다.
*   **Aggressive GC:** 전환 시점(화면이 검을 때)에 강제 GC를 수행하여 프레임 드랍을 사용자에게서 숨깁니다.
*   **Initializer Pattern:** 각 씬은 `ISceneInitializer`를 구현하여, 로직이 완전히 준비될 때까지 로딩 화면을 유지합니다.

---

## 4. Centralized Theme & Localization Pipeline

상용 수준의 일관성과 글로벌 대응을 위한 데이터-UI 바인딩 구조입니다.

```mermaid
graph TD
    Data[CSV / ScriptableObject] --> Manager[Theme / Localization Manager]
    Manager -->|Event / Binding| Binder[UI Components]

    subgraph Designers[Design System]
        ColorTable[Color Palette]
        FontTable[Dynamic Fonts]
        LocalizationTable[Language Tables]
    end

    Designers --> Data
```

*   **Runtime Theming:** `UIThemeBinder`를 통해 런타임에 즉시 전체 UI의 색상, 폰트, 애니메이션 스타일을 변경할 수 있습니다.
*   **Key-Based Localization:** 모든 텍스트는 하드코딩되지 않으며, `Unity Localization`을 통해 데이터 레이어에서 관리됩니다.

---

## 5. Algorithmic Skill Tree (DFS Layout)
(기존 내용...)

스킬 트리의 계층 구조를 자동으로 배치하기 위한 **깊이 우선 탐색(DFS)** 알고리즘을 사용합니다.

```mermaid
graph TD
    A[Start Layout] --> B[Visit Node]
    B --> C{Has Children?}
    C -->|Yes| D[Recursive Call for Children]
    D --> E[Increment Depth / X-Pos]
    C -->|No| F[Set Final Y-Pos]
    F --> G[Move to Next Sibling]
```

*   **관심사 분리:** 데이터 구조(Node)와 시각적 배치(Layout)를 분리하여 데이터가 변경되어도 레이아웃이 깨지지 않도록 설계했습니다.

---

## 5. Spatial Quest Engine (State Machine)

공간 기반의 퀘스트 데이터를 처리하기 위한 상태 머신 구조입니다.

```mermaid
stateDiagram-v2
    [*] --> Inactive
    Inactive --> Active: EventBus.StartQuest
    Active --> Processing: Enter Zone / Pickup
    Processing --> Active: Move to Next Target
    Processing --> Completed: All Conditions Met
    Processing --> Failed: Time Limit / Health 0
    Completed --> [*]
    Failed --> [*]
```

*   **Event Integration:** 퀘스트 시작,진행, 완료 시 `EventBus`를 통해 UI와 사운드 시스템에 상태를 전파합니다.

