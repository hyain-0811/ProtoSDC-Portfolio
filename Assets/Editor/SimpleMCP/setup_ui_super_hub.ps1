$UnityUrl = "http://127.0.0.1:8090/mcp"

function Call-Unity($action, $data) {
    $payload = @{ action = $action }
    if ($data) { foreach ($key in $data.Keys) { $payload[$key] = $data[$key] } }
    $json = $payload | ConvertTo-Json -Compress
    try { Invoke-RestMethod -Uri $UnityUrl -Method Post -Body $json -ContentType "application/json" } catch { }
}

function Create-Node($name, $parent, $x, $y, $size="40,40") {
    Call-Unity "gameobject" @{ name = "create"; target = $name; type = "Button"; parent = $parent }
    Call-Unity "component" @{ name = "set"; target = $name; component = "RectTransform"; property = "sizeDelta"; value = $size }
    Call-Unity "component" @{ name = "set"; target = $name; component = "RectTransform"; property = "anchoredPosition"; value = "$x,$y" }
}

# --- RESET & CREATE ROOT ---
Call-Unity "gameobject" @{ name = "create"; target = "SkillTree_SuperHub"; type = "Canvas" }
Call-Unity "gameobject" @{ name = "create"; target = "SuperHub_Grid_Root"; type = "Panel"; parent = "SkillTree_SuperHub" }

# --- CONFIG ---
$Unit = 80

# Helper: Create a 3x3 Hub
function Create-3x3Hub($gridX, $gridY, $prefix) {
    for ($r = -1; $r -le 1; $r++) {
        for ($c = -1; $c -le 1; $c++) {
            $nodeSize = if ($r -eq 0 -and $c -eq 0) { "60,60" } else { "40,40" }
            if ($gridX -eq 0 -and $gridY -eq 0 -and $r -eq 0 -and $c -eq 0) { $nodeSize = "80,80" } # Real Core
            
            $posX = ($gridX + $c) * $Unit
            $posY = ($gridY + $r) * $Unit
            Create-Node "Node_${prefix}_R${r}_C${c}" "SuperHub_Grid_Root" $posX $posY $nodeSize
        }
    }
}

# Helper: Create Bridge Nodes between hubs
function Create-Bridge($startX, $startY, $dirX, $dirY, $length, $prefix) {
    for ($i = 1; $i -le $length; $i++) {
        $posX = ($startX + ($dirX * $i)) * $Unit
        $posY = ($startY + ($dirY * $i)) * $Unit
        Create-Node "Node_Bridge_${prefix}_$i" "SuperHub_Grid_Root" $posX $posY "30,30"
    }
}

# --- GENERATION ---

# 1. 3x3 of 3x3 Hubs (Centers: 0, ±5)
for ($hr = -1; $hr -le 1; $hr++) {
    for ($hc = -1; $hc -le 1; $hc++) {
        $hName = "HUB_R${hr}_C${hc}"
        Create-3x3Hub ($hc * 5) ($hr * 5) $hName
        
        # 2. 중간 구성 (Bridges from Center to axes, and between axes)
        # Vertical Bridges
        if ($hc -eq 0 -and $hr -eq 0) {
            Create-Bridge 0 1 0 1 3 "N_Axis"
            Create-Bridge 0 -1 0 -1 3 "S_Axis"
            Create-Bridge 1 0 1 0 3 "E_Axis"
            Create-Bridge -1 0 -1 0 3 "W_Axis"
        }
    }
}

# 3. 추가 노출 노드 (Overflow nodes sticking out)
# North end
Create-Node "Node_Overflow_N" "SuperHub_Grid_Root" 0 (7 * $Unit) "50,50"
# South end
Create-Node "Node_Overflow_S" "SuperHub_Grid_Root" 0 (-7 * $Unit) "50,50"
# East end
Create-Node "Node_Overflow_E" "SuperHub_Grid_Root" (7 * $Unit) 0 "50,50"
# West end
Create-Node "Node_Overflow_W" "SuperHub_Grid_Root" (-7 * $Unit) 0 "50,50"

Write-Host "Super Hub (3x3 of 3x3s) Layout Complete."
