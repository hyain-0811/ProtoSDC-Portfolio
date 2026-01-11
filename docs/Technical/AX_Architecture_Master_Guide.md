# [Technical Audit] Proto SDC: Architecture Experience (AX) Governance

이 문서는 Proto SDC 프로젝트의 기술적 무결성을 유지하기 위한 계층화된 제약 시스템과 AI 기반 검증 프로토콜을 기술합니다.

---

## 1. 물리 계층 구조 (Assembly Definition Layering)

프로젝트는 `Unity Assembly Definition(asmdef)`을 통해 코드 간의 참조 범위를 물리적으로 제한하여 시스템 엔트로피를 제어합니다.

### ⚙️ 계층 구조 및 참조 방향
컴파일러 수준에서 **'상향 참조'**를 차단하는 단방향 의존성 구조를 취합니다.

*   **UI Layer (`ProtoSDC.UI`)**: 모든 레이어를 참조 가능 (최상위 표현 계층)
*   **GamePlay Layer (`ProtoSDC.GamePlay`)**: `Managers`, `Core` 참조 가능
*   **Managers Layer (`ProtoSDC.Managers`)**: `Core` 참조 가능 (전역 상태 관리)
*   **Core Layer (`ProtoSDC.Core`)**: 타 레이어 참조 불가 (순수 데이터 및 유틸리티)

### 💡 도입 효과
*   하위 도메인의 로직이 상위 레이어의 변화에 영향을 받지 않도록 격리하여 순환 참조를 원천 차단합니다.
*   에이전트(Agent)가 작업할 때 각 모듈의 역할 범위와 호출 가능 범위를 명확히 규정합니다.

---

## 2. 정적 품질 필터 (Linter & Ruleset)

`Roslyn Analyzer`와 `Default.ruleset`을 통해 코드 작성 단계에서 아키텍처 규칙을 실시간 강제합니다.

### 🛡️ 주요 규칙 (PRJ001-005)
| ID | 명칭 | 작동 원리 및 목적 |
| :--- | :--- | :--- |
| **PRJ001** | Namespace Enforcement | 폴더 경로와 네임스페이스의 불일치를 에러로 처리하여 파일 위치 기준 규범 준수 |
| **PRJ003** | Method/Class Size Limit | 단일 클래스 300라인 초과 시 경고를 발생시켜 단일 책임 원칙(SRP) 준수 유도 |
| **PRJ004** | Zero-Alloc Update | `Update` 내 `new`, `LINQ`, `GetComponent` 사용을 차단하여 런타임 성능 및 GC 최적화 |
| **PRJ005** | Singleton Safety | 싱글톤 정적 인스턴스 접근 시 유효성 검사를 강제하여 런타임 안정성 확보 |

---

## 3. 지능형 검증 시스템 (code-validator MCP)

단순한 규칙 검사를 넘어, 변경 사항의 **'의도'**와 **'부수 효과'**를 분석하는 AI 기반 게이트키퍼 시스템입니다.

### ⚙️ 핵심 특징: `review_code_change`
*   **Local LLM (Ollama)**: 외부 클라우드 의존 없이 로컬 환경에서 프라이버시를 유지하며 프롬프트를 처리합니다.
*   **Intent Verification**: 수정이 기획 의도와 부합하는지, 불필요한 변경이 포함되지 않았는지 감지합니다.
*   **Hallucination Prevention**: 존재하지 않는 코드 참조 등 AI 에이전트의 환각 현상을 **약 80% 수준까지 선제적으로 차단**합니다.
*   **Impact Analysis**: 기존 동작에 미치는 부정적 영향을 사전에 분석하여 PASS/FAIL 결과를 도출합니다.

---

## 4. 에이전트 통합 워크플로우 (Agentic Workflows)

시스템적 제약 조건들이 실제 작업 프로세스에 녹아들 수 있도록 자동화된 지침(Workflow)을 연동합니다.

*   **`/ax-check`**: `asmdef` 종속성 위반 및 네임스페이스 불일치를 리포트화하여 검증합니다.
*   **`/task-verify`**: `task.md` 진행 단계에서 실시간으로 **Method Size, Zero-Alloc, Namespace** 등 아키텍처 규칙 준수 여부를 최종 체크리스트로 강제합니다.

---

### 🎨 Architecture Philosophy
> **"좋은 아키텍처는 가르치는 것이 아니라, 시스템으로 강제되는 것입니다."**  
> Proto SDC는 물리적 격리(asmdef), 정적 필터(Linter), 지능형 가치 검증(code-validator)의 3중 구조를 통해 인적/지능형 실수를 방지하고 프로젝트의 지속 가능성을 보장합니다.
