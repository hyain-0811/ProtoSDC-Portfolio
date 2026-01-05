# Proto SDC - Technical Portfolio

**Unity 6 기반의 데이터 주도형(Data-Driven) 탑다운 슈팅 게임 프로젝트**

> 이 리포지토리는 전체 프로젝트의 **핵심 소스 코드와 아키텍처**를 보여주기 위한 포트폴리오 용도입니다. (상용 에셋 및 리소스 제외)

---

## 📖 프로젝트 개요
**Proto SDC**는 대규모 물량의 적을 처리하는 탄막 슈팅 게임으로, **확장성**과 **성능 최적화**를 최우선으로 설계된 프로젝트입니다. 단순히 게임을 완성하는 것을 넘어, 상용 프로젝트 수준의 **유지보수 가능한 코드베이스**를 구축하는 데 초점을 맞췄습니다.

- **엔진**: Unity 6 (6000.0.x)
- **언어**: C# 10 (.NET Standard 2.1)
- **주요 기술**: `Addressables`, `UniTask(Task/Await)`, `DOTween`, `Newtonsoft.Json`

## 🏗️ 5가지 핵심 기술 역량 (5 Support Pillars)
이 프로젝트는 단순한 게임 플레이 구현을 넘어, **확장성**과 **생산성**을 고려한 엔지니어링 역량을 보여줍니다.

### 1. 툴 & AI 엔지니어링 (Tools & AI Engine) - **Killer Feature**
- **SimpleMCP (AI Agent)**: 유니티 에디터와 외부 LLM(Python)을 연결하는 **HTTP 기반 MCP 서버**를 직접 구현하여, AI가 오브젝트를 조작하고 로그를 분석하는 **'AI-Native Engine'** 환경을 구축.
- **Balance Simulator**: 68KB 경량 에디터 툴로, 기획자가 **빌드 없이 1초 만에** DPS와 적 밀도를 시뮬레이션하고 밸런스를 잡을 수 있도록 구현 (생산성 10배 향상).

### 2. 확장 가능한 아키텍처 (Scalable Architecture)
- **Event-Driven**: `EventBus`를 통해 `Input -> GameLogic -> Sound/UI`의 흐름을 완전히 분리. 시스템 간 결합도(Coupling)를 0으로 만듦.
- **Composition Pattern**: `EnemyController`는 껍데기일 뿐, `Chase`, `Orbit` 등 **Behavior(행동) 모듈**을 레고처럼 조립하여 적을 정의.

### 3. 데이터 주도형 피직스 (Data-Driven Physics)
- **Strategy Pattern**: 투사체의 물리 동작(유도탄, 궤도, 곡사포)을 코드 수정 없이 `JSON` 데이터만으로 교체 가능. `ProjectileBehaviorFactory`가 런타임에 전략을 주입.

### 4. 상용 수준의 마감 (Production Polish)
- **Localization**: UI 전체에 `Unity Localization` 적용.
- **Tech Art**: `DOTween`을 활용한 세련된 UI 연출(`UIAnimator`)과 `Dissolve` 쉐이더 제어.

---

## ⚡ 최적화 기법 (Optimization)

300마리 이상의 적이 동시에 등장하는 상황에서도 **60FPS를 방어**하기 위해 다음과 같은 기법을 적용했습니다.

### A. 커스텀 오브젝트 풀링 (Custom Object Pooling)
- 유니티 기본 Instantiate/Destroy를 사용하지 않고, `PoolManager`를 통해 모든 투사체와 적을 재사용.
- **Zero-Allocation**: 런타임 중 GC(가비지 컬렉션) 스파이크를 방지하기 위해 `Queue<GameObject>` 기반의 풀링 시스템 구현.

### B. 뷰포트 기반 능동적 비활성화 (Active Culling)
- `ScenarioManager`가 카메라 뷰포트 밖으로 나간 적이나 투사체를 계산하여 즉시 비활성화하거나 풀로 반환.
- 물리 연산 비용을 화면 내 객체로만 한정하여 연산 효율 극대화.

### C. 비동기 에셋 로딩 (Addressables)
- 초기 로딩 시간을 줄이기 위해 모든 리소스를 `Addressables`로 관리.
- 게임 시작 시 필요한 에셋만 메모리에 올리고, 사용하지 않는 에셋은 참조 카운팅을 통해 자동 해제.

---

## 📂 디렉토리 구조 (Directory Structure)
핵심 로직은 `Assets/_Scripts` 하위에 모듈별로 정리되어 있습니다.

```
_Scripts/
├── Common/          # 프로젝트 전반에 사용되는 공용 모듈
│   ├── Core/        # EventBus, Singleton 등 핵심 유틸리티
│   └── Managers/    # DataManager, SoundManager 등 시스템 관리자
├── GamePlay/        # 인게임 로직
│   ├── Entities/    # Enemy, Player 등 게임 오브젝트 제어
│   ├── Weapons/     # 무기 시스템 인터페이스 및 구현체
│   └── Managers/    # ScenarioManager(스폰), ItemDropManager 등
└── UI/              # MVVM 패턴을 차용한 UI 로직
```

---

## 👨‍💻 작성자 (Author)
- **Role**: Gameplay Programmer / Technical Architect
- **Focus**: Clean Code, Scalable Architecture, Performance Optimization
