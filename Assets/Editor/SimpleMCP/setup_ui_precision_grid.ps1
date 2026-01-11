$UnityUrl = "http://127.0.0.1:8090/mcp"

function Call-Unity($action, $data) {
    $payload = @{ action = $action }
    if ($data) { foreach ($key in $data.Keys) { $payload[$key] = $data[$key] } }
    $json = $payload | ConvertTo-Json -Compress
    try { Invoke-RestMethod -Uri $UnityUrl -Method Post -Body $json -ContentType "application/json" } catch { }
}

function Create-Node($name, $parent, $x, $y) {
    # 1. Create Button
    Call-Unity "gameobject" @{ name = "create"; target = $name; type = "Button"; parent = $parent }
    # 2. Set Size (Reference image nodes are small and square)
    Call-Unity "component" @{ name = "set"; target = $name; component = "RectTransform"; property = "sizeDelta"; value = "40,40" }
    # 3. Set Position (Relative to Center Anchor)
    Call-Unity "component" @{ name = "set"; target = $name; component = "RectTransform"; property = "anchoredPosition"; value = "$x,$y" }
}

# --- RESET & CREATE ROOT ---
Call-Unity "gameobject" @{ name = "create"; target = "SkillTree_FinalGrid"; type = "Canvas" }
Call-Unity "gameobject" @{ name = "create"; target = "GridRoot"; type = "Panel"; parent = "SkillTree_FinalGrid" }

# --- GRID CONFIG ---
$CellSize = 80  # 80px 정밀 격자

# 1. المركز (3x3 Hub)
for ($r = -1; $r -le 1; $r++) {
    for ($c = -1; $c -le 1; $c++) {
        Create-Node "Node_Hub_${r}_${c}" "GridRoot" ($c * $CellSize) ($r * $CellSize)
    }
}

# 2. Branches (North, South, East, West - Length 8 nodes each)
$BranchLength = 8
for ($i = 2; $i -le $BranchLength; $i++) {
    # North Axis
    Create-Node "Node_N_Axis_$i" "GridRoot" 0 ($i * $CellSize)
    # South Axis
    Create-Node "Node_S_Axis_$i" "GridRoot" 0 (-$i * $CellSize)
    # East Axis
    Create-Node "Node_E_Axis_$i" "GridRoot" ($i * $CellSize) 0
    # West Axis
    Create-Node "Node_W_Axis_$i" "GridRoot" (-$i * $CellSize) 0
}

# 3. Mesh Connectivity (Side steps and Diagonal Mergers)
# Adding "Outer Rings" to create the web effect
for ($dist = 3; $dist -le 6; $dist++) {
    $pos = $dist * $CellSize
    # Diagonal mergers (T3 areas)
    Create-Node "Node_Diag_NE_$dist" "GridRoot" $pos $pos
    Create-Node "Node_Diag_NW_$dist" "GridRoot" -$pos $pos
    Create-Node "Node_Diag_SE_$dist" "GridRoot" $pos -$pos
    Create-Node "Node_Diag_SW_$dist" "GridRoot" -$pos -$pos
    
    # Square connections between axes
    Create-Node "Node_Bridge_N_$dist" "GridRoot" ($CellSize * 2) $pos
    Create-Node "Node_Bridge_N2_$dist" "GridRoot" (-$CellSize * 2) $pos
    Create-Node "Node_Bridge_S_$dist" "GridRoot" ($CellSize * 2) -$pos
}

Write-Host "Precision Grid-Mesh Layout Created."
