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
Call-Unity "gameobject" @{ name = "create"; target = "SkillTree_FractalHub"; type = "Canvas" }
Call-Unity "gameobject" @{ name = "create"; target = "Fractal_Grid_Root"; type = "Panel"; parent = "SkillTree_FractalHub" }

# --- GRID CONFIG ---
$Unit = 80

# 1. Helper: Create a 3x3 Hub at a logical grid center (cx, cy)
function Create-3x3Hub($centerX, $centerY, $prefix, $isSpecial=$false) {
    $size = if ($isSpecial) { "60,60" } else { "40,40" }
    for ($r = -1; $r -le 1; $r++) {
        for ($c = -1; $c -le 1; $c++) {
            $nodeSize = if ($r -eq 0 -and $c -eq 0) { "60,60" } else { "40,40" }
            $x = ($centerX + $c) * $Unit
            $y = ($centerY + $r) * $Unit
            Create-Node "Node_${prefix}_R${r}_C${c}" "Fractal_Grid_Root" $x $y $nodeSize
        }
    }
}

# --- GENERATION ---

# 1. Main Hub (Center: 0, 0)
Create-3x3Hub 0 0 "CENTER"

# 2. Specialty Hubs (Axial: Gap 2 -> Center at 4)
# North (Attack)
Create-3x3Hub 0 5 "ATK_N" $true
# South (Defense)
Create-3x3Hub 0 -5 "DEF_S" $true
# East (Economy)
Create-3x3Hub 5 0 "ECO_E" $true
# West (Utility)
Create-3x3Hub -5 0 "UTIL_W" $true

# 3. Synergy Hubs (Diagonal: Center at 5, 5)
Create-3x3Hub 5 5 "SYN_NE" $true
Create-3x3Hub -5 5 "SYN_NW" $true
Create-3x3Hub 5 -5 "SYN_SE" $true
Create-3x3Hub -5 -5 "SYN_SW" $true

Write-Host "Fractal Hub Grid-Mesh Layout Complete."
