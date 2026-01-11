---
description: AX 아키텍처 검증 실행
---

# AX 아키텍처 검증 워크플로우

asmdef 레이어 및 의존성 위반을 검사합니다.

## 1. AX Scanner 실행 요청

사용자에게 Unity에서 실행 요청:
> **Tools > AX Architecture > Scan Dependencies** 실행해주세요.

## 2. 리포트 확인

스캔 완료 후 리포트 분석:
```
view_file: Assets/_Scripts/Editor/AX/dependency_report.json
```

## 3. 위반 유형별 대응

### Namespace 위반
- 네임스페이스 규칙 불일치
- 파일 위치와 네임스페이스 매핑 확인

### Hierarchy 위반
- 하위 레이어가 상위 레이어 참조
- 해결: EventBus로 통신 전환 또는 파일 이동

### Cycle 위반
- 레이어 간 순환 참조
- 해결: 인터페이스 추출 또는 이벤트 기반 전환

## 4. 수정 후 재검증

위반 수정 후:
1. Unity 빌드 테스트
2. AX Scanner 재실행
3. 위반 0건 확인
