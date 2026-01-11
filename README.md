# Space Debris Collectors: Core Modules

본 저장소는 1인 개발 프로젝트 'Space Debris Collectors'의 핵심 시스템 중 데이터 기반 밸런스 검증 및 UI 생산성 향상을 위한 주요 모듈을 포함하고 있습니다.

---

## 1. Balance Analyzer (Digital Twin Engine)

![Balance Analyzer](docs/balance_analyzer.png)

게임 내 수치와 로직을 시뮬레이션하여 데이터 정합성을 검증하고 밸런싱을 수행하는 도구입니다.

### 주요 기능
* **실시간 시뮬레이션:** 수천 번의 게임 루프를 초 단위로 연산하여 Enemy HP, Expect DPS, Actual DPS, Horde Density 등의 추이를 그래프로 시각화합니다.
* **라이브 데이터 편집 및 동기화:** 에디터 인스펙터에서 난이도, 운 수치, 경제 스탯, 드랍률 등을 실시간으로 수정하고 시뮬레이터에 즉시 반영(Sync)합니다.
* **효율성 분석 (Live Upgrade Priority):** 각 업그레이드 항목별 기댓값 대비 실제 효율(%)을 계산하여 우선순위 리스트를 자동 산출합니다.
* **로드아웃 상세 분석:** 선택된 로드아웃의 DPS 브레이크다운(Main/Side Turret, Drone 등) 및 메트릭별 효율성을 검증합니다.
* **데이터 관리:** CSV 기반의 외부 데이터(Upgrade, Weapons, Enemies 등)를 로드하여 시뮬레이션 및 런타임 소스로 활용합니다.

---

## 2. UI Theme Manager

| | | |
|:---:|:---:|:---:|
| ![Theme 1](docs/theme1.png) | ![Theme 2](docs/theme2.png) | ![Theme 3](docs/theme3.png) |
| ![Theme 4](docs/theme4.png) | ![Theme 5](docs/theme5.png) | |

ScriptableObject를 기반으로 프로젝트 전체의 UI 룩앤필을 중앙에서 제어하고 유지보수성을 확보한 시스템입니다.

### 주요 기능
* **중앙 집중식 테마 데이터 (ThemeData):** Color, Sprite, Font, Float, Animation 등 모든 디자인 자산을 하나의 ScriptableObject에서 정의하고 관리합니다.
* **데이터 바인딩 시스템:** UI 컴포넌트(Image, Text 등)의 인스펙터 내에서 테마 데이터의 특정 키값(Key)을 직접 연결(Link)하여 일괄 변경 기능을 지원합니다.
* **상태 기반 애니메이션 자동화:** 버튼의 Hover, Click, Selected, Disabled 등 상태별 전환 애니메이션을 데이터 기반으로 매핑하여 작업 공수를 단축합니다.
* **UI/Logic 분리:** UI 프리젠테이션 레이어와 로직을 분리하여 디자인 변경 시 코드 수정 없이 테마 교체만으로 즉각적인 대응이 가능합니다.

---

## Technical Stack
* **Engine:** Unity 2022.3+
* **Render Pipeline:** Universal Render Pipeline (URP)
* **Key Modules:** ScriptableObject-based Architecture, Data-driven Simulation, CSV-based Data Management
