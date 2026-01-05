# Space Debris Collectors: Core Modules

> 🚀 **개발 기간:** 2.5개월 (2024.10 ~ 2025.01) | 1인 개발
> 📦 본 저장소는 전체 프로젝트(177개 스크립트)의 **일부**입니다.

본 저장소는 1인 개발 프로젝트 'Space Debris Collectors'의 핵심 시스템 모듈을 포함하고 있습니다.
**AI 연동**, **데이터 기반 설계**, **확장 가능한 아키텍처**, **에디터 생산성 도구**에 초점을 맞춘 코드베이스입니다.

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


### 향후 개선 여지
* **스트리밍 응답:** 현재 동기식 요청/응답 → 비동기 스트리밍으로 전환
* **권한 관리:** 읽기/쓰기 권한 분리로 안전성 강화
* **캐싱 레이어:** 반복 조회 시 계층 구조 캐싱으로 성능 향상

📁 **관련 파일:** [`SimpleMCPServer.cs`](Assets/Editor/SimpleMCP/SimpleMCPServer.cs)


---

## 2. Balance Analyzer (Digital Twin Engine)

![Balance Analyzer](docs/밸런스시뮬레이터.png)

게임 내 수치와 로직을 시뮬레이션하여 데이터 정합성을 검증하고 밸런싱을 수행하는 에디터 도구입니다.

### 주요 기능
* **실시간 시뮬레이션:** 수천 번의 게임 루프를 초 단위로 연산하여 Enemy HP, DPS, Horde Density 등의 추이를 그래프로 시각화
* **라이브 데이터 편집:** 난이도, 경제 스탯, 드랍률 등을 실시간 수정 및 즉시 반영
* **효율성 분석:** 업그레이드 항목별 기댓값 대비 효율(%)을 계산하여 우선순위 자동 산출

📁 **관련 파일:** [`BalanceSimulatorWindow.cs`](Assets/Editor/BalanceSimulator/BalanceSimulatorWindow.cs)

---

## 3. Event-Driven Architecture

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
* **확장 용이:** 새 시스템 추가 시 기존 코드 수정 불필요

📁 **관련 파일:** [`EventBus.cs`](Assets/_Scripts/Common/Core/EventBus.cs), [`GameEvents.cs`](Assets/_Scripts/Common/Core/GameEvents.cs)

---

## 4. Data-Driven Projectile System

투사체의 물리 동작을 **코드 수정 없이 JSON 데이터만으로 정의**하는 전략 패턴 시스템입니다.

```json
// ProjectileParams.json
{
  "Homing": { "turnRate": 180, "detectRadius": 10.0 },
  "Mortar": { "arcHeight": 5.0, "gravity": 9.8 },
  "Orbit":  { "radius": 3.0, "angularSpeed": 120 }
}
```

### 설계 이점
* **기획자 친화적:** 유도탄 → 곡사포 전환이 JSON 수정 1줄로 완료
* **런타임 전략 주입:** `ProjectileBehaviorFactory`가 데이터를 해석하여 행동 전략을 동적 할당
* **무한 확장:** 새 투사체 타입 추가 시 코드 변경 최소화

📁 **관련 파일:** [`ProjectileController.cs`](Assets/_Scripts/GamePlay/Entities/ProjectileController.cs), [`ProjectileBehaviorFactory.cs`](Assets/_Scripts/GamePlay/Entities/ProjectileBehaviors/ProjectileBehaviorFactory.cs)

---

## 5. UI Theme Manager

| | | |
|:---:|:---:|:---:|
| ![Theme 1](docs/theme1.png) | ![Theme 2](docs/theme2.png) | ![Theme 3](docs/theme3.png) |
| ![Theme 4](docs/theme4.png) | ![Theme 5](docs/theme5.png) | |

ScriptableObject 기반으로 UI 룩앤필을 중앙에서 제어하는 시스템입니다.

### 주요 기능
* **중앙 집중식 테마 데이터:** Color, Sprite, Font, Animation을 하나의 ScriptableObject에서 관리
* **데이터 바인딩:** UI 컴포넌트에서 테마 키값(Key)을 직접 연결하여 일괄 변경 지원
* **상태 기반 애니메이션:** Hover, Click, Disabled 등 상태별 전환을 데이터 기반으로 매핑

📁 **관련 파일:** [`ThemeManager.cs`](Assets/_Scripts/UI/ThemeSystem/ThemeManager.cs), [`UIThemeBinder.cs`](Assets/_Scripts/UI/ThemeSystem/UIThemeBinder.cs)

---

## 6. Composition-Based Enemy AI

상속 대신 **행동(Behavior) 조립 방식**으로 적 AI를 구성합니다.

```csharp
// EnemyController는 껍데기일 뿐
// CSV 데이터에 정의된 Behavior들을 동적으로 조립
if (data.Behaviors.Contains("Chase")) _behaviors.Add(new ChaseBehavior());
if (data.Behaviors.Contains("Orbit")) _behaviors.Add(new OrbitBehavior());
```

### 설계 이점
* **조합의 폭발:** 5개 Behavior로 수십 종의 적 패턴 생성 가능
* **런타임 변경:** 보스전 중 Behavior 교체로 페이즈 전환 구현
* **테스트 용이:** 각 Behavior를 독립적으로 단위 테스트 가능

📁 **관련 파일:** [`EnemyController.cs`](Assets/_Scripts/GamePlay/Entities/EnemyController.cs)

---

## 7. Centralized Data Pipeline

모든 게임 데이터를 **외부 파일(CSV/JSON)로 관리**하는 중앙 데이터 시스템입니다.

### 주요 기능
* **비동기 로딩:** Addressables + async/await로 초기 로딩 시간 최적화
* **제네릭 파이프라인:** 타입별 중복 코드 없이 다양한 데이터 타입 처리
* **핫 리로드:** 에디터 모드에서 CSV 수정 시 즉시 반영

📁 **관련 파일:** [`DataManager.cs`](Assets/_Scripts/Common/Managers/DataManager.cs)
