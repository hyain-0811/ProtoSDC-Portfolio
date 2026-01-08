# Space Debris Collectors: Core Modules

본 저장소는 1인 개발 프로젝트 'Space Debris Collectors'의 핵심 시스템 모듈을 포함하고 있습니다.
**AI 연동**, **데이터 기반 설계**, **확장 가능한 아키텍처**, **에디터 생산성 도구**에 초점을 맞춘 코드베이스입니다.

> 🚀 **개발 기간:** 2.5개월 (2024.10 ~ 2025.01) | 1인 개발
> 📦 본 저장소는 전체 프로젝트(170여개의 스크립트)의 **일부**입니다.

---

## 📂 Repository Structure

```
Assets/
├── Editor/
│   ├── SimpleMCP/            # AI Agent 연동 서버
│   ├── BalanceSimulator/     # 밸런스 시뮬레이션 에디터 툴
│   └── ThemeSystem/          # UI 테마 에디터 확장
├── _Scripts/
│   ├── Common/
│   │   ├── Core/             # EventBus, Singleton 등 핵심 유틸리티
│   │   └── Managers/         # DataManager, SoundManager, InputManager
│   ├── GamePlay/
│   │   └── Entities/         # EnemyController, ProjectileController
│   └── UI/
│       └── ThemeSystem/      # 런타임 테마 시스템
└── _Project/GameData/        # CSV/JSON 데이터 파일
```

---

## 1. SimpleMCP: AI-Native Engine Integration

유니티 에디터와 외부 LLM(Python)을 연결하는 **HTTP 기반 MCP(Model Context Protocol) 서버**를 직접 구현했습니다.

### 주요 기능
* **계층 구조 조회:** AI가 씬의 GameObject 트리를 읽고 분석
* **컴포넌트 조작:** 외부 명령으로 Transform, Material, Component 등 실시간 수정
* **콘솔 로그 분석:** 에러 로그를 AI에게 전달하여 자율 디버깅 가능

### 설계 배경
1. **토큰 효율화:** LLM 기반 개발 도구 사용 시 에디터 상태를 직접 전달하여 불필요한 컨텍스트 설명을 줄이고 토큰 사용량을 최소화
2. **UI 배치 자동화:** AI가 씬의 UI 요소를 직접 조회하고 배치를 조정할 수 있도록 하여 반복적인 레이아웃 작업을 자동화

📁 **관련 파일:** [`SimpleMCPServer.cs`](Assets/Editor/SimpleMCP/SimpleMCPServer.cs)

---

## 2. Balance Analyzer (Digital Twin Engine)

![Balance Analyzer](docs/밸런스시뮬레이터.png)

게임 내 수치와 로직을 시뮬레이션하여 데이터 정합성을 검증하고 밸런싱을 수행하는 에디터 도구입니다.

### 주요 기능
* **실시간 시뮬레이션:** 수천 번의 게임 루프를 초 단위로 연산하여 Enemy HP, DPS, Horde Density 등의 추이를 그래프로 시각화
* **효율성 분석:** 업그레이드 항목별 기댓값 대비 효율(%)을 계산하여 우선순위 자동 산출

📁 **관련 파일:** [`BalanceSimulatorWindow.cs`](Assets/Editor/BalanceSimulator/BalanceSimulatorWindow.cs)

---

## 3. Engineering Standard & Production Completeness

상용 게임 수준의 안정성과 확장성을 확보하기 위해 구축된 기반 시스템입니다. 시스템 간의 레이스 컨디션을 방지하고, 글로벌 런칭을 고려한 파이프라인을 포함합니다.

### 주요 시스템
* **Core Foundation:** 중앙 부트스트랩(`CoreManager`), 비동기 씬 트랜지션, 리소스 수명 주기 관리
* **Global Localization:** `Unity Localization`을 기반으로 한 키(Key) 방식 다국어 관리 및 데이터 시트 연동
* **In-Game Systems:** 공간 트리거 퀘스트 엔진, 알고리즘 기반 스킬 트리(`DFS`), 슬롯 기반 JSON 저장 시스템

> 📖 상세한 설계 다이어그램과 깊이 있는 기술 분석은 **[ARCHITECTURE.md](ARCHITECTURE.md)**에서 확인하실 수 있습니다.

---

## 4. Event-Driven Architecture

시스템 간 결합도를 0으로 만드는 **발행/구독(Pub/Sub) 이벤트 시스템**입니다.

```csharp
// 이벤트 발행 (무기 시스템)
EventBus.Publish(new Weapon.Fired { WeaponID = "Laser_MK1" });

// 이벤트 구독 (사운드 시스템 - 무기를 직접 참조하지 않음)
EventBus.Subscribe<Weapon.Fired>(PlayFireSound);
```

### 설계 이점
* **완전한 디커플링:** UI는 Player를 몰라도 되고, Sound는 Weapon을 몰라도 동작
* **타입 안전:** 제네릭 기반으로 컴파일 타임에 이벤트 타입 검증

📁 **관련 파일:** [`EventBus.cs`](Assets/_Scripts/Common/Core/EventBus.cs), [`GameEvents.cs`](Assets/_Scripts/Common/Core/GameEvents.cs)

---

## 5. Data-Driven Projectile System

투사체의 물리 동작을 **코드 수정 없이 JSON 데이터만으로 정의**하는 전략 패턴 시스템입니다.

### 설계 이점
* **기획자 친화적:** 유도탄 → 곡사포 전환이 JSON 수정 1줄로 완료
* **런타임 전략 주입:** `ProjectileBehaviorFactory`가 데이터를 해석하여 행동 전략을 동적 할당

📁 **관련 파일:** [`ProjectileController.cs`](Assets/_Scripts/GamePlay/Entities/ProjectileController.cs), [`ProjectileBehaviorFactory.cs`](Assets/_Scripts/GamePlay/Entities/ProjectileBehaviors/ProjectileBehaviorFactory.cs)

---

## 6. UI Theme Manager

| | | |
|:---:|:---:|:---:|
| ![Theme 1](docs/theme1.png) | ![Theme 2](docs/theme2.png) | ![Theme 3](docs/theme3.png) |
| ![Theme 4](docs/theme4.png) | ![Theme 5](docs/theme5.png) | |

ScriptableObject 기반으로 UI 룩앤필을 중앙에서 제어하는 시스템입니다.

### 주요 기능
* **중앙 집중식 테마 데이터:** Color, Sprite, Font, Animation을 관리하며 런타임에 일괄 변경을 지원합니다.
* **상태 기반 애니메이션:** Hover, Click, Disabled 등 상태별 전환을 데이터 기반으로 매핑하여 수준 높은 UX를 제공합니다.

📁 **관련 파일:** [`ThemeManager.cs`](Assets/_Scripts/UI/ThemeSystem/ThemeManager.cs), [`UIThemeBinder.cs`](Assets/_Scripts/UI/ThemeSystem/UIThemeBinder.cs)

---

## 7. Composition-Based Enemy AI

상속 대신 **행동(Behavior) 조립 방식**으로 적 AI를 구성합니다.

### 설계 이점
* **조합의 폭발:** 5개 Behavior로 수십 종의 적 패턴 생성 가능
* **런타임 변경:** 보스전 중 Behavior 교체로 페이즈 전환 구현

📁 **관련 파일:** [`EnemyController.cs`](Assets/_Scripts/GamePlay/Entities/EnemyController.cs)

---

## 8. Centralized Data Pipeline

모든 게임 데이터를 **외부 파일(CSV/JSON)로 관리**하는 중앙 데이터 시스템입니다.

### 주요 기능
* **비동기 로딩:** Addressables + async/await로 초기 로딩 시간 최적화
* **제네릭 파이프라인:** 타입별 중복 코드 없이 다양한 데이터 타입 처리

📁 **관련 파일:** [`DataManager.cs`](Assets/_Scripts/Common/Managers/DataManager.cs)

---

## 9. Spatial Quest Engine

상태 머신과 공간 트리거를 결합하여 배달, 수리, 호위, 점령 4종의 퀘스트를 구현했습니다. 데이터 시트만으로 새로운 퀘스트 시퀀스를 구성할 수 있는 유연한 구조를 가지고 있습니다.

📁 **관련 파일:** [`QuestController.cs`](Assets/_Scripts/GamePlay/Managers/QuestController.cs)

---

## 10. Algorithmic Skill Tree (DFS Layout)

재귀적 **DFS(깊이 우선 탐색)** 알고리즘을 활용한 동적 스킬 트리 레이아웃 시스템입니다. 노드 간의 관계 데이터만으로 UI와 연결선을 자동으로 생성합니다.

📁 **관련 파일:** [`SkillTreeManager.cs`](Assets/_Scripts/Common/Managers/SkillTreeManager.cs)
