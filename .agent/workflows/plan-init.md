---
description: 기능 구현 전 '기획 및 설계' 단계의 무결성을 검증하는 워크플로우
---

# Plan Initialization Workflow (True Planning Protocol)

코딩(Execution)보다 기획(Planning)이 더 중요합니다.
에이전트는 단순히 파일 경로를 확인하는 것을 넘어, **논리적 설계와 데이터 흐름**을 완벽히 장악한 후 구현에 들어가야 합니다.

## 1. Intent & Requirement Analysis (의도 및 요구사항 분석)
- [ ] **Goal Definition**: 사용자가 달성하고자 하는 핵심 가치(Value)가 무엇인지 한 문장으로 정의하십시오.
- [ ] **Constraint Check**: 프로젝트 룰셋(.project-rules.md) 외에 사용자가 제시한 제약 사항(예: "ShipYard 폴더 사용")을 명시하십시오.

## 2. Logical Architecture Design (논리적 아키텍처 설계)
- [ ] **Data Flow**: 데이터가 어디서 생성되어(Source) 어디로 흐르고(Process) 어디서 표현되는지(View) 정리하십시오.
    - *Example*: CSV(Source) -> Manager(Logic) -> SkillNode(View)
- [ ] **State Definition**: 시스템이 가질 수 있는 상태(State)와 상태 전이(Transition)를 정의하십시오.
- [ ] **Dependency Topology**: 이 기능이 의존하는 상위 모듈과, 이 기능에 의존하는 하위 모듈을 파악하십시오.

## 3. Data Structure Design (데이터 구조 설계)
- [ ] **Schema Definition**: CSV 헤더, JSON 키, DTO 필드를 확정하십시오. (코딩 중에 정하지 마십시오.)
    - *Check*: 기존 `System.Serializable` 구조체나 `DataManager` 표준과 일치하는가?
- [ ] **Asset Management**: 사용할 리소스(이미지, 사운드)의 로드 전략(Addressables vs Resources)을 확정하십시오.

## 4. Feasibility Study (기술적 타당성 검토)
- [ ] **API Access**: 설계한 로직을 구현하기 위해 필요한 Unity API나 외부 라이브러리(InputSystem 등) 접근이 가능한지 `.asmdef`로 확인하십시오.
- [ ] **Path Verification**: 설계된 파일들이 위치할 경로가 실제로 존재하는지 검증하십시오.

## 5. Output: Implementation Plan
- 위 1~4번 과정이 끝난 후 비로소 `implementation_plan.md`를 작성하십시오.
- 기획이 변경되면 코드를 고치는 게 아니라 **이 단계(기획)로 되돌아와서 문서를 수정**해야 합니다.
