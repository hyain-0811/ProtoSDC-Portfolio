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
import urllib.request
import traceback
import time

# --- DEBUG LOGGING SETUP ---
# Log file location: same directory as this script
DEBUG_LOG_PATH = os.path.join(os.path.dirname(os.path.abspath(__file__)), "mcp_debug.log")

def debug_log(msg):
    try:
        timestamp = time.strftime("%Y-%m-%d %H:%M:%S")
        with open(DEBUG_LOG_PATH, "a", encoding="utf-8") as f:
            f.write(f"[{timestamp}] {msg}\n")
    except:
        pass  # Logging should never cause the script to crash

# Log startup immediately
debug_log("=== Server Started ===")
debug_log(f"Python Version: {sys.version}")
# ---------------------------

if sys.platform == "win32":
    import msvcrt
    msvcrt.setmode(sys.stdout.fileno(), os.O_BINARY)
    msvcrt.setmode(sys.stdin.fileno(), os.O_BINARY)

UNITY_URL = "http://127.0.0.1:8090"

TOOLS = [
    {"name": "manage_gameobject", "description": "GameObject: get/create/delete/rename/set_active/set_parent/set_transform/get_transform/get_children/set_layer/set_tag/get_layer/get_tag", 
     "inputSchema": {"type": "object", "properties": {"action": {"type": "string"}, "name": {"type": "string"}, "type": {"type": "string"}, "position": {"type": "array", "items": {"type": "number"}}, "rotation": {"type": "array", "items": {"type": "number"}}, "scale": {"type": "array", "items": {"type": "number"}}, "parent": {"type": "string"}, "value": {"type": ["string", "number", "boolean", "null"]}}}},
    {"name": "manage_component", "description": "Component: list/add/remove/get/set", 
     "inputSchema": {"type": "object", "properties": {"action": {"type": "string"}, "target": {"type": "string"}, "component": {"type": "string"}, "property": {"type": "string"}, "value": {"type": ["string", "number", "boolean", "null"]}}}},
    {"name": "manage_scene", "description": "Scene: list/open/save", "inputSchema": {"type": "object", "properties": {"action": {"type": "string"}, "path": {"type": "string"}}}},
    {"name": "manage_editor", "description": "Editor: play/stop/pause/status/refresh/get_selection/set_selection", "inputSchema": {"type": "object", "properties": {"action": {"type": "string"}, "target": {"type": "string"}}}},
    {"name": "manage_prefab", "description": "Prefab: instantiate/open/save/close", "inputSchema": {"type": "object", "properties": {"action": {"type": "string"}, "path": {"type": "string"}}}},
    {"name": "read_console", "description": "Read console logs", "inputSchema": {"type": "object", "properties": {"limit": {"type": "integer"}}}},
    {"name": "execute_menu_item", "description": "Execute menu item", "inputSchema": {"type": "object", "properties": {"menu_path": {"type": "string"}}}}
]

def send(msg):
    try:
        line = json.dumps(msg, ensure_ascii=False, separators=(',', ':'))
        debug_log(f"Sending to stdout: {line}")
        sys.stdout.buffer.write((line + "\n").encode("utf-8"))
        sys.stdout.buffer.flush()
    except Exception as e:
        debug_log(f"Error sending message: {e}")

def call_unity(action, **kwargs):
    try:
        payload = {"action": action}
        payload.update(kwargs)
        data = json.dumps(payload).encode("utf-8")
        debug_log(f"Calling Unity: {action} with {kwargs}")
        req = urllib.request.Request(f"{UNITY_URL}/mcp", data=data, headers={'Content-Type': 'application/json'})
        with urllib.request.urlopen(req, timeout=5) as r:
            res = json.loads(r.read().decode("utf-8"))
            debug_log(f"Unity response: {res}")
            return res
    except Exception as e:
        debug_log(f"Unity connection error: {e}")
        return {"error": f"Unity connection error: {str(e)}"}

def handle(req):
    method = req.get("method")
    id = req.get("id")
    params = req.get("params", {})
    
    debug_log(f"Handling request: method={method}, id={id}")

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
                value=args.get("value"))
        elif tool == "manage_scene":
            result = call_unity("scene", name=args.get("action", "list"), path=args.get("path", ""))
        elif tool == "manage_editor":
            result = call_unity("editor", name=args.get("action", "status"), target=args.get("target", ""))
        elif tool == "manage_prefab":
            result = call_unity("prefab", name=args.get("action", "instantiate"), path=args.get("path", ""))
        elif tool == "read_console":
            result = call_unity("console", limit=args.get("limit", 20))
        elif tool == "execute_menu_item":
            result = call_unity("menu", path=args.get("menu_path", ""))
        else:
            # Tool not found error
            return {"jsonrpc": "2.0", "id": id, "error": {"code": -32601, "message": f"Tool '{tool}' not found"}}
            
        return {"jsonrpc": "2.0", "id": id, "result": {"content": [{"type": "text", "text": json.dumps(result)}]}}
    else:
        # Method not found error (JSON-RPC 2.0 standard code)
        debug_log(f"Unknown method received: {method}")
        return {"jsonrpc": "2.0", "id": id, "error": {"code": -32601, "message": f"Method '{method}' not found"}}

def main():
    # Windows Pipe Deadlock Fix: Read byte-by-byte from binary buffer
    buffer = b""
    debug_log("Entering main loop, waiting for stdin...")
    while True:
        try:
            chunk = sys.stdin.buffer.read(1)
            if not chunk:
                debug_log("Stdin closed (EOF), exiting.")
                break
            buffer += chunk
            if chunk == b"\n":
                line = buffer.decode("utf-8").strip()
                buffer = b""
                if not line: continue
                
                debug_log(f"Received raw stdin: {line}")
                try:
                    req = json.loads(line)
                    resp = handle(req)
                    if resp: send(resp)
                except json.JSONDecodeError as je:
                    debug_log(f"JSON Decode Error: {je}")
                    send({"jsonrpc": "2.0", "id": None, "error": {"code": -32700, "message": "Parse error"}})
        except Exception as e:
            debug_log(f"Main loop exception: {traceback.format_exc()}")
            send({"jsonrpc": "2.0", "id": None, "error": {"code": -32700, "message": str(e)}})

if __name__ == "__main__":
    main()
