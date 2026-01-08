# Unity Engineering Portfolio

유니티 기반 쿼터뷰 뱀서라이크 프로젝트의 핵심 엔지니어링 설계와 생산성 도구 모음입니다.

- **개발 기간**: 2024.10 ~ 2025.01 (2.5개월 / 1인 개발)
- **프로젝트 규모**: 전체 170여 개 스크립트 중 핵심 15종 선별 수록
- **구현 항목**: AI 워크플로우 연동, 전투 데이터 시뮬레이션, 디자인 토큰 시스템

---

## 📂 저장소 구조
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
- **유형**: HTTP 기반 MCP 서버 (Python-C# Bridge)
- **목적**: UI 배치 및 수치 조정 등 반복 작업의 AI 연동
- **기능**: 씬 하이러키 분석, 컴포넌트 프로퍼티 수정, 에러 로그 기반 디버깅 보조
- **명세**: JSON 통신 및 에디터 타임 비동기 서버

📁 [SimpleMCPServer.cs](Assets/Editor/SimpleMCP/SimpleMCPServer.cs)

---

## 2. 밸런스 분석기
![Balance Analyzer](docs/balance_analyzer.png)
- **특징**: 전투 루프 정적 연산, DPS 추이 및 HP 성장 곡선 데이터 산출
- **기능**: 업그레이드 항목별 수치 기반 데이터 밸런스 검증
- **명세**: EditorWindow 확장 및 수치 연산 엔진

📁 [BalanceSimulatorWindow.cs](Assets/Editor/BalanceSimulator/BalanceSimulatorWindow.cs)

---

## 3. 통합 테마 시스템 및 디자인 토큰
- **Design Tokens**: 색상, 폰트, 스프라이트를 데이터화하여 중앙 관리
- **Scalability**: 데이터 시트 수정을 통한 UI 외형 변경 구조
- **Localization**: 유니티 Localization 패키지와 연동된 텍스트 및 폰트 제어

| | | |
|:---:|:---:|:---:|
| ![테마 1](docs/theme1.png) | ![테마 2](docs/theme2.png) | ![테마 3](docs/theme3.png) |
| ![테마 4](docs/theme4.png) | ![테마 5](docs/theme5.png) | |

📁 [ThemeManager.cs](Assets/_Scripts/UI/ThemeSystem/ThemeManager.cs), [UIThemeBinder.cs](Assets/_Scripts/UI/ThemeSystem/UIThemeBinder.cs)

---

## 4. 초기화 표준 및 라이프사이클
- **중앙 부트스트랩**: `CoreManager`를 통한 시스템 초기화 및 전역 상태 관리
- **데이터 파이프라인**: 비동기 로딩 및 DTO 기반 데이터 처리
- **참조 관리**: `Addressables` 연동 및 씬 전환 시 에셋 해제 제어

📁 [CoreManager.cs](Assets/_Scripts/Common/Managers/CoreManager.cs), [DataManager.cs](Assets/_Scripts/Common/Managers/DataManager.cs), [SaveDataManager.cs](Assets/_Scripts/Common/Managers/SaveDataManager.cs), [SceneTransitionManager.cs](Assets/_Scripts/Common/Managers/SceneTransitionManager.cs)

---

## 5. 비결합형 이벤트 아키텍처
- **구조**: 인터페이스 및 구조체 기반의 데이터 전파 (EventBus)
- **특징**: 시스템 간 직접 참조를 제거한 상호작용 구현

📁 [EventBus.cs](Assets/_Scripts/Common/Core/EventBus.cs), [GameEvents.cs](Assets/_Scripts/Common/Core/GameEvents.cs)

---

## 6. 데이터 기반 투사체 엔진
- **Projectile Behaviors**: 이동 및 충돌 로직을 분리하여 JSON 데이터 기반으로 무기 기능 정의
- **구현**: 런타임에 행동 모듈을 부착하는 팩토리 패턴 사용

📁 [ProjectileController.cs](Assets/_Scripts/GamePlay/Entities/ProjectileController.cs), [ProjectileBehaviorFactory.cs](Assets/_Scripts/GamePlay/Entities/ProjectileBehaviors/ProjectileBehaviorFactory.cs)

---

## 7. 행동 조립 기반 적 AI
- **Behavior Assembly**: 이동, 공격 등 행동 노드를 데이터에 따라 개체에 할당
- **구현**: 기존 코드 수정 없이 행동 데이터 조합으로 유닛 생성

📁 [EnemyController.cs](Assets/_Scripts/GamePlay/Entities/EnemyController.cs)

---

## 8. 퀘스트 엔진 및 상태 제어
- **상태 동기**: 퀘스트 상태 EventBus 전파 및 외부 시스템 연동
- **핵심 로직**: 이벤트 수집 기반 조건 달성 및 보상 처리 자동화

📁 [QuestController.cs](Assets/_Scripts/GamePlay/Managers/QuestController.cs), [AchievementManager.cs](Assets/_Scripts/Common/Managers/AchievementManager.cs)
