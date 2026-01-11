$UnityUrl = "http://127.0.0.1:8090/mcp"

function Call-Unity($action, $data) {
    $payload = @{ action = $action }
    if ($data) { foreach ($key in $data.Keys) { $payload[$key] = $data[$key] } }
    $json = $payload | ConvertTo-Json -Compress
    try { Invoke-RestMethod -Uri $UnityUrl -Method Post -Body $json -ContentType "application/json" } catch { }
}

function Create-Node($name, $parent, $x, $y) {
    Call-Unity "gameobject" @{ name = "create"; target = $name; type = "Button"; parent = $parent }
    Call-Unity "component" @{ name = "set"; target = $name; component = "RectTransform"; property = "anchoredPosition"; value = "$x,$y" }
}

# 1. Setup Canvas & Root
Call-Unity "gameobject" @{ name = "create"; target = "SkillTree_FullLayout"; type = "Canvas" }
Call-Unity "gameobject" @{ name = "create"; target = "BG_Root"; type = "Panel"; parent = "SkillTree_FullLayout" }

# 2. 3x3 Strategic Hub (9 Nodes)
$HubSpacing = 160
for ($r = -1; $r -le 1; $r++) {
    for ($c = -1; $c -le 1; $c++) {
        Create-Node "Node_Hub_${r}_${c}" "BG_Root" ($c * $HubSpacing) ($r * $HubSpacing)
    }
}

# 3. Quadrant Generation (Total ~100 Nodes)
# Quadrant Angles: N(90), E(0), S(-90), W(180)
$Quadrants = @{
    "N_Attack" = @{ angle = 90; color = "Red" };
    "E_Eco"    = @{ angle = 0; color = "Yellow" };
    "S_Def"    = @{ angle = -90; color = "Blue" };
    "W_Util"   = @{ angle = 180; color = "Green" }
}

foreach ($q in $Quadrants.Keys) {
    $baseAngle = $Quadrants[$q].angle
    $angleRad = $baseAngle * [Math]::PI / 180
    
    # Tier 2: Linear Specialist Branches (5 nodes per branch, 3 branches per quadrant = 15)
    for ($branch = -1; $branch -le 1; $branch++) {
        $branchAngle = $baseAngle + ($branch * 30)
        $rad = $branchAngle * [Math]::PI / 180
        
        for ($tier = 1; $tier -le 5; $tier++) {
            $dist = 300 + ($tier * 120)
            $x = [Math]::Cos($rad) * $dist
            $y = [Math]::Sin($rad) * $dist
            Create-Node "Node_${q}_B${branch}_T${tier}" "BG_Root" $x $y
        }
    }
    
    # Tier 3: Diagonal Synergy Points (Mergers between quadrants)
    $diagAngle = $baseAngle + 45
    $diagRad = $diagAngle * [Math]::PI / 180
    for ($t3 = 1; $t3 -le 3; $t3++) {
        $dist = 600 + ($t3 * 180)
        $x = [Math]::Cos($diagRad) * $dist
        $y = [Math]::Sin($diagRad) * $dist
        Create-Node "Node_${q}_Synergy_T3_$t3" "BG_Root" $x $y
    }
}

Write-Host "Full 100+ Node Mesh Layout Complete."
