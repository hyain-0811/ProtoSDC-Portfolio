$UnityUrl = "http://127.0.0.1:8090/mcp"

function Call-Unity($action, $data) {
    $payload = @{ action = $action }
    if ($data) {
        foreach ($key in $data.Keys) {
            $payload[$key] = $data[$key]
        }
    }
    $json = $payload | ConvertTo-Json -Compress
    try {
        Invoke-RestMethod -Uri $UnityUrl -Method Post -Body $json -ContentType "application/json"
    } catch {
        Write-Host "Error: $($_.Exception.Message)"
    }
}

function Create-Node($name, $parent, $x, $y) {
    Write-Host "Creating Node: $name at ($x, $y)"
    # 1. Create GameObject
    Call-Unity "gameobject" @{ name = "create"; target = $name; type = "Button"; parent = $parent }
    # 2. Set Anchored Position (Center anchor is default in CreateButton logic)
    Call-Unity "component" @{ name = "set"; target = $name; component = "RectTransform"; property = "anchoredPosition"; value = "$x,$y" }
}

# --- Main Logic ---

# 1. Create Canvas
Write-Host "Setting up Skill Tree UI..."
Call-Unity "gameobject" @{ name = "create"; target = "SkillTree_Canvas"; type = "Canvas" }

# 2. Create Background
Call-Unity "gameobject" @{ name = "create"; target = "BG_Panel"; type = "Panel"; parent = "SkillTree_Canvas" }

# 3. 3x3 Hub (Spacing 160)
$Spacing = 160
for ($row = -1; $row -le 1; $row++) {
    for ($col = -1; $col -le 1; $col++) {
        $x = $col * $Spacing
        $y = $row * $Spacing
        Create-Node "Node_Hub_R${row}_C${col}" "BG_Panel" $x $y
    }
}

# 4. T2 Branches (North, South, East, West)
Create-Node "Node_T2_Attack_Main" "BG_Panel" 0 350
Create-Node "Node_T2_Defense_Main" "BG_Panel" 0 -350
Create-Node "Node_T2_Util_Main" "BG_Panel" -350 0
Create-Node "Node_T2_Econ_Main" "BG_Panel" 350 0

# 5. T3 Synergy (Diagonal)
Create-Node "Node_T3_Super_Offense" "BG_Panel" 300 300
Create-Node "Node_T3_Super_Defense" "BG_Panel" -300 -300

Write-Host "Skill Tree UI Layout Complete."
