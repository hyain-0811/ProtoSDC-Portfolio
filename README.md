# 핵심 시스템 및 도구 구현 요약 (Core Systems & Tooling)

본 저장소는 프로젝트의 설계 깊이와 개발 생산성 혁신 사례를 증명하기 위해 선별된 **15개의 핵심 시스템 소스 코드**를 포함하고 있습니다.

- **개발 기간**: 2024.10 ~ 2025.01 (2.5개월)
- **전략**: 선택적 노출을 통한 기술적 실체 증명 및 정직한 기술 부채 인지 (Tactical Transparency)

---

## 📂 저장소 구조 및 노출 파일

### 1. 생산성 혁신 도구 (High Productivity Tools)
*   **SimpleMCP (LLM 연동 서버)**: AI가 에디터를 직접 제어하는 미래형 워크플로우 구축.
    *   📁 [SimpleMCPServer.cs](Assets/Editor/SimpleMCP/SimpleMCPServer.cs)
*   **Balance Analyzer (시큐뮬레이터)**: 데이터 기반의 물리 시뮬레이션 및 밸런스 검증.
    *   📁 [BalanceSimulatorWindow.cs](Assets/Editor/BalanceSimulator/BalanceSimulatorWindow.cs)
*   **UI Theme System (디자인 토큰)**: 대규모 디자인 변경 및 현지화 자동화 시스템.
    *   📁 [ThemeManager.cs](Assets/_Scripts/UI/ThemeSystem/ThemeManager.cs) / [UIThemeBinder.cs](Assets/_Scripts/UI/ThemeSystem/UIThemeBinder.cs)

### 2. 엔지니어링 표준 (Engineering Foundation)
*   **시스템 초기화 및 제어**: 레이스 컨디션 없는 완벽한 부트스트래핑 설계.
    *   📁 [CoreManager.cs](Assets/_Scripts/Common/Managers/CoreManager.cs) / [SceneTransitionManager.cs](Assets/_Scripts/Common/Managers/SceneTransitionManager.cs) / [SaveDataManager.cs](Assets/_Scripts/Common/Managers/SaveDataManager.cs)
*   **데이터 파이프라인**: 비동기 로딩, 데이터 캐싱 및 타입 안정성(DTO) 확보.
    *   📁 [DataManager.cs](Assets/_Scripts/Common/Managers/DataManager.cs)
*   **이벤트 아키텍처**: 전역 Pub/Sub 기반의 비결합 통신 구조.
    *   📁 [EventBus.cs](Assets/_Scripts/Common/Core/EventBus.cs) / [GameEvents.cs](Assets/_Scripts/Common/Core/GameEvents.cs)

### 3. 게임플레이 엔진 (Gameplay Core)
*   **컴포지션 기반 AI & 물리**: 전략 패턴과 행동 조립을 통한 확장성 구현.
    *   📁 [EnemyController.cs](Assets/_Scripts/GamePlay/Entities/EnemyController.cs) / [ProjectileController.cs](Assets/_Scripts/GamePlay/Entities/ProjectileController.cs) / [ProjectileBehaviorFactory.cs](Assets/_Scripts/GamePlay/Entities/ProjectileBehaviors/ProjectileBehaviorFactory.cs)
*   **상태 기반 미션 엔진**: 복잡한 시퀀스를 꼬임 없이 관리하는 퀘스트/업적 시스템.
    *   📁 [QuestController.cs](Assets/_Scripts/GamePlay/Managers/QuestController.cs) / [AchievementManager.cs](Assets/_Scripts/Common/Managers/AchievementManager.cs)

---

## 🛠️ 기술적 부채 및 향후 개선 계획 (Technical Debt & Roadmap)

본 저장소의 코드는 실제 개발 과정에서의 고민과 한계를 정직하게 포함하고 있으며, 이를 인지하고 개선할 수 있는 능력을 강조합니다.

### 1. 현지화 파이프라인 통합 (Localization)
- **현상**: `QuestController.cs` 내 일부 진행 설명 텍스트가 한국어 하드코딩으로 남아 있음.
- **원인**: 초기 프로토타이핑 단계에서의 빠른 피드백 반영을 위해 도입됨.
- **개선**: 현재 구축된 Unity Localization 시스템의 `Table` 구조로 모든 문자열을 이관하고 키 기반 참조로 전환 예정.

### 2. 고빈도 연산 최적화 (Performance)
- **현상**: `ProjectileController.cs`에서 생성 시마다 JSON 파싱을 수행함.
- **원인**: 다양한 공격 타입을 유연하게 정의하기 위해 데이터 중심 설계를 우선 채택함.
- **개선**: `ProjectileBehaviorFactory`에서 초기화 시점에 파라미터를 미리 캐싱(Pre-parse)하거나, ScriptableObject 기반의 데이터 컨테이너로 전환하여 런타임 오버헤드 제거 예정.

### 3. 아키텍처 확장성 강화 (Decoupling)
- **현상**: `EnemyController.cs` 등 일부 거대 클래스 내부에 잔존하는 switch-case 분기.
- **원인**: 구현 속도 최적화를 위해 특정 구간에서 직관적인 제어문을 사용함.
- **개선**: Reflection 기반의 자동 등록 시스템이나 별도의 Factory 오브젝트로 로직을 완전히 분리하여 유지보수성 향상 예정.

---

> 상세 설계 철학 및 라이프사이클 다이어그램은 **[ARCHITECTURE.md](ARCHITECTURE.md)**에서 확인할 수 있습니다.
