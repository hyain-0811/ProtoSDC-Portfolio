---
description: HTML/CSS 디자인을 Unity UI로 변환하는 검증된 워크플로우 (PowerShell 기반)
---

# HTML to Unity UI Import Workflow

이 워크플로우는 브라우저상의 HTML 디자인을 Unity Scene의 uGUI로 정확하게 변환하기 위한 절차입니다.
SimpleMCP의 제약 사항(앵커 수정 금지)과 Unity UI의 표준 구조(Button + Text Child)를 준수합니다.

## 1. 사전 준비 (Prerequisites)
- **Unity Editor**: 실행 중이어야 함.
- **SimpleMCPServer**: 실행 중이어야 함 (`Tools > Proto SDC > Debug > SimpleMCP > Toggle Server`).
- **PowerShell**: 스크립트 실행 환경.

## 2. 좌표계 변환 로직 (Coordinate Conversion)
Unity UI는 기본적으로 **Center Anchor (0.5, 0.5)**를 사용하며, SimpleMCP는 AI 오작동 방지를 위해 Anchor 변경을 차단합니다.
따라서 브라우저의 **Top-Left (0, 0)** 좌표를 **Center-Relative** 좌표로 변환해야 합니다.

**공식:**
```powershell
Unity_X = Input_X + (Width / 2) - (Screen_Width / 2)
Unity_Y = (Screen_Height / 2) - (Input_Y + (Height / 2))
```
- `Input_X/Y`: 브라우저상 절대 좌표
- `Screen_Width/Height`: 디자인 원본 해상도 (예: 1454x920)

## 3. 에셋 처리 로직 (Asset Handling)
SimpleMCP는 파일 경로를 통한 직접 할당을 지원하지 않으므로, 다음 단계를 따릅니다.

1.  **다운로드**: `Invoke-WebRequest`로 `Assets/DownloadedImages`에 이미지 저장.
2.  **새로고침**: `action="editor", name="refresh"`로 AssetDatabase 갱신.
3.  **할당**: `action="component", name="set_asset_ref"`를 사용하여 에셋 경로(`path`)로 스프라이트 할당.

## 4. 계층 구조 및 컴포넌트 처리 (Hierarchy & Components)

### 4.1 루트 컨테이너 (Main Container)
- 모든 UI 요소는 `Canvas` 직속이 아닌, `Main_Container` (Panel, Full-Stretch) 아래에 위치해야 상대 좌표 계산이 정확합니다.

### 4.2 버튼 구조 (Button Structure)
- Unity 버튼 생성 시 `Text (TMP)` 자식 오브젝트가 자동 생성됩니다.
- **절대 새로 생성하지 말 것.** (중복 발생)
- `Get_Children`으로 자식 이름을 조회한 후, 해당 오브젝트를 `Rename`하고 속성을 수정해야 합니다.

## 5. 실행 스크립트 예시 (PowerShell)

```powershell
# 이미지 참조 설정 예시
Send-SimpleMCP -Action "component" -Payload @{
    name="set_asset_ref"; 
    target="OBJ_NAME"; 
    component="Image"; 
    property="sprite"; 
    path="Assets/DownloadedImages/img.png"
}

# 텍스트 자식 찾기 예시
$Children = Send-SimpleMCP -Action "gameobject" -Payload @{name="get_children"; target="MyButton"}
foreach ($child in $Children.children) {
    if ($child -match "Text") {
        # 기존 자식 수정
    }
}
```

## 6. 검증 (Verification)
- 실행 후 Unity Hierarchy에서:
    1.  `RectTransform`의 Anchor가 벌어지지 않고(Center 유지), Position으로만 배치되었는지 확인.
    2.  `Image` 컴포넌트에 스프라이트가 정상적으로 들어갔는지 확인.
    3.  Button 아래에 Text 오브젝트가 **하나만** 존재하는지 확인.
