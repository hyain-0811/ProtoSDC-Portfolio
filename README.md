# Proto SDC - 기술 구현 포트폴리오 (Core Systems & Engineering)

본 저장소는 유니티 6 기반 쿼터뷰 뱀서라이크 프로젝트 'Proto SDC'의 핵심 엔지니어링 설계와 생산성 도구들을 정리한 공간입니다.

- **개발 기간**: 2024.10 ~ 2025.01 (2.5개월 / 1인 개발)
- **프로젝트 규모**: 약 170여 개의 스크립트 중 핵심 구조물 15종 선별 노출
- **핵심 역량**: AI 워크플로우 자동화, 데이터 시뮬레이션, 시스템 생산성 최적화

---

## 📂 저장소 구조 (Core Whitelist)
```
Assets/
├── Editor/
│   ├── SimpleMCP/            # AI(LLM) 에디터 연동 서버
│   ├── BalanceSimulator/     # 밸런스 시뮬레이션 및 분석 도구
├── _Scripts/
│   ├── Common/
│   │   ├── Core/             # EventBus, Singleton 등 기반 아키텍처
│   │   └── Managers/         # 데이터, 저장소, 씬 제어 핵심 관리자
│   ├── GamePlay/
│   │   └── Entities/         # AI 컴포지션 및 투사체 물리 설계
│   └── UI/
│       └── ThemeSystem/      # 디자인 토큰 기반 UI 자동화 시스템
```

---

## 1. SimpleMCP: 유니티-LLM 연동 서버
에디터와 외부 LLM(Cursor/Claude)을 연결하여 AI가 에디터 환경을 직접 분석하고 제어할 수 있도록 돕는 **HTTP 기반 MCP 서버** 구현물입니다.

- **디자인 의도**: UI 배치, 컴포넌트 수치 조정 등 단순 반복 작업의 AI 자동화.
- **주요 기능**: 씬 하이러키 분석, 컴포넌트 프로퍼티 즉시 수정, 에러 로그 기반 자율 디버깅.
- **엔지니어링 가치**: 토큰 효율을 극대화한 JSON 통신 구조 및 에디터 타임 비동기 서버 안정성 확보.

📁 [SimpleMCPServer.cs](Assets/Editor/SimpleMCP/SimpleMCPServer.cs)

---

## 2. 밸런스 분석기 (Real-time Simulation)
![Balance Analyzer](docs/밸런스시뮬레이터.png)
상용 수준의 복잡한 수치 변화를 빌드 없이 에디터에서 즉시 검증하는 **전용 시뮬레이션 도구**입니다.

- **구현 특징**: 수만 건의 전투 루프를 1초 내에 정적 연산하여 DPS 추이 및 적 HP 성장 곡선을 시각화.
- **기획적 가치**: 업업그레이드 항목별 효율을 역산하여 밸런스 붕괴 지점을 선제적으로 파악.
- **기술적 가치**: EditorWindow 확장 및 물리/수치 연산 엔진 최적화.

📁 [BalanceSimulatorWindow.cs](Assets/Editor/BalanceSimulator/BalanceSimulatorWindow.cs)

---

## 3. 통합 테마 시스템 및 디자인 토큰
디자인 일관성 유지와 대규모 UI 변경 대응력을 극대화한 시스템입니다.

| | | |
|:---:|:---:|:---:|
| ![테마 1](docs/theme1.png) | ![테마 2](docs/theme2.png) | ![테마 3](docs/theme3.png) |
| ![테마 4](docs/theme4.png) | ![테마 5](docs/theme5.png) | |

- **Design Tokens**: 색상, 폰트, 스프라이트를 데이터화하여 중앙 관리. 런타임/에디터 타임 즉각 반영.
- **Scalability**: 새로운 테마 추가 시 코드 한 줄 없이 데이터 시트만으로 전체 UI 룩앤필 변경 가능.
- **Localization**: 유니티 Localization 패키지와 결합하여 언어 전환 시 최적화된 테마 폰트를 동시 적용.

📁 [ThemeManager.cs](Assets/_Scripts/UI/ThemeSystem/ThemeManager.cs), [UIThemeBinder.cs](Assets/_Scripts/UI/ThemeSystem/UIThemeBinder.cs)

---

## 4. 초기화 표준 및 시스템 라이프사이클 (Foundations)
유니티의 불확정적인 실행 순서를 제어하고 레이스 컨디션을 원천 차단하는 설계입니다.

- **중앙 부트스트랩**: `CoreManager`를 통한 시스템 초기화 및 전역 상태 관리 로직 구축.
- **데이터 파이프라인**: 비동기 로딩, 데이터 캐싱 및 타입 안정성(DTO) 확보.
- **안정적 메모리 제어**: `Addressables` 연동 및 씬 전환 시 참조 카운트 강제 관리.

📁 [CoreManager.cs](Assets/_Scripts/Common/Managers/CoreManager.cs), [DataManager.cs](Assets/_Scripts/Common/Managers/DataManager.cs), [SaveDataManager.cs](Assets/_Scripts/Common/Managers/SaveDataManager.cs), [SceneTransitionManager.cs](Assets/_Scripts/Common/Managers/SceneTransitionManager.cs)

---

## 5. 비결합형 이벤트 아키텍처 (EventBus)
시스템 간 직접 참조를 배제하고 독립성을 보장하는 **Pub/Sub 통신 모델**입니다.

- **Decoupling**: UI, 사운드, 업적 시스템이 서로를 몰라도 고유 이벤트 구조체만으로 상호작용.
- **Type Safety**: 구조체 기반 이벤트 정의를 통해 런타임 오류 방지 및 가독성 향상.

📁 [EventBus.cs](Assets/_Scripts/Common/Core/EventBus.cs), [GameEvents.cs](Assets/_Scripts/Common/Core/GameEvents.cs)

---

## 6. 데이터 기반 투사체 엔진 (Logic Composition)
투사체의 이동 방식과 물리 행동을 데이터만으로 정의하는 **전략 패턴 기반 설계**입니다.

- **Projectile Behaviors**: 이동/충돌/소멸 로직을 인터페이스로 분리하여 JSON 데이터 조합만으로 새로운 무기 기믹 생성.
- **Factory Pattern**: 런타임에 동적으로 행동 모듈을 부착하여 확장성 극대화.

📁 [ProjectileController.cs](Assets/_Scripts/GamePlay/Entities/ProjectileController.cs), [ProjectileBehaviorFactory.cs](Assets/_Scripts/GamePlay/Entities/ProjectileBehaviors/ProjectileBehaviorFactory.cs)

---

## 7. 행동 조립 기반 적 AI (Composition AI)
상속 대신 컴포지션을 활용하여 복잡한 적 패턴을 효율적으로 구축하는 시스템입니다.

- **Behavior Assembly**: 추적, 회피, 스킬 사용 등 독립적 행동 노드들을 데이터 시트에 따라 개체에 주입.
- **Maintainability**: 새로운 적 타입 추가 시 기존 코드 수정 없이 행동 조합만으로 대응.

📁 [EnemyController.cs](Assets/_Scripts/GamePlay/Entities/EnemyController.cs)

---

## 8. 퀘스트 엔진 및 상태 제어 시스템
복잡한 시퀀스를 꼬임 없이 관리하는 퀘스트/업적 통합 엔진입니다.

- **State Sync**: 퀘스트 진행 상태를 `EventBus`로 전파하여 UI와 사운드가 즉각 반응하는 설계.
- **Achievement Flow**: 시스템 전역 이벤트를 관찰하여 보상 및 업적 달성을 자동화 처리.

📁 [QuestController.cs](Assets/_Scripts/GamePlay/Managers/QuestController.cs), [AchievementManager.cs](Assets/_Scripts/Common/Managers/AchievementManager.cs)

---

## 🛠️ 기술적 부채 및 개선 로드맵 (Self-Reflection)
*   **Localization**: `QuestController` 내 일부 하드코딩된 한국어 문자열을 통합 Localization 테이블로 이관 예정.
*   **Performance**: 투사체 JSON 파싱 비용을 줄이기 위해 오브젝트 풀링 시점에 파라미터 캐싱 구조 도입 준비 중.
*   **Refactoring**: `EnemyController` 내 잔존하는 분기문을 완전한 상태 패턴(State Pattern) 클래스로 분리하여 가독성 강화 예정.

