# [Technical Audit] Proto SDC Architecture Experience (AX) Devices

본 문서는 **Proto SDC** 프로젝트의 유지보수성, 확장성 및 개발 생산성을 극대화하기 위해 구축된 아키텍처적 장치들을 기술합니다. 단순한 기능 구현을 넘어, 시스템이 올바른 방향으로 성장할 수 있도록 강제하는 '기술적 규범'에 초점을 맞춥니다.

## 1. 계층형 아키텍처 강제 (Layered Architecture Enforcement)
*   **장치:** `Unity Assembly Definition (asmdef)` 시스템
*   **구조:** 
    *   `ProtoSDC.Core`: 최하위 데이터 및 공용 유틸리티 계층
    *   `ProtoSDC.Managers` / `ProtoSDC.GamePlay`: 비즈니스 로직 및 게임플레이 계층
    *   `ProtoSDC.UI`: 최상위 표현 계층
*   **의도:** 물리적 컴파일 단위를 분리하여 하위 레이어(Core)가 상위 레이어(UI)를 참조하는 것을 원천 차단하며, 이를 통해 순환 참조(Circular Reference) 발생을 최소화합니다.

## 2. 정적 코드 분석 및 설계 가이드 (Static Analysis & Ruleset)
*   **장치:** `Roslyn Analyzer` & `Default.ruleset`
*   **핵심 규칙:**
    *   **PRJ003:** 클래스 라인 수 300줄 제한 (고비대화 방지)
    *   **PRJ004:** `Update` 루프 내 LINQ 및 과도한 할당 금지 (성능 최적화)
    *   **PRJ001/005:** 싱글톤 패턴 및 네임스페이스 규칙 준수 검사
*   **의도:** 코드 리뷰 없이도 개발자가 IDE에서 즉각적으로 아키텍처 위반 사항을 인지하게 하여 'Fail-Fast' 철학을 실천합니다.

## 3. IDE 린터 자동 연동 (Automated IDE Integration)
*   **장치:** `AnalyzerScopeProcessor.cs` (`AssetPostprocessor`)
*   **기술적 특징:** Unity가 생성하는 `.csproj` 파일을 후처리하여 커스텀 Roslyn Analyzer(`ProtoSDCAnalyzer.dll`)를 자동 주입합니다.
*   **의도:** 별도의 설정 없이도 모든 팀원 또는 외부 기여자가 동일한 린팅 환경(Visual Studio, Rider)을 공유할 수 있도록 설정 자동화를 구현했습니다.

## 4. 이벤트 주도 디커플링 (Event-Driven Decoupling)
*   **장치:** Struct 기반 데이터 중심 `GameEvents.cs`
*   **기술적 특징:** 클래스 간의 직접 참조 대신 매개변수가 있는 구조체 이벤트를 발행/구독하는 방식 채택.
*   **의도:** 각 시스템(Player, Enemy, UI 등)의 독립성을 보장하며, 특정 모듈의 기능 변경이 시스템 전체로 전파되는 리스크를 최소화(Decoupling)합니다.

## 5. 외부 에이전트 브릿지 (External Agent Bridge)
*   **장치:** `SimpleMCPServer.cs` (HTTP/JSON Bridge)
*   **기술적 특징:** Unity Editor 내부 상태를 외부 AI 에이전트(Antigravity 등)나 Python 툴킷이 제어할 수 있는 API 엔드포인트 구축.
*   **의도:** 'Agent-Friendly'한 코드베이스를 지향하며, 자동화된 테스트, UI 레이아웃 분석 및 에셋 관리를 외부 도구와 연계할 수 있는 확장성을 확보했습니다.

---

### 🎨 Architecture Philosophy
> **"코드는 기계가 실행하지만, 사람이 읽고 유지보수한다."**  
> Proto SDC는 시스템이 비대해지더라도 기술 부채가 쌓이지 않도록, **'실수를 어렵게 만들고(asmdef), 규칙을 쉽게 찾게 하는(Analyzer)'** AX 환경을 핵심 가치로 삼습니다.
