import json
import urllib.request
import urllib.error

UNITY_URL = "http://127.0.0.1:8090/mcp"

def call_unity(action, **kwargs):
    try:
        payload = {"action": action}
        payload.update(kwargs)
        data = json.dumps(payload).encode("utf-8")
        req = urllib.request.Request(UNITY_URL, data=data, headers={'Content-Type': 'application/json'})
        with urllib.request.urlopen(req, timeout=10) as r:
            res_body = r.read().decode("utf-8")
            return json.loads(res_body)
    except Exception as e:
        print(f"Error: {str(e)}")
        return None

def create_node(name, parent, x, y):
    # 모든 노드는 40,40 고정 (사용자 명령)
    call_unity("gameobject", name="create", target=name, type="Button", parent=parent)
    call_unity("component", name="set", target=name, component="RectTransform", property="sizeDelta", value="40,40")
    call_unity("component", name="set", target=name, component="RectTransform", property="anchoredPosition", value=f"{x},{y}")

# --- START ---
print("Creating Final Lever Tree Mesh via Python...")

# Reset/Create Root
call_unity("gameobject", name="create", target="SkillTree_Python_Final", type="Canvas")
call_unity("gameobject", name="create", target="Grid_Root", type="Panel", parent="SkillTree_Python_Final")

UNIT = 80

# 1. Clusters (3x3 of 3x3)
for hr in range(-1, 2):
    for hc in range(-1, 2):
        prefix = f"HUB_R{hr}_C{hc}"
        cluster_cx = hc * 5
        cluster_cy = hr * 5
        for r in range(-1, 2):
            for c in range(-1, 2):
                px = (cluster_cx + c) * UNIT
                py = (cluster_cy + r) * UNIT
                create_node(f"Node_{prefix}_R{r}_C{c}", "Grid_Root", px, py)

# 2. Bridges (Intermediate 2-node bridges in 2-cell gaps)
def create_bridge(sx, sy, dx, dy, length, name):
    for i in range(1, length + 1):
        px = (sx + dx * i) * UNIT
        py = (sy + dy * i) * UNIT
        create_node(f"Node_Bridge_{name}_{i}", "Grid_Root", px, py)

# Cardinal Bridges (between clusters)
create_bridge(0, 1, 0, 1, 2, "N")  # Gap at (0,2), (0,3)
create_bridge(0, -1, 0, -1, 2, "S")
create_bridge(1, 0, 1, 0, 2, "E")
create_bridge(-1, 0, -1, 0, 2, "W")

# 3. Overflow Extensions
create_node("Node_Overflow_N", "Grid_Root", 0, 7 * UNIT)
create_node("Node_Overflow_S", "Grid_Root", 0, -7 * UNIT)
create_node("Node_Overflow_E", "Grid_Root", 7 * UNIT, 0)
create_node("Node_Overflow_W", "Grid_Root", -7 * UNIT, 0)

print("Final Lever Tree Layout Complete (All Nodes 40x40).")
