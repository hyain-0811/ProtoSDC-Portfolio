# Space Debris Collectors: 핵심 시스템 기술 명세

본 저장소는 1인 개발 프로젝트 'Space Debris Collectors'에서 구현된 주요 시스템들의 소스 코드를 담고 있습니다. 게임의 재미를 뒷받침하는 **데이터 기반 설계**, **확장성 있는 아키텍처**, **개발 효율을 위한 생산성 도구** 구현에 집중했습니다.

> **개발 기간:** 2.5개월 (2024.10 ~ 2025.01) | 1인 개발
> **프로젝트 규모:** 전체 약 170여 개의 스크립트 중 주요 모듈 선별

---

## 📂 저장소 구조

```
Assets/
├── Editor/
│   ├── SimpleMCP/            # AI 에이전트 연동용 MCP 서버
│   ├── BalanceSimulator/     # 밸런스 시뮬레이션 및 데이터 시각화 툴
│   └── ThemeSystem/          # UI 테마 관리 에디터 확장
├── _Scripts/
│   ├── Common/
│   │   ├── Core/             # 이벤트 버스, 싱글톤 등 코어 유틸리티
│   │   └── Managers/         # 데이터, 사운드, 입력 등 통합 관리자
│   ├── GamePlay/
│   │   └── Entities/         # 적(Enemy), 투사체(Projectile) 핵심 로직
│   └── UI/
│       └── ThemeSystem/      # 런타임 UI 테마 바인딩 시스템
└── _Project/GameData/        # CSV/JSON 게임 데이터 시트
```

---

## 1. SimpleMCP: AI 에이전트 연동 시스템

유니티 에디터와 외부 LLM(Python)을 연결하여 AI가 에디터를 직접 제어할 수 있도록 돕는 **HTTP 기반 MCP 서버**를 직접 구현했습니다.

### 주요 기능
* **씬 계층 구조 분석:** AI가 현재 씬의 오브젝트 트리를 읽어서 구조를 파악합니다.
* **실시간 컴포넌트 조작:** 외부 명령을 통해 오브젝트의 수치나 컴포넌트 구성을 즉시 변경합니다.
* **로그 분석 기반 디버깅:** 에러 로그를 AI에게 전달하여 문제 원인을 자율적으로 분석하게 합니다.

### 구현 목적
* **개발 자동화:** 반복적인 UI 배치나 수치 조정 작업을 AI에게 맡겨 개발 시간을 단축했습니다.
* **토큰 최적화:** AI에게 상황을 일일이 설명하는 대신 에디터 상태를 직접 전달하여 정확도를 높였습니다.

📁 [SimpleMCPServer.cs](Assets/Editor/SimpleMCP/SimpleMCPServer.cs)

---

## 2. 밸런스 분석기 (수치 시뮬레이터)

![Balance Analyzer](docs/밸런스시뮬레이터.png)

게임 내 수치를 시뮬레이션하여 데이터의 정합성을 검증하고 밸런스를 조정하기 위한 전용 에디터 툴입니다.

### 주요 기능
* **전투 시뮬레이션:** 수천 번의 루프 연산을 통해 적의 체력 대비 플레이어의 DPS, 적 등장 밀도 등을 그래프로 보여줍니다.
* **효율성 검증:** 업그레이드 항목별로 투자 대비 효율을 계산하여 기획 의도와 맞는지 확인합니다.

📁 [BalanceSimulatorWindow.cs](Assets/Editor/BalanceSimulator/BalanceSimulatorWindow.cs)

---

## 3. 통합 테마 시스템 및 현지화 파이프라인

상용 게임 수준의 일관성을 유지하고 해외 출시를 대비한 **디자인 시스템**과 **다국어 대응** 구조를 구축했습니다.

### 특징
* **UI 테마 매니저:** 색상, 폰트, 스프라이트 등 UI의 시각 요소를 한곳에서 관리합니다. 데이터 하나만 바꾸면 게임 전체의 디자인이 즉시 변경됩니다.
* **현지화(`Localization`):** 유니티의 `Localization` 패키지를 활용하여 키(Key) 기반으로 텍스트를 관리합니다. 데이터 시트만 수정하면 추가적인 코드 작업 없이 새로운 언어를 확장할 수 있습니다.

📁 [ThemeManager.cs](Assets/_Scripts/UI/ThemeSystem/ThemeManager.cs), [LocalizedTextUpdater.cs](Assets/_Scripts/UI/Common/LocalizedTextUpdater.cs)

---

## 4. 시스템 초기화 및 실행 안정성 (기초 설계)

1인 개발 환경에서 흔히 발생하는 시스템 간의 초기화 순서 꼬임(Race Condition)을 방지하기 위해 견고한 기초를 설계했습니다.

### 핵심 시스템
* **중앙 집중형 부트스트랩:** `CoreManager`를 통해 모든 시스템의 초기화 순서를 엄격하게 통제합니다.
* **비동기 씬 관리:** 비동기 로딩과 수동 가비지 컬렉션(GC) 호출을 통해 전환 시점의 성능 저하를 최소화했습니다.

> 📖 더 자세한 기술 상세 내용은 **[ARCHITECTURE.md](ARCHITECTURE.md)**에서 확인하실 수 있습니다.

---

## 5. 이벤트 기반 아키텍처

시스템 사이의 직접적인 참조를 없애 결합도를 낮춘 **발행/구독(Pub/Sub) 모델**입니다.

```csharp
// 무기 발사 시 이벤트 발행
EventBus.Publish(new Weapon.Fired { WeaponID = "Laser_MK1" });

// 사운드 시스템에서 구독 (무기를 직접 참조하지 않음)
EventBus.Subscribe<Weapon.Fired>(PlayFireSound);
```

📁 [EventBus.cs](Assets/_Scripts/Common/Core/EventBus.cs), [GameEvents.cs](Assets/_Scripts/Common/Core/GameEvents.cs)

---

## 6. 데이터 기반 투사체 시스템

투사체의 이동 방식과 물리 로직을 코드가 아닌 **JSON 데이터만으로 정의**하는 전략 패턴 시스템입니다.
* **장점:** 미사일에서 레이저로, 혹은 곡사포로 성능을 바꿀 때 코드 수정 없이 데이터 수정만으로 가능합니다.

📁 [ProjectileController.cs](Assets/_Scripts/GamePlay/Entities/ProjectileController.cs)

---

## 7. 컴포지션 기반 적 AI

상속 구조의 복잡함을 피하기 위해 **작은 행동(Behavior) 단위의 조립 방식**으로 AI를 구성했습니다.
* **장점:** 몇 가지 행동 블록을 조합하여 수십 종의 적 패턴을 손쉽게 만들 수 있습니다.

📁 [EnemyController.cs](Assets/_Scripts/GamePlay/Entities/EnemyController.cs)

---

## 8. 통합 데이터 파이프라인

모든 유동적인 데이터를 **외부 시트(CSV/JSON)**로 관리하여 런타임에 비동기 로딩하고 캐시하는 전문화된 데이터 레이어입니다.

📁 [DataManager.cs](Assets/_Scripts/Common/Managers/DataManager.cs)

---

## 9. 상태 기반 퀘스트 엔진

배달, 수리, 호위, 점령 등 4종의 퀘스트를 상태 머신과 공간 트리거를 결합해 구현했습니다. 기획 상의 시나리오 확장이 용이한 구조입니다.

📁 [QuestController.cs](Assets/_Scripts/GamePlay/Managers/QuestController.cs)

---

## 10. 스킬 트리 자동 배치 알고리즘

복잡하게 얽힌 스킬들의 부모-자식 관계 데이터만으로 UI 상의 좌표와 연결선을 자동으로 계산하여 배치하는 시스템입니다. **DFS(깊이 우선 탐색)** 알고리즘을 활용했습니다.

📁 [SkillTreeManager.cs](Assets/_Scripts/Common/Managers/SkillTreeManager.cs)
