## 1. 전역 생명주기 제어
- **진입점**: `Boot` 씬을 통한 `CoreManager` 생성
- **초기회 순서**: `CoreManager`에서 하위 매니저 순차 호출 및 종속성 관리
- **검증**: `Debug.Assert` 기반 의존성 강제 및 지연 초기화 금지 정책

📁 [CoreManager.cs](Assets/_Scripts/Common/Managers/CoreManager.cs) / [SaveDataManager.cs](Assets/_Scripts/Common/Managers/SaveDataManager.cs) / [SceneTransitionManager.cs](Assets/_Scripts/Common/Managers/SceneTransitionManager.cs)

---

## 2. 비결합형 이벤트 아키텍처
- **구조**: 시스템 간 직접 참조 제거 및 Pub/Sub 통신
- **메모리**: 씬 전환 시 구독 리스트 자동 정리 및 누수 방지
- **확장**: 이벤트 구독 기반의 기능 확장 구조

📁 [EventBus.cs](Assets/_Scripts/Common/Core/EventBus.cs) / [GameEvents.cs](Assets/_Scripts/Common/Core/GameEvents.cs)

---

## 3. 에셋 관리 및 데이터 파이프라인
- **리소스**: `Addressables` 연동 및 로드/해제 관리
- **캐시**: 타입별 제네릭 캐시 레이어 운영
- **검증**: DTO 정의 기반의 데이터 구조적 오염 보고

📁 [DataManager.cs](Assets/_Scripts/Common/Managers/DataManager.cs)

---

## 4. 컴포지션 기반 개체 제어 아키텍처
- **AI**: `BehaviorBase` 기반 이동/공격 모듈 조립
- **투사체**: 로직 분리(`ProjectileBehaviorFactory`) 및 데이터 조합
- **미션**: 퀘스트 진행 상태 관리 및 전역 이벤트 연동

📁 [EnemyController.cs](Assets/_Scripts/GamePlay/Entities/EnemyController.cs) / [ProjectileController.cs](Assets/_Scripts/GamePlay/Entities/ProjectileController.cs) / [QuestController.cs](Assets/_Scripts/GamePlay/Managers/QuestController.cs)
