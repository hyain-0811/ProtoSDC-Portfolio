$UnityUrl = "http://127.0.0.1:8090/mcp"

function Call-Unity($action, $data) {
    $payload = @{ action = $action }
    if ($data) { foreach ($key in $data.Keys) { $payload[$key] = $data[$key] } }
    $json = $payload | ConvertTo-Json -Compress
    try { Invoke-RestMethod -Uri $UnityUrl -Method Post -Body $json -ContentType "application/json" } catch { }
}

function Create-Node($name, $parent, $x, $y) {
    # 모든 노드를 40,40으로 통일 (사용자 피드백 반영)
    Call-Unity "gameobject" @{ name = "create"; target = $name; type = "Button"; parent = $parent }
    Call-Unity "component" @{ name = "set"; target = $name; component = "RectTransform"; property = "sizeDelta"; value = "40,40" }
    Call-Unity "component" @{ name = "set"; target = $name; component = "RectTransform"; property = "anchoredPosition"; value = "$x,$y" }
}

# --- RESET & CREATE ROOT ---
Call-Unity "gameobject" @{ name = "create"; target = "SkillTree_UniformHub"; type = "Canvas" }
Call-Unity "gameobject" @{ name = "create"; target = "Uniform_Grid_Root"; type = "Panel"; parent = "SkillTree_UniformHub" }

# --- CONFIG ---
$Unit = 80

# Helper: Create a 3x3 Hub (Uniform size)
function Create-3x3Hub($gridX, $gridY, $prefix) {
    for ($r = -1; $r -le 1; $r++) {
        for ($c = -1; $c -le 1; $c++) {
            $posX = ($gridX + $c) * $Unit
            $posY = ($gridY + $r) * $Unit
            Create-Node "Node_${prefix}_R${r}_C${c}" "Uniform_Grid_Root" $posX $posY
        }
    }
}

# Helper: Create Bridge Nodes (Uniform size)
function Create-Bridge($startX, $startY, $dirX, $dirY, $length, $prefix) {
    for ($i = 1; $i -le $length; $i++) {
        $posX = ($startX + ($dirX * $i)) * $Unit
        $posY = ($startY + ($dirY * $i)) * $Unit
        Create-Node "Node_Bridge_${prefix}_$i" "Uniform_Grid_Root" $posX $posY
    }
}

# --- GENERATION ---

# 1. 3x3 clusters of 3x3 hubs (Gap 2 units center to center is 5)
for ($hr = -1; $hr -le 1; $hr++) {
    for ($hc = -1; $hc -le 1; $hc++) {
        $hName = "HUB_R${hr}_C${hc}"
        Create-3x3Hub ($hc * 5) ($hr * 5) $hName
        
        # 2. Bridge connections (Between Main and Axes)
        if ($hc -eq 0 -and $hr -eq 0) {
            Create-Bridge 0 1 0 1 3 "N"
            Create-Bridge 0 -1 0 -1 3 "S"
            Create-Bridge 1 0 1 0 3 "E"
            Create-Bridge -1 0 -1 0 3 "W"
        }
    }
}

# 3. Overflow nodes (Outer exposure)
Create-Node "Node_Overflow_N" "Uniform_Grid_Root" 0 (7 * $Unit)
Create-Node "Node_Overflow_S" "Uniform_Grid_Root" 0 (-7 * $Unit)
Create-Node "Node_Overflow_E" "Uniform_Grid_Root" (7 * $Unit) 0
Create-Node "Node_Overflow_W" "Uniform_Grid_Root" (-7 * $Unit) 0

Write-Host "Uniform Super-Hub Layout Complete."
