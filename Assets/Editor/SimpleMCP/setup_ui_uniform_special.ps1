$UnityUrl = "http://127.0.0.1:8090/mcp"

function Call-Unity($action, $data) {
    $payload = @{ action = $action }
    if ($data) { foreach ($key in $data.Keys) { $payload[$key] = $data[$key] } }
    $json = $payload | ConvertTo-Json -Compress
    try { Invoke-RestMethod -Uri $UnityUrl -Method Post -Body $json -ContentType "application/json" } catch { }
}

function Create-Node($name, $parent, $x, $y) {
    # 사용자 명령: 모든 노드 크기는 40,40으로 절대 통일
    Call-Unity "gameobject" @{ name = "create"; target = $name; type = "Button"; parent = $parent }
    Call-Unity "component" @{ name = "set"; target = $name; component = "RectTransform"; property = "sizeDelta"; value = "40,40" }
    Call-Unity "component" @{ name = "set"; target = $name; component = "RectTransform"; property = "anchoredPosition"; value = "$x,$y" }
}

# --- RESET ---
Call-Unity "gameobject" @{ name = "create"; target = "SkillTree_FinalUniform"; type = "Canvas" }
Call-Unity "gameobject" @{ name = "create"; target = "Root"; type = "Panel"; parent = "SkillTree_FinalUniform" }

# --- CONFIG ---
$Unit = 80

# Helper: Create a 3x3 Hub (All 40x40)
function Create-3x3Hub($gridX, $gridY, $prefix) {
    for ($r = -1; $r -le 1; $r++) {
        for ($c = -1; $c -le 1; $c++) {
            $posX = ($gridX + $c) * $Unit
            $posY = ($gridY + $r) * $Unit
            Create-Node "Node_${prefix}_R${r}_C${c}" "Root" $posX $posY
        }
    }
}

# Helper: Create Bridge Nodes (All 40x40)
function Create-Bridge($startX, $startY, $dirX, $dirY, $length, $prefix) {
    for ($i = 1; $i -le $length; $i++) {
        $posX = ($startX + ($dirX * $i)) * $Unit
        $posY = ($startY + ($dirY * $i)) * $Unit
        Create-Node "Node_Bridge_${prefix}_$i" "Root" $posX $posY
    }
}

# --- GENERATION (9 Cluster System) ---

# 1. 3x3 Clusters (9 Groups)
for ($hr = -1; $hr -le 1; $hr++) {
    for ($hc = -1; $hc -le 1; $hc++) {
        Create-3x3Hub ($hc * 5) ($hr * 5) "HUB_R${hr}_C${hc}"
    }
}

# 2. Bridges (Intermediate Layout)
# Cardinal
Create-Bridge 0 1 0 1 3 "N"
Create-Bridge 0 -1 0 -1 3 "S"
Create-Bridge 1 0 1 0 3 "E"
Create-Bridge -1 0 -1 0 3 "W"
# Diagonal
Create-Bridge 1 1 1 1 3 "NE"
Create-Bridge -1 1 -1 1 3 "NW"

# 3. Overflow Nodes (Exposed nodes for special config)
# North Axis Overflows
Create-Node "Node_Overflow_N1" "Root" 0 (7 * $Unit)
Create-Node "Node_Overflow_N2" "Root" 0 (8 * $Unit)

# Extreme Diagonal Overflows
Create-Node "Node_Overflow_NE" "Root" (7 * $Unit) (7 * $Unit)
Create-Node "Node_Overflow_NW" "Root" (-7 * $Unit) (7 * $Unit)

Write-Host "Uniform Specialized Mesh Layout Complete."
