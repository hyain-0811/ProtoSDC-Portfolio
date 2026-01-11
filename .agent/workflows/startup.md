---
description: 필수 규칙 로드 및 세션 초기화 워크플로우
---

# 세션 시작 가이드 (Startup Protocol)

이 프로젝트에 참여하는 모든 AI 에이전트는 세션 시작 시 다음 단계를 **반드시** 준수해야 합니다.

1. **마스터 룰셋 로드**: 프로젝트 루트에 있는 [`.project-rules.md`](file:///d:/Study_Project/Proto%20SDC/.project-rules.md) 파일을 최우선으로 읽고 모든 지침을 숙지하십시오.
2. **기술 스택 확인**: 유니티 6.3 이상, URP Render Graph, Addressables, New Input System 사용 여부를 확인하십시오.
3. **Fail-Fast 준수**: 요구사항이 모호할 경우 코드를 작성하기 전 반드시 사용자에게 질문하십시오.

// turbo-all
2. Read project rules
run_command: type "d:\Study_Project\Proto SDC\.project-rules.md"
