# 프로젝트 설계 상세

'Space Debris Collectors'의 핵심 로직과 게임의 안정성 확보를 위한 기술적 장점들을 정리했습니다.

---

## 1. 시스템 초기화 및 생명 주기 관리

유니티 엔진의 불명확한 실행 순서로 발생하는 런타임 오류를 차단하기 위해 중앙 제어 방식의 초기화 프로세스를 사용합니다.

- **진입점(Boot Scene)**: 게임 시작 시 가장 먼저 `Boot` 씬을 거치며 전역 관리자인 `CoreManager`를 생성함.
- **수동 초기화**: `CoreManager`는 미리 약속된 순서에 따라 하위 매니저들을 깨움.
    - 데이터/저장/설정 등 기반 시스템 우선 로드.
    - 사운드/입력/씬 전환 매니저 등 기반 인프라 로드.
    - 인게임 콘텐츠를 다루는 퀘스트/시나리오 관리자 로드.
- **예외 처리**: 각 단계별 오류 체크를 통해 초기화 실패 시 즉각 원인 파악이 가능한 구조임.
- **마무리**: 모든 하위 시스템이 문제없이 준비됐음을 확인한 뒤 타이틀 화면으로 넘깁니다.

📁 [CoreManager.cs](Assets/_Scripts/Common/Managers/CoreManager.cs)

---

## 2. 에셋 관리 및 메모리 최적화

**Addressables** 시스템을 활용하여 리소스 점유율을 관리하고 성능을 유지합니다.

- **데이터 주도 로딩**: CSV 시트의 에셋 주소를 참조하여 비동기로 로드하므로 코드 수정 없이 에셋 교체가 가능함.
- **제네릭 데이터 캐시**: 동일 데이터의 중복 로드를 방지하기 위해 타입별 캐시 레이어를 운영함.
- **참조 관리 및 GC**: 에셋 미사용 시점에서 참조 카운트를 즉시 낮추며, 씬 전환 시 강제 가비지 컬렉터 작업을 통해 메모리 파편화를 방지함.

📁 [DataManager.cs](Assets/_Scripts/Common/Managers/DataManager.cs)

---

## 3. 안정적인 씬 전환 제어

씬 이동 시 발생하는 끊김을 최소화하고 메모리 누수 요인을 확실히 제거합니다.

- **이벤트 버스 정리**: 씬이 넘어가면 `EventBus`를 비워 좀비 객체와 매달려 있는 리스너들을 일괄 제거함.
- **동기화 로딩 화면**: 다음 씬이 백그라운드에서 로드되는 동안 로딩 UI를 유지하고, 새로운 씬의 `SimpleInitializer`가 준비 보고를 친 후에야 화면을 활성화함.

📁 [SceneTransitionManager.cs](Assets/_Scripts/Common/Managers/SceneTransitionManager.cs)

---

## 4. UI 디자인 시스템 및 다국어 구조

디자인 일관성 확보와 해외 출시 대응을 위한 파이프라인입니다.

- **통합 디자인 토큰**: 유니티 에디터에서 관리하는 색상/폰트 등의 디자인 데이터를 UI 컴포넌트들이 실시간으로 읽음.
- **키(Key) 기반 다국어**: 텍스트를 소스 코드에 박지 않고 고유 키로 관리. 기획자가 엑셀 파일만 고쳐도 전 세계 언어를 바로 반영할 수 있음.

📁 [ThemeManager.cs](Assets/_Scripts/UI/ThemeSystem/ThemeManager.cs), [UIThemeBinder.cs](Assets/_Scripts/UI/ThemeSystem/UIThemeBinder.cs)


### 상태 기반 퀘스트 시퀀스 엔진
호위/수리 등 단계적 퀘스트를 꼬임 없이 관리하기 위한 엔진입니다. 각 단계 완료 후 상태 변화를 `EventBus`로 전파하여 UI와 사운드 등이 즉각 연동되도록 설계함.

📁 [QuestController.cs](Assets/_Scripts/GamePlay/Managers/QuestController.cs)
