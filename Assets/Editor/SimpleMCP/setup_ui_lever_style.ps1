$UnityUrl = "http://127.0.0.1:8090/mcp"

function Call-Unity($action, $data) {
    $payload = @{ action = $action }
    if ($data) { foreach ($key in $data.Keys) { $payload[$key] = $data[$key] } }
    $json = $payload | ConvertTo-Json -Compress
    try { Invoke-RestMethod -Uri $UnityUrl -Method Post -Body $json -ContentType "application/json" } catch { }
}

function Create-Node($name, $parent, $x, $y, $scale=1) {
    Call-Unity "gameobject" @{ name = "create"; target = $name; type = "Button"; parent = $parent }
    Call-Unity "component" @{ name = "set"; target = $name; component = "RectTransform"; property = "anchoredPosition"; value = "$x,$y" }
}

# 1. Clean up & Create Root
Call-Unity "gameobject" @{ name = "create"; target = "SkillTree_LeverStyle"; type = "Canvas" }
Call-Unity "gameobject" @{ name = "create"; target = "Mesh_Root"; type = "Panel"; parent = "SkillTree_LeverStyle" }

# Helper: Create a Circular Cluster of Nodes
function Create-Cluster($centerName, $centerX, $centerY, $nodeCount, $radius, $prefix) {
    # Center Node (The 'Notable' skill)
    Create-Node "Node_${prefix}_Main" "Mesh_Root" $centerX $centerY
    
    # Orbiting Nodes (The 'Minor' skills)
    for ($i = 0; $i -lt $nodeCount; $i++) {
        $angle = ($i / $nodeCount) * 2 * [Math]::PI
        $x = $centerX + [Math]::Cos($angle) * $radius
        $y = $centerY + [Math]::Sin($angle) * $radius
        Create-Node "Node_${prefix}_Minor_$i" "Mesh_Root" $x $y
    }
}

# --- GENERATION ---

# 1. Center Hub (Double Layer Circle)
Create-Cluster "Center" 0 0 8 100 "HUB"

# 2. Quadrant Clusters (Tier 2 - Clustered around axes)
$ClusterDist = 350
# North: Attack Cluster
Create-Cluster "N_Atk_1" 0 $ClusterDist 6 80 "CL_ATK_N"
Create-Cluster "N_Atk_2" 150 ($ClusterDist + 150) 4 60 "CL_ATK_NE"
# East: Eco Cluster
Create-Cluster "E_Eco_1" $ClusterDist 0 6 80 "CL_ECO_E"
# South: Defense Cluster
Create-Cluster "S_Def_1" 0 -$ClusterDist 6 80 "CL_DEF_S"
# West: Utility Cluster
Create-Cluster "W_Util_1" -$ClusterDist 0 6 80 "CL_UTIL_W"

# 3. Synergy Clusters (Tier 3 - Huge Clusters at intersections)
$SynDist = 550
# Diagonal Winners
Create-Cluster "SYN_ATK_ECO" $SynDist $SynDist 8 100 "SYN_POWER_GOLD"
Create-Cluster "SYN_DEF_UTIL" -$SynDist -$SynDist 8 100 "SYN_TANK_SPEED"

Write-Host "Lever Tree STYLE Clustered Layout Complete."
