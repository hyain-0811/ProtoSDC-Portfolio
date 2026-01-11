function Send-UnityCommand($payload) {
    $json = $payload | ConvertTo-Json -Compress
    Invoke-RestMethod -Uri "http://127.0.0.1:8090/" -Method Post -Body $json -ContentType "application/json"
}

# 1. Setup Canvas and Background
Send-UnityCommand @{ action="gameobject"; name="create"; target="SkillTree_Canvas"; type="Empty" }
Send-UnityCommand @{ action="component"; target="SkillTree_Canvas"; action="add"; component="Canvas" }
Send-UnityCommand @{ action="gameobject"; name="create"; target="Background"; parent="SkillTree_Canvas"; type="Empty" }
Send-UnityCommand @{ action="gameobject"; name="create"; target="Mesh_Root"; parent="SkillTree_Canvas"; type="Empty" }

$gridUnit = 80
$nodeSize = 40
$clusterCenters = @(
    @{ x=0; y=0 },    # Hub
    @{ x=0; y=400 },  # N
    @{ x=0; y=-400 }, # S
    @{ x=400; y=0 },  # E
    @{ x=-400; y=0 }, # W
    @{ x=400; y=400 }, # NE
    @{ x=-400; y=400 },# NW
    @{ x=400; y=-400 },# SE
    @{ x=-400; y=-400 }# SW
)

# 2. Generate 9 Clusters (3x3 each)
foreach ($c in $clusterCenters) {
    for ($ix = -1; $ix -le 1; $ix++) {
        for ($iy = -1; $iy -le 1; $iy++) {
            $px = $c.x + ($ix * $gridUnit)
            $py = $c.y + ($iy * $gridUnit)
            $name = "Node_($px,$py)"
            Send-UnityCommand @{ 
                action="gameobject"; name="create"; target=$name; parent="Mesh_Root"; 
                position=@($px, $py, 0); scale=@($nodeSize, $nodeSize, 1) 
            }
        }
    }
}

# 3. Generate Bridges (2 nodes in gaps)
# Horizontal bridges
$horizGaps = @(
    @{ x=200; y=0 }, @{ x=-200; y=0 },   # E/W from Hub
    @{ x=200; y=400 }, @{ x=-200; y=400 }, # NE/NW
    @{ x=200; y=-400 }, @{ x=-200; y=-400 }# SE/SW
)
foreach ($g in $horizGaps) {
    for ($i = -1; $i -le 1; $i += 2) {
        $px = $g.x + ($i * 40)
        $py = $g.y
        $name = "Bridge_H_($px,$py)"
        Send-UnityCommand @{ action="gameobject"; name="create"; target=$name; parent="Mesh_Root"; position=@($px, $py, 0); scale=@($nodeSize, $nodeSize, 1) }
    }
}

# Vertical bridges
$vertGaps = @(
    @{ x=0; y=200 }, @{ x=0; y=-200 },   # N/S from Hub
    @{ x=400; y=200 }, @{ x=400; y=-200 }, # NE/SE
    @{ x=-400; y=200 }, @{ x=-400; y=-200 }# NW/SW
)
foreach ($g in $vertGaps) {
    for ($i = -1; $i -le 1; $i += 2) {
        $px = $g.x
        $py = $g.y + ($i * 40)
        $name = "Bridge_V_($px,$py)"
        Send-UnityCommand @{ action="gameobject"; name="create"; target=$name; parent="Mesh_Root"; position=@($px, $py, 0); scale=@($nodeSize, $nodeSize, 1) }
    }
}

# 4. Overflow Nodes (T4)
$overflows = @(
    @{ x=0; y=560 }, @{ x=0; y=-560 }, @{ x=560; y=0 }, @{ x=-560; y=0 }
)
foreach ($o in $overflows) {
    $name = "Overflow_($($o.x),$($o.y))"
    Send-UnityCommand @{ action="gameobject"; name="create"; target=$name; parent="Mesh_Root"; position=@($o.x, $o.y, 0); scale=@($nodeSize, $nodeSize, 1) }
}

Write-Host "Lever Tree Generation Complete."
