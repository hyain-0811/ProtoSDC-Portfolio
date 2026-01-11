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

# --- RESET ---
Call-Unity "gameobject" @{ name = "create"; target = "SkillTree_SpecializedHub"; type = "Canvas" }
Call-Unity "gameobject" @{ name = "create"; target = "Root"; type = "Panel"; parent = "SkillTree_SpecializedHub" }

# --- GRID CONFIG ---
$Unit = 80

# 1. المركز (Main Hub - 3x3)
for ($r = -1; $r -le 1; $r++) {
    for ($c = -1; $c -le 1; $c++) {
        $size = if ($r -eq 0 -and $c -eq 0) { "60,60" } else { "45,45" }
        Create-Node "Node_CORE_R${r}_C${c}" "Root" ($c * $Unit) ($r * $Unit) $size
    }
}

# 2. Specialized Hubs (3x3 Clusters with unique 'Overflow')
function Create-SpecialHub($cx, $cy, $name, $overflowDirs) {
    # Hub 3x3
    for ($r = -1; $r -le 1; $r++) {
        for ($c = -1; $c -le 1; $c++) {
            $size = if ($r -eq 0 -and $c -eq 0) { "50,50" } else { "40,40" }
            Create-Node "Node_${name}_R${r}_C${c}" "Root" (($cx+$c)*$Unit) (($cy+$r)*$Unit) $size
        }
    }
    # Overflow Nodes (밖으로 노출되는 노드들)
    foreach ($dir in $overflowDirs) {
        Create-Node "Node_${name}_EXTRA_$dir" "Root" (($cx + $dir[0])*$Unit) (($cy + $dir[1])*$Unit) "40,40"
    }
}

# North Hub (Attack) - Long vertical overflow
Create-SpecialHub 0 5 "ATK" @([int[]](0,2), [int[]](0,3))

# South Hub (Defense) - Wider horizontal base
Create-SpecialHub 0 -5 "DEF" @([int[]](-2,0), [int[]](2,0))

# East Hub (Economy) - Diamond overflow
Create-SpecialHub 5 0 "ECO" @([int[]](2,0))

# West Hub (Utility) - Triangular overflow
Create-SpecialHub -5 0 "UTIL" @([int[]](-2,1), [int[]](-2,-1))

# Synergy Hubs (Diagonal)
Create-SpecialHub 5 5 "SYN_NE" @()
Create-SpecialHub -5 5 "SYN_NW" @()
Create-SpecialHub 5 -5 "SYN_SE" @()
Create-SpecialHub -5 -5 "SYN_SW" @()

# 3. Bridges (The "Intermediate" nodes)
for ($i = 2; $i -le 3; $i++) {
    Create-Node "Bridge_N_$i" "Root" 0 ($i * $Unit) "35,35"
    Create-Node "Bridge_S_$i" "Root" 0 (-$i * $Unit) "35,35"
    Create-Node "Bridge_E_$i" "Root" ($i * $Unit) 0 "35,35"
    Create-Node "Bridge_W_$i" "Root" (-$i * $Unit) 0 "35,35"
}

Write-Host "Evolutionary Specialized Layout Complete."
