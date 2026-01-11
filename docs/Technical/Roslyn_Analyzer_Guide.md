# Roslyn Analyzer 기술 가이드 (Technical Guide)

## 1. 개요 (Overview)
본 프로젝트(`Proto SDC`)는 코드 품질을 엄격하게 관리하기 위해 **Roslyn Analyzer**를 도입했습니다.
Unity는 기본적으로 `.editorconfig`의 규칙을 컴파일 타임에 강제하지 않기 때문에, 별도의 **Custom Analyzer DLL**과 **Ruleset**을 통해 이를 구현했습니다.

---

## 2. 아키텍처 (Architecture)

### 2.1 작동 원리
1. **Analyzer 개발**: `AnalyzerBuild/` 폴더에서 C#으로 분석기 로직(`DiagnosticAnalyzer`)을 작성하고 빌드합니다.
2. **DLL 배치**: 빌드된 `ProtoSDCAnalyzer.dll` 및 **의존성(Dependency) DLL들**을 `Assets/Plugins/Analyzers/`에 배치합니다.
   - `RoslynAnalyzer` 라벨을 `ProtoSDCAnalyzer.dll`에 붙여 Unity에 등록합니다.
3. **규칙 연결**: `Assets/Default.ruleset` 파일이 Unity 컴파일러와 IDE에 규칙의 심각도(Error/Warning)를 전달합니다.
4. **.editorconfig**: IDE(Visual Studio/Rider)의 네이밍 규칙 및 기본 스타일 가이드를 담당합니다.

### 2.2 파일 구조
```
Proto SDC/
├── AnalyzerBuild/                 # [Source] 분석기 소스 코드 및 빌드 프로젝트
│   ├── ProtoSDCAnalyzer.cs        # 실제 분석 로직 (C#)
│   └── ProtoSDCAnalyzer.csproj    # 빌드 설정 파일 (CopyLocalLockFileAssemblies=true)
├── Assets/
│   ├── Default.ruleset            # [Config] 규칙 정의 파일 (Analyzer 규칙 제어)
│   └── Plugins/
│       └── Analyzers/
│           ├── ProtoSDCAnalyzer.dll       # [Analyzer] 커스텀 분석기
│           ├── Microsoft.CodeAnalysis.dll # [Dependency] 필수 의존성
│           └── ... (기타 의존성 DLL들)
└── .editorconfig                  # [Config] 네이밍 규칙 및 스타일
```

---

## 3. 적용 규칙 (Rules Specification)

### 3.1 Analyzer 규칙 (Unity 컴파일러 & IDE)
모두 `Assets/_Scripts/` 폴더 내의 코드에만 적용됩니다.

| ID | 레벨 | 규칙 설명 | 근거 (Project Rules) |
| :--- | :--- | :--- | :--- |
| **PRJ001** | **Error** | **Namespace 사용 금지**<br>모든 클래스는 전역 네임스페이스를 사용해야 합니다. | Rule #7.57 |
| **PRJ002** | Warning | **주석 사용 제한**<br>`// TODO`를 제외한 설명 주석은 금지됩니다. (Clean Code) | Rule #7.59 |
| **PRJ003** | Warning | **클래스 비대화 방지**<br>클래스가 300라인을 초과하면 경고가 발생합니다. | Rule #6.47 |
| **PRJ004** | **Error** | **Update 루프 최적화**<br>`Update`, `FixedUpdate` 내에서 `new`(할당) 또는 LINQ 사용 시 에러. | Rule #5.40 |
| **PRJ005** | Warning | **싱글톤 Null 체크 금지**<br>`Core` 제외 레이어에서 `.Instance`에 대한 방어적 널 체크 금지. | Rule #3 |

### 3.2 네이밍 규칙 (.editorconfig)
IDE에서 **Warning (노란줄)**으로 표시되며 리팩토링을 유도합니다.

| 종류 | 규칙 | 예시 |
| :--- | :--- | :--- |
| **Private Fields** | `_` prefix + `camelCase` | `private int _health;` |
| **Public Members** | `PascalCase` | `public int MaxHealth { get; }` |
| **Interfaces** | `I` prefix + `PascalCase` | `public interface IDamageable` |

---

## 4. 유지보수 가이드 (Maintenance)

규칙을 수정하거나 새로운 규칙을 추가해야 할 경우, 다음 절차를 따릅니다.

### 4.1 소스 코드 수정
`d:\Study_Project\Proto SDC\AnalyzerBuild\ProtoSDCAnalyzer.cs` 파일을 열어 로직을 수정합니다.

### 4.2 프로젝트 설정 (Side-by-Side & Bypass Strategy)
이전의 병합(Merge) 방식은 내부 오류(`CS8034`)를 유발하므로 폐기되었습니다.
대신 **"순정 파일 배치 + 의존성 파일 동봉 + IDE 우회 주입"** 방식을 사용합니다.

`AnalyzerBuild/project.xml`은 기본 설정(NuGet 참조)으로 되돌립니다.

### 4.3 빌드 및 배포 절차
**Clean Build Strategy**를 사용하되, 의존성 파일도 함께 배포합니다.

```powershell
# 1. 빌드
dotnet build "AnalyzerBuild/ProtoSDCAnalyzer.csproj" -c Release

# 2. 배포 (Analyzer + 의존성 파일 함께 복사)
Copy-Item "AnalyzerBuild/bin/Release/netstandard2.0/ProtoSDCAnalyzer.dll" -Destination "Assets/Plugins/Analyzers/ProtoSDCAnalyzer.dll" -Force
Copy-Item "AnalyzerBuild/bin/Release/netstandard2.0/System.Collections.Immutable.dll" -Destination "Assets/Plugins/Analyzers/System.Collections.Immutable.dll" -Force
```

### 4.4 Meta 파일 및 IDE 연동 (핵심)
Unity 런타임 크래시를 방지하기 위해, **모든 DLL의 Unity 설정을 끕니다.**

1.  **Meta 설정**: `ProtoSDCAnalyzer.dll`과 `System.Collections.Immutable.dll` 모두:
    - **Any Platform**: Disabled
    - **Editor**: Disabled (중요! 켜면 런타임 크래시)
    - **Validate References**: Unchecked

2.  **IDE 주입 (AnalyzerScopeProcessor)**:
    - Unity가 `.csproj`를 생성할 때 Analyzer 정보를 넣지 않으므로, `Assets/Editor/Tools/AnalyzerScopeProcessor.cs` 스크립트가 이를 **강제로 주입**합니다.
    - 이 방식은 Unity 런타임에는 영향을 주지 않으면서 IDE(Rider/VS)에서만 Analyzer가 동작하게 합니다.

> **주의**: 설정 변경 시 **[Regenerate Project Files]** 버튼을 눌러야 적용됩니다.

```powershell
# 1. 빌드 폴더로 이동 (없으면 프로젝트 루트에서 진행)
cd "d:\Study_Project\Proto SDC"

# 2. .csproj 이름 복구
mv "AnalyzerBuild/project.xml" "AnalyzerBuild/ProtoSDCAnalyzer.csproj" -ErrorAction SilentlyContinue

# 3. 빌드 (Release 모드)
# 주의: AnalyzerBuild/ProtoSDCAnalyzer.csproj 파일이 Unity 내부의 Microsoft.CodeAnalysis.dll을 직접 참조하고 있어야 함.
dotnet build "AnalyzerBuild/ProtoSDCAnalyzer.csproj" -c Release

# 4. 배포 (Side-by-Side)
# Analyzer와 의존성 파일을 함께 복사합니다.
Copy-Item "AnalyzerBuild/bin/Release/netstandard2.0/ProtoSDCAnalyzer.dll" -Destination "Assets/Plugins/Analyzers/ProtoSDCAnalyzer.dll" -Force
Copy-Item "AnalyzerBuild/bin/Release/netstandard2.0/System.Collections.Immutable.dll" -Destination "Assets/Plugins/Analyzers/System.Collections.Immutable.dll" -Force

# 5. 메타 파일 설정 강제 (매우 중요)
# 검증(Validation)과 자동참조(Implicit)를 끄지 않으면 Unity가 '의존성 없음' 에러를 발생시킬 수 있음.
# Unity 에디터에서 [Reimport] 하거나, .meta 파일이 아래 설정인지 확인:
# validateReferences: 0
# isExplicitlyReferenced: 1
# enabled: 0 (Any Platform 포함 모든 플랫폼)

# 6. .csproj 숨기기
mv "AnalyzerBuild/ProtoSDCAnalyzer.csproj" "AnalyzerBuild/project.xml" -ErrorAction SilentlyContinue

# 7. Unity 에디터 리스타트 권장 (캐시 초기화)
```
