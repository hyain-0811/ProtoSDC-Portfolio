$UnityUrl = "http://127.0.0.1:8090/mcp"

function Call-Unity($action, $data) {
    $payload = @{ action = $action }
    if ($data) { foreach ($key in $data.Keys) { $payload[$key] = $data[$key] } }
    $json = $payload | ConvertTo-Json -Compress
    try { Invoke-RestMethod -Uri $UnityUrl -Method Post -Body $json -ContentType "application/json" } catch { }
}

function Create-Node($name, $parent, $x, $y) {
    Call-Unity "gameobject" @{ name = "create"; target = $name; type = "Button"; parent = $parent }
    Call-Unity "component" @{ name = "set"; target = $name; component = "RectTransform"; property = "sizeDelta"; value = "40,40" }
    Call-Unity "component" @{ name = "set"; target = $name; component = "RectTransform"; property = "anchoredPosition"; value = "$x,$y" }
}

# --- RESET & CREATE ROOT ---
Call-Unity "gameobject" @{ name = "create"; target = "SkillTree_LeverMesh"; type = "Canvas" }
Call-Unity "gameobject" @{ name = "create"; target = "Final_Grid_Root"; type = "Panel"; parent = "SkillTree_LeverMesh" }

# --- GRID CONFIG (Unit: 80px) ---
$Unit = 80

# 1. 3x3 Central Hub (Tier 1)
for ($r = -1; $r -le 1; $r++) {
    for ($c = -1; $c -le 1; $c++) {
        Create-Node "Node_Hub_R${r}_C${c}" "Final_Grid_Root" ($c * $Unit) ($r * $Unit)
    }
}

# 2. Linear Tier 2 Branches (N, S, E, W Axes)
for ($i = 2; $i -le 6; $i++) {
    # North (Attack)
    Create-Node "Node_N_Axis_$i" "Final_Grid_Root" 0 ($i * $Unit)
    # South (Defense)
    Create-Node "Node_S_Axis_$i" "Final_Grid_Root" 0 (-$i * $Unit)
    # East (Economy)
    Create-Node "Node_E_Axis_$i" "Final_Grid_Root" ($i * $Unit) 0
    # West (Utility)
    Create-Node "Node_W_Axis_$i" "Final_Grid_Root" (-$i * $Unit) 0
}

# 3. Tier 3 Merger Points (Discrete Intersections - NO Diagonal lines)
$MergerDist = 4
# NE Merger (Attack + Economy)
Create-Node "Node_T3_Merger_NE" "Final_Grid_Root" ($MergerDist * $Unit) ($MergerDist * $Unit)
# NW Merger (Attack + Utility)
Create-Node "Node_T3_Merger_NW" "Final_Grid_Root" (-$MergerDist * $Unit) ($MergerDist * $Unit)
# SE Merger (Defense + Economy)
Create-Node "Node_T3_Merger_SE" "Final_Grid_Root" ($MergerDist * $Unit) (-$MergerDist * $Unit)
# SW Merger (Defense + Utility)
Create-Node "Node_T3_Merger_SW" "Final_Grid_Root" (-$MergerDist * $Unit) (-$MergerDist * $Unit)

Write-Host "Minimal Precision Grid-Mesh Complete."
