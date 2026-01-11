import json
import httpx

UNITY_URL = "http://127.0.0.1:8090/mcp"

def call_unity(action, **kwargs):
    try:
        payload = {"action": action}
        payload.update(kwargs)
        r = httpx.post(UNITY_URL, json=payload, timeout=5.0)
        return r.json()
    except Exception as e:
        return {"error": str(e)}

def create_node(name, parent, x, y):
    print(f"Creating {name} at ({x}, {y})...")
    # Create object
    call_unity("gameobject", name="create", target=name, type="Button", parent=parent)
    # Set position (Relative to parent center)
    call_unity("component", action="set", target=name, component="RectTransform", property="anchoredPosition", value=f"{x},{y}")

def main():
    # 1. Canvas
    res = call_unity("gameobject", name="create", target="SkillTreeCanvas", type="Canvas")
    print("Canvas:", res)
    
    # 2. Add GraphicRaycaster and CanvasScaler if missing (Canvas creation usually adds them)
    
    # 3. Background
    res = call_unity("gameobject", name="create", target="ST_Background", type="Panel", parent="SkillTreeCanvas")
    print("Background:", res)
    
    # 4. 3x3 Hub Nodes (Offset: 150)
    spacing = 150
    for row in range(-1, 2):
        for col in range(-1, 2):
            node_name = f"Node_Hub_{col}_{row}"
            x = col * spacing
            y = row * spacing
            create_node(node_name, "ST_Background", x, y)
            
    # 5. T2 Branches (Offset: 300)
    branches = [
        ("ATK_Branch", 0, 300),
        ("DEF_Branch", 0, -300),
        ("UTIL_Branch", -300, 0),
        ("ECON_Branch", 300, 0)
    ]
    for b_name, x, y in branches:
        create_node(f"Node_{b_name}", "ST_Background", x, y)

    print("UI Placement Complete.")

if __name__ == "__main__":
    main()
