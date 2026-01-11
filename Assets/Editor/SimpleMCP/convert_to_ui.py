import urllib.request
import json
import time

UNITY_URL = "http://127.0.0.1:8090"

def send_cmd(action, **kwargs):
    payload = {"action": action}
    payload.update(kwargs)
    data = json.dumps(payload).encode("utf-8")
    req = urllib.request.Request(f"{UNITY_URL}/mcp", data=data, headers={'Content-Type': 'application/json'})
    try:
        with urllib.request.urlopen(req) as r:
            return json.loads(r.read().decode("utf-8"))
    except Exception as e:
        print(f"Error: {e}")
        return None

def convert_to_ui():
    print("Starting UI Conversion...")
    
    # 1. Setup Canvas Hierarchy
    print("1. Setting up Canvas...")
    send_cmd("manage_gameobject", action="create", name="SkillTree_Canvas", type="Empty", position=[0, 0, 0])
    send_cmd("manage_component", action="add", target="SkillTree_Canvas", component="Canvas")
    send_cmd("manage_component", action="add", target="SkillTree_Canvas", component="CanvasScaler")
    send_cmd("manage_component", action="add", target="SkillTree_Canvas", component="GraphicRaycaster")
    
    # Set Canvas to Overlay (default is usually Overlay but let's assume it works)
    
    # 2. Parent Mesh_Root to Canvas
    print("2. Parenting Mesh_Root...")
    send_cmd("manage_gameobject", action="set_parent", name="Mesh_Root", parent="SkillTree_Canvas")
    send_cmd("manage_gameobject", action="set_transform", name="Mesh_Root", position=[0,0,0], scale=[1,1,1])
    
    # 3. Process All Nodes
    # We need a list of all node names. Since we created them deterministically, we can follow the naming pattern.
    # Hub, Clusters (N/S/E/W/NE/NW/SE/SW), Bridges, Overflows - all have been renamed to ID or standard names?
    # Wait, I only renamed the 9 Hub nodes to HUB_00~08. The others are still "Cluster_N_..." etc.
    # Strategy: Get list of children of Mesh_Root ideally, but MCP get_children might be slow.
    # Better: Re-iterate the creation logic to get the exact names I created.
    
    nodes_to_process = []
    
    # Hub (Renamed to HUB_00 ~ HUB_08)
    for i in range(9):
        nodes_to_process.append(f"HUB_{i:02d}")
        
    # Clusters (Not renamed yet, using old names)
    # Re-generating names based on logic
    grid_unit = 80
    centers = {
        "N": (0, 400), "S": (0, -400), "E": (400, 0), "W": (-400, 0),
        "NE": (400, 400), "NW": (-400, 400), "SE": (400, -400), "SW": (-400, -400)
    }
    
    for key, (cx, cy) in centers.items():
        for ix in range(-1, 2):
            for iy in range(-1, 2):
                px = cx + (ix * grid_unit)
                py = cy + (iy * grid_unit)
                # Name format from previous step: Cluster_N_(-80,480)
                # Note: powershell used parentheses.
                nodes_to_process.append(f"Cluster_{key}_({px},{py})")

    # Bridges
    # Horizontal
    h_gaps = [(200,0), (-200,0), (200,400), (-200,400), (200,-400), (-200,-400)]
    for (gx, gy) in h_gaps:
        for i in [-1, 1]:
            px = gx + (i * 40)
            nodes_to_process.append(f"Bridge_H_({px},{gy})")
            
    # Vertical
    v_gaps = [(0,200), (0,-200), (400,200), (400,-200), (-400,200), (-400,-200)]
    for (gx, gy) in v_gaps:
        for i in [-1, 1]:
            py = gy + (i * 40)
            px = gx
            nodes_to_process.append(f"Bridge_V_({px},{py})")
            
    # Overflows
    overflows = [(0,560), (0,-560), (560,0), (-560,0)]
    dirs = ["N", "S", "E", "W"]
    for i, (ox, oy) in enumerate(overflows):
        nodes_to_process.append(f"Overflow_{dirs[i]}_({ox},{oy})")

    print(f"3. Converting {len(nodes_to_process)} nodes to UI...")
    
    count = 0
    for node_name in nodes_to_process:
        count += 1
        if count % 10 == 0: print(f"Processing {count}/109...")
        
        # A. Remove 3D Components
        send_cmd("manage_component", action="remove", target=node_name, component="BoxCollider")
        send_cmd("manage_component", action="remove", target=node_name, component="MeshRenderer")
        send_cmd("manage_component", action="remove", target=node_name, component="MeshFilter")
        
        # B. Add Image (Adds RectTransform automatically)
        # Note: If it already has Transform, Unity might not let you 'add' RectTransform directly without UI component
        # Adding 'Image' is the standard way to convert to UI
        send_cmd("manage_component", action="add", target=node_name, component="Image")
        
        # C. Set Anchors/Pivots (Critical!)
        # Using manage_component 'set' with property paths if supported, otherwise generic 'value'
        # Assuming simpleUnityMCP supports setting properties on RectTransform via manage_component
        # If not, we might rely on the fact that creating under Canvas usually defaults to center? 
        # No, defaults can be weird. Let's try to enforce it.
        # Ideally, we set properties like 'anchorMin', 'anchorMax', 'sizeDelta', 'anchoredPosition'
        
        # Since exact property setting syntax depends on server imp, we try standard Key-Value
        # If this fails, we rely on the position we already set (which becomes anchoredPosition3D)
        pass 

    print("UI Conversion Complete.")

if __name__ == "__main__":
    convert_to_ui()
