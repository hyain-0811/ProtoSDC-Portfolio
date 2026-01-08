# 게임 데이터 문서 (Game Data Documentation)

이 문서는 현재 게임에서 사용 중인 유효한 CSV 데이터 테이블과 각 필드의 유효값(Valid Values)을 설명합니다.

## 1. 활성 CSV 테이블 (Active CSV Tables)
다음은 `DataManager`에 의해 로드되어 현재 사용 중인 테이블 목록입니다.

| 기본 경로 (Base Path) | CSV 파일 경로 | 설명 | 데이터 클래스 |
| :--- | :--- | :--- | :--- |
| **Ships** | `Csv/Ships.csv` | 플레이어 함선 정의 | `PlayerShipData` |
| **CombatDrones** | `Csv/CombatDrones.csv` | 전투 드론 정의 | `CombatDroneData` |
| **ItemDrones** | `Csv/Itemdrones.csv` | 아이템 드론 정의 | `ItemDroneData` |
| **Turrets** | `Csv/Turrets.csv` | 터렛 정의 (메인 및 사이드) | `TurretData` |
| **Items** | `Csv/Items.csv` | 자원 아이템 정의 | `ItemData` |
| **Enemies** | `Csv/Enemies.csv` | 적 유닛 정의 | `EnemyData` |
| **Projectiles** | `Csv/Projectiles.csv` | 투사체 정의 | `ProjectileData` |
| **Stages** | `Csv/Stages.csv` | 스테이지 설정 | `StageData` |
| **Scenarios** | `Csv/Scenarios.csv` | 웨이브/시나리오 정의 | `ScenarioData` |
| **Achievements** | `Csv/Achievements.csv` | 업적 정의 | `AchievementData` |
| **UpgradeData** | `Csv/UpgradeData.csv` | 업그레이드 정의 | `UpgradeData` |
| **ItemGradeDropChances** | `Csv/ItemGradeDropChances.csv` | 등급별 드랍 확률 | `ItemGradeDropChanceData` |
| **[Trait Tables]** | `Csv/*Trait.csv` | 각 엔티티별 특성(Trait) 정의 | `TraitData` |

---

## 2. 유효값 및 열거형 (Valid Values & Enumerations)

### A. 업적 (`Achievements.csv`)
**`Type` 컬럼 유효값:**
- `Kill`: 총 처치 수 누적 (TargetID가 지정된 경우 해당 적만 카운트).
- `KillSession`: 단일 게임 세션 내 처치 수.
- `DamageDealt`: 총 가한 피해량 누적.
- `TotalDamage`: 단일 게임 세션 내 가한 피해량.
- `SurvivalTime`: 단일 세션 생존 시간 (초 단위).
- `KillCount`: 단일 세션 내 처치 수 (KillSession과 동일).
- `ReachedLevel`: 세션 내 도달 레벨.
- `ClearGame`: 스테이지 클리어 여부.
- `Unlock`: 특정 아이템/업그레이드 해금 여부 확인.
- `Upgrade`: 특정 아이템의 업그레이드 레벨 확인.
- `AchievementCount`: 완료한 업적 개수 확인.

**`RewardType` (JSON 보상 데이터 내):**
- `UnlockEquip`: 함선, 드론, 터렛 등 장비 해금.
- `Item`: 자원(Gold, Experience 등) 지급. *참고: 장비 ID를 입력할 경우 장비 해금으로 자동 전환됨.*

### B. 터렛 (`Turrets.csv`)
**`TurretType` 컬럼 유효값:**
- `MainTurret`: 주 무기 (수동 발사 또는 자동 타겟팅).
- `SideTurret`: 보조 무기 (자동 발사).

### C. 적 (`Enemies.csv`)
**`MovementType` 컬럼 유효값:**
- `Chase`: 플레이어를 향해 이동.
- `Static`: 이동하지 않음 (고정형).
- `Drift`: 정해진 방향(`DriftDirection`)으로 이동.

### D. 아이템 (`Items.csv`)
**`ItemType` 컬럼 유효값:**
- `Experience`: 경험치 지급.
- `Gold`: 재화 지급.
- `Special`: 특수 자원 (예: Ore).

**`ItemGrade` 컬럼 유효값:**
- `Common`
- `Uncommon`
- `Rare`
- `Epic`

### E. 투사체 (`Projectiles.csv`)
**주요 필드:**
- `Asset`: 투사체 프리팹의 Addressable Key.
- `TargetTag`: 투사체가 타격 가능한 태그 (예: `Enemy`, `Player`).
- `LayerName`: 투사체의 물리 레이어 (예: `PlayerProjectile`, `EnemyProjectile`).

### F. 시나리오 (`Scenarios.csv`)
**`EventType` 컬럼 유효값:**
- `Spawn`: 적 소환.
- *(추후 ScenarioManager 구현에 따라 추가될 수 있음)*

---

## 3. 데이터 클래스 스키마 (주요 필드)

### `TurretData`
- `ID`: 고유 식별자.
- `TurretType`: `MainTurret` 또는 `SideTurret`.
- `ProjectileID`: 발사할 투사체 ID (`Projectiles.csv` 참조).
- `Stats`: `MaxHealth`, `Damage`, `Range`, `ReloadTime` 등의 기본 능력치.

### `StageData`
- `ScenarioID`: 웨이브 로직을 정의한 `Scenarios.csv`의 ID.
- `FixedEnemyIDs`: 고정 위치에 스폰되는 적 목록.
- `MobileEnemyIDs`: 동적으로 스폰되는 적 목록.
- `TimeLimit`: 스테이지 제한 시간 (초).

### `EnemyData`
- `MovementType`: `Chase`, `Static`, `Drift`.
- `ProjectileID`: 원거리 공격 시 사용할 투사체 ID.
- `DropItems`: 사망 시 드랍할 아이템 목록.
