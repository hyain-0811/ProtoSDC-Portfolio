"""
============================================================================
SimpleMCP Python Server - MCP Bridge for Antigravity
============================================================================

[아키텍처]
Antigravity <--stdio--> 이 파일 <--HTTP:8090--> Unity (SimpleMCPServer.cs)
이 파일은 파라미터 전달만 담당, 실제 로직은 Unity C#에서 처리

[역할]
- MCP 프로토콜 (JSON-RPC) 처리
- Antigravity와 stdio 통신
- Unity HTTP 서버로 요청 전달

[수정 필요한 경우]
- 새 도구 추가시: TOOLS 배열에 추가 + handle 함수에 분기 추가
- 기존 도구 파라미터 추가시: inputSchema 수정 + call_unity 호출 수정
- 기존 action만 추가시: 수정 불필요 (Unity C#만 수정)

[TOOLS 정의]
- name: 도구 이름 (AI가 호출시 사용)
- description: action 목록 나열 (AI가 도구 선택시 참고)
- inputSchema: 파라미터 정의

[주의사항]
- Windows에서 stdout을 binary 모드로 설정 (CRLF 방지)
- JSON 출력시 ensure_ascii=False, separators 사용
============================================================================
"""
import sys
import os
import json
import httpx

if sys.platform == "win32":
    import msvcrt
    msvcrt.setmode(sys.stdout.fileno(), os.O_BINARY)
    msvcrt.setmode(sys.stdin.fileno(), os.O_BINARY)

UNITY_URL = "http://127.0.0.1:8090"

TOOLS = [
    {"name": "manage_gameobject", "description": "GameObject: get/create/delete/rename/set_active/set_parent/set_transform/get_transform/get_children/set_layer/set_tag/get_layer/get_tag",
     "inputSchema": {"type": "object", "properties": {"action": {"type": "string"}, "name": {"type": "string"}, "type": {"type": "string"}, "position": {"type": "array"}, "rotation": {"type": "array"}, "scale": {"type": "array"}, "parent": {"type": "string"}, "value": {}}}},
    {"name": "manage_component", "description": "Component: list/add/remove/get/set/set_asset_ref",
     "inputSchema": {"type": "object", "properties": {"action": {"type": "string"}, "target": {"type": "string"}, "component": {"type": "string"}, "property": {"type": "string"}, "value": {}, "path": {"type": "string"}}}},
    {"name": "manage_scene", "description": "Scene: list/open/save", "inputSchema": {"type": "object", "properties": {"action": {"type": "string"}, "path": {"type": "string"}}}},
    {"name": "manage_editor", "description": "Editor: play/stop/pause/status/refresh/get_selection/set_selection", "inputSchema": {"type": "object", "properties": {"action": {"type": "string"}, "target": {"type": "string"}}}},
    {"name": "manage_prefab", "description": "Prefab: instantiate/open/save/close/create", "inputSchema": {"type": "object", "properties": {"action": {"type": "string"}, "path": {"type": "string"}, "target": {"type": "string"}}}},
    {"name": "manage_hierarchy", "description": "Hierarchy: get_tree", "inputSchema": {"type": "object", "properties": {"action": {"type": "string"}}}},
    {"name": "manage_asset", "description": "Asset: list/list_recursive/get_path/get_compile_status/dump_component", "inputSchema": {"type": "object", "properties": {"action": {"type": "string"}, "path": {"type": "string"}, "target": {"type": "string"}, "component": {"type": "string"}}}},
    {"name": "read_console", "description": "Read console logs", "inputSchema": {"type": "object", "properties": {"limit": {"type": "integer"}}}},
    {"name": "execute_menu_item", "description": "Execute menu item", "inputSchema": {"type": "object", "properties": {"menu_path": {"type": "string"}}}}
]

def send(msg):
    line = json.dumps(msg, ensure_ascii=False, separators=(',', ':'))
    sys.stdout.buffer.write((line + "\n").encode("utf-8"))
    sys.stdout.buffer.flush()

def call_unity(action, **kwargs):
    try:
        with httpx.Client(timeout=30) as c:
            payload = {"action": action}
            payload.update(kwargs)
            r = c.post(f"{UNITY_URL}/mcp", json=payload)
            return r.json()
    except Exception as e:
        return {"error": str(e)}

def handle(req):
    method = req.get("method")
    id = req.get("id")
    params = req.get("params", {})

    if method == "initialize":
        return {"jsonrpc": "2.0", "id": id, "result": {"protocolVersion": "2024-11-05", "capabilities": {"tools": {}}, "serverInfo": {"name": "SimpleUnityMCP", "version": "1.0.0"}}}
    elif method == "notifications/initialized":
        return None
    elif method == "tools/list":
        return {"jsonrpc": "2.0", "id": id, "result": {"tools": TOOLS}}
    elif method == "tools/call":
        tool = params.get("name")
        args = params.get("arguments", {})

        if tool == "manage_gameobject":
            result = call_unity("gameobject",
                name=args.get("action", "get"),
                target=args.get("name", ""),
                type=args.get("type", ""),
                position=args.get("position"),
                rotation=args.get("rotation"),
                scale=args.get("scale"),
                parent=args.get("parent", ""),
                value=args.get("value"))
        elif tool == "manage_component":
            result = call_unity("component",
                name=args.get("action", "list"),
                target=args.get("target", ""),
                component=args.get("component", ""),
                property=args.get("property", ""),
                value=args.get("value"),
                path=args.get("path", ""))
        elif tool == "manage_scene":
            result = call_unity("scene", name=args.get("action", "list"), path=args.get("path", ""))
        elif tool == "manage_editor":
            result = call_unity("editor", name=args.get("action", "status"), target=args.get("target", ""))
        elif tool == "manage_prefab":
            result = call_unity("prefab", name=args.get("action", "instantiate"), path=args.get("path", ""), target=args.get("target", ""))
        elif tool == "manage_hierarchy":
            result = call_unity("hierarchy", name=args.get("action", "get_tree"))
        elif tool == "manage_asset":
            result = call_unity("asset", name=args.get("action", "list"), path=args.get("path", ""), target=args.get("target", ""), component=args.get("component", ""))
        elif tool == "read_console":
            result = call_unity("console", limit=args.get("limit", 20))
        elif tool == "execute_menu_item":
            result = call_unity("menu", path=args.get("menu_path", ""))
        else:
            result = {"error": "unknown tool"}
        return {"jsonrpc": "2.0", "id": id, "result": {"content": [{"type": "text", "text": json.dumps(result)}]}}
    else:
        return {"jsonrpc": "2.0", "id": id, "error": {"code": -32601, "message": "Method not found"}}

def main():
    for line in sys.stdin:
        line = line.strip()
        if not line:
            continue
        try:
            req = json.loads(line)
            resp = handle(req)
            if resp:
                send(resp)
        except Exception as e:
            send({"jsonrpc": "2.0", "id": None, "error": {"code": -32700, "message": str(e)}})

if __name__ == "__main__":
    main()
