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
Call-Unity "gameobject" @{ name = "create"; target = "SkillTree_LeverFinal"; type = "Canvas" }
Call-Unity "gameobject" @{ name = "create"; target = "FinalRoot"; type = "Panel"; parent = "SkillTree_LeverFinal" }

# --- CONFIG ---
$Unit = 80

# Helper: Create a 3x3 Hub with Hierarchy
function Create-3x3Hub($gridX, $gridY, $prefix) {
    for ($r = -1; $r -le 1; $r++) {
        for ($c = -1; $c -le 1; $c++) {
            # Size Hierarchy (Restore as per user feedback)
            $size = "40,40"
            if ($r -eq 0 -and $c -eq 0) { $size = "60,60" } # Hub Center
            if ($gridX -eq 0 -and $gridY -eq 0 -and $r -eq 0 -and $c -eq 0) { $size = "80,80" } # Tree Core
            
            $posX = ($gridX + $c) * $Unit
            $posY = ($gridY + $r) * $Unit
            Create-Node "Node_${prefix}_R${r}_C${c}" "FinalRoot" $posX $posY $size
        }
    }
}

# Helper: Create Bridge Nodes between clusters
function Create-Bridge($startX, $startY, $dirX, $dirY, $length, $prefix) {
    for ($i = 1; $i -le $length; $i++) {
        $posX = ($startX + ($dirX * $i)) * $Unit
        $posY = ($startY + ($dirY * $i)) * $Unit
        Create-Node "Node_Bridge_${prefix}_$i" "FinalRoot" $posX $posY "30,30"
    }
}

# --- GENERATION (9 Cluster System) ---

# 1. 3x3 Clusters (Center, N, S, E, W, NE, NW, SE, SW)
for ($hr = -1; $hr -le 1; $hr++) {
    for ($hc = -1; $hc -le 1; $hc++) {
        Create-3x3Hub ($hc * 5) ($hr * 5) "HUB_R${hr}_C${hc}"
    }
}

# 2. Strategic Bridges (Filling the 2-cell gaps)
# Cardinal Bridges
Create-Bridge 0 1 0 1 3 "N"
Create-Bridge 0 -1 0 -1 3 "S"
Create-Bridge 1 0 1 0 3 "E"
Create-Bridge -1 0 -1 0 3 "W"

# Diagonal Bridges (Connecting the mesh)
Create-Bridge 1 1 1 1 3 "NE"
Create-Bridge -1 1 -1 1 3 "NW"
Create-Bridge 1 -1 1 -1 3 "SE"
Create-Bridge -1 -1 -1 -1 3 "SW"

# 3. Overflow Nodes (노출된 특수 노드들)
Create-Node "Node_Overflow_N" "FinalRoot" 0 (7 * $Unit) "55,55"
Create-Node "Node_Overflow_S" "FinalRoot" 0 (-7 * $Unit) "55,55"
Create-Node "Node_Overflow_E" "FinalRoot" (7 * $Unit) 0 "55,55"
Create-Node "Node_Overflow_W" "FinalRoot" (-7 * $Unit) 0 "55,55"
# Diagonal Overflow
Create-Node "Node_Overflow_NE" "FinalRoot" (7 * $Unit) (7 * $Unit) "55,55"
Create-Node "Node_Overflow_NW" "FinalRoot" (-7 * $Unit) (7 * $Unit) "55,55"

Write-Host "The Final Lever Tree Mesh is Complete."
