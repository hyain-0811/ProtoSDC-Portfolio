import subprocess
import json

# IDE가 브릿지(server.py)를 호출하는 상황을 시뮬레이션합니다.
test_request = {
    "jsonrpc": "2.0",
    "id": "test_101",
    "method": "tools/call",
    "params": {
        "name": "manage_gameobject",
        "arguments": {
            "action": "create",
            "name": "MCP_PYTHON_BRIDGE_TEST",
            "type": "Button"
        }
    }
}

print("Testing Python Bridge (server.py) -> Unity HTTP (8090)...")

# stdin으로 JSON을 흘려보냅니다.
p = subprocess.Popen(['python', 'Assets/Editor/SimpleMCP/server.py'], 
                     stdin=subprocess.PIPE, 
                     stdout=subprocess.PIPE, 
                     stderr=subprocess.PIPE, 
                     text=True,
                     encoding='utf-8')

stdout, stderr = p.communicate(input=json.dumps(test_request) + "\n")

if stdout:
    print("Response from Bridge:")
    print(stdout)
else:
    print("No response. Error:")
    print(stderr)
