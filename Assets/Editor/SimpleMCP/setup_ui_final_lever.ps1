$UnityUrl = "http://127.0.0.1:8090/mcp"

function Call-Unity($action, $data) {
    $payload = @{ action = $action }
    if ($data) { foreach ($key in $data.Keys) { $payload[$key] = $data[$key] } }
    $json = $payload | ConvertTo-Json -Compress
    try { Invoke-RestMethod -Uri $UnityUrl -Method Post -Body $json -ContentType "application/json" } catch { }
}

function Create-Node($name, $parent, $x, $y) {
    # 모든 노드 크기를 40,40으로 절대 통일 (사용자 명령 준수)
    Call-Unity "gameobject" @{ name = "create"; target = $name; type = "Button"; parent = $parent }
    Call-Unity "component" @{ name = "set"; target = $name; component = "RectTransform"; property = "sizeDelta"; value = "40,40" }
    Call-Unity "component" @{ name = "set"; target = $name; component = "RectTransform"; property = "anchoredPosition"; value = "$x,$y" }
}

# --- RESET ---
Call-Unity "gameobject" @{ name = "create"; target = "SkillTree_Final_Lever_Mesh"; type = "Canvas" }
Call-Unity "gameobject" @{ name = "create"; target = "Final_Root"; type = "Panel"; parent = "SkillTree_Final_Lever_Mesh" }

# --- CONFIG ---
$Unit = 80

# Helper: Create a 3x3 Hub (All 40x40)
function Create-3x3Hub($gridX, $gridY, $prefix) {
    for ($r = -1; $r -le 1; $r++) {
        for ($c = -1; $c -le 1; $c++) {
            $posX = ($gridX + $c) * $Unit
            $posY = ($gridY + $r) * $Unit
            Create-Node "Node_${prefix}_R${r}_C${c}" "Final_Root" $posX $posY
        }
    }
}

# Helper: Create Bridge Nodes in the 2-cell gaps
function Create-Bridge($startX, $startY, $dirX, $dirY, $length, $prefix) {
    for ($i = 1; $i -le $length; $i++) {
        $posX = ($startX + ($dirX * $i)) * $Unit
        $posY = ($startY + ($dirY * $i)) * $Unit
        Create-Node "Node_Bridge_${prefix}_$i" "Final_Root" $posX $posY
    }
}

# --- GENERATION ---

# 1. 3x3 of 3x3 clusters (Centers at 0, 5 units apart)
for ($hr = -1; $hr -le 1; $hr++) {
    for ($hc = -1; $hc -le 1; $hc++) {
        Create-3x3Hub ($hc * 5) ($hr * 5) "HUB_R${hr}_C${hc}"
    }
}

# 2. 중간 구성 (Bridge nodes in the 2-cell gaps)
# N, S, E, W Axes Bridges
Create-Bridge 0 1 0 1 3 "N"    # Nodes at (0,2), (0,3), (0,4)
Create-Bridge 0 -1 0 -1 3 "S"
Create-Bridge 1 0 1 0 3 "E"
Create-Bridge -1 0 -1 0 3 "W"

# Diagonal Bridges (Mesh connectivity)
Create-Bridge 1 1 1 1 3 "NE"   # Nodes at (2,2), (3,3), (4,4)
Create-Bridge -1 1 -1 1 3 "NW"
Create-Bridge 1 -1 1 -1 3 "SE"
Create-Bridge -1 -1 -1 -1 3 "SW"

# 3. 추가 노출 노드 (Overflow)
# Outer N, S, E, W extremities
Create-Node "Node_Overflow_N" "Final_Root" 0 (7 * $Unit)
Create-Node "Node_Overflow_S" "Final_Root" 0 (-7 * $Unit)
Create-Node "Node_Overflow_E" "Final_Root" (7 * $Unit) 0
Create-Node "Node_Overflow_W" "Final_Root" (-7 * $Unit) 0

Write-Host "The Unified Lever Tree Mesh is Complete."
