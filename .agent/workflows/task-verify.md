---
description: 구현 계획 확정 후 task.md에 최종 검증 체크리스트를 삽입하는 워크플로우
---

# Task Verification Workflow

에이전트는 구현 계획(Implementation Plan)에 대한 사용자의 승인이 완료되면, `task.md` 하단에 아래의 체크리스트를 반드시 추가해야 합니다.

## 추가할 체크리스트 항목

```markdown
- [ ] 최종 검증
    - [ ] asmdef & Namespace: asmdef 종속성 준수 및 namespace 미사용 재확인
    - [ ] Tidying: 미사용 using 및 변수 제거
    - [ ] Method Size: 30라인 초과 메서드 분리 제안
    - [ ] Zero-Alloc: Update 내 new/LINQ/GetComponent/Find/문자열 결합 제거
    - [ ] Validator: review_code_change 도구 자동 실행 및 PASS 확인
```

## 수행 지침
1. 사용자가 구현 계획을 승인(Confirm)하면 즉시 본 워크플로우를 실행합니다.
2. 현재 활성화된 `task.md` 파일을 읽습니다.
3. 파일의 가장 마지막 항목 뒤에 위의 '최종 검증' 체크리스트를 추가합니다.
4. 이후 EXECUTION 단계에서 각 항목을 수행할 때마다 체크 표시(`[x]`)를 하여 검증 여부를 기록합니다.
