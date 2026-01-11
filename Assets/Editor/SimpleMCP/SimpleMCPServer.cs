/*
 * ============================================================================
 * SimpleMCP Server - Unity Editor MCP for Antigravity
 * ============================================================================
 *
 * [아키텍처]
 * Antigravity <--stdio--> Python (server.py) <--HTTP:8090--> Unity (이 파일)
 * Python은 파라미터 전달만 담당, 모든 로직은 여기서 처리
 *
 * [현재 지원 기능]
 * - manage_gameobject: get/create/delete/rename/set_active/set_parent/set_transform/get_transform/get_children/set_layer/set_tag/get_layer/get_tag
 *   - create: type(Cube,Sphere등), position, rotation, scale, parent 지원
 *   - 머티리얼: MeshRenderer 컴포넌트의 material 속성으로 접근 가능
 *   - 프리팹 편집 모드와 일반 씬 모두 지원 (FindGO가 자동 처리)
 * - manage_component: list/add/remove/get/set (TMP_Text 특별 처리 포함)
 * - manage_scene: list/open/save
 * - manage_editor: play/stop/pause/status/refresh/get_selection/set_selection
 * - manage_prefab: instantiate/open/save/close (프리팹 편집 모드 지원)
 * - read_console: limit 파라미터로 최근 N개 로그
 * - execute_menu_item: Unity 메뉴 실행
 *
 * [Python 수정 필요한 경우]
 * - 새 도구 추가시: TOOLS 배열에 추가
 * - 기존 도구 파라미터 추가시: inputSchema 수정
 * - 기존 action 추가시: Python 수정 불필요 (여기만 수정)
 *
 * [주의사항]
 * - Unity API는 메인 스레드에서만 호출 가능 → ConcurrentQueue + EditorApplication.update 사용
 * - JSON 응답의 특수문자 이스케이프 필수 (Esc 함수 사용)
 * - 프리팹 편집 모드에서는 PrefabStageUtility로 루트 접근
 * ============================================================================
 */

using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Reflection;
using System.Text;
using System.Threading;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

namespace SimpleMCP
{
	[InitializeOnLoad]
	public static class SimpleMCPServer
	{
		private static HttpListener _listener;
		private static Thread _thread;
		private static readonly List<string> _consoleLogs = new();
		private static readonly ConcurrentQueue<(HttpListenerContext ctx, string json)> _queue = new();
		private const int MaxLogs = 100;
		private const int Port = 8090;

		static SimpleMCPServer()
		{
			// Subscribe to initialization and cleanup events
			AssemblyReloadEvents.beforeAssemblyReload += OnBeforeAssemblyReload;
			EditorApplication.quitting += OnQuitting;
			
			// Initialize immediately if not playing (to support edit mode)
			if (!EditorApplication.isPlayingOrWillChangePlaymode)
			{
				Start();
			}
			
			EditorApplication.update += ProcessQueue;
			Application.logMessageReceived += OnLog;
		}

		private static void OnBeforeAssemblyReload()
		{
			Stop();
		}

		private static void OnQuitting()
		{
			Stop();
		}

		private static void OnLog(string msg, string stack, LogType type)
		{
			lock (_consoleLogs)
			{
				_consoleLogs.Add($"[{type}] {msg}");
				if (_consoleLogs.Count > MaxLogs) _consoleLogs.RemoveAt(0);
			}
		}

		[MenuItem("Tools/SimpleMCP/Toggle Server")]
		public static void Toggle()
		{
			if (_listener != null) Stop();
			else Start();
		}

		[MenuItem("Tools/SimpleMCP/Toggle Server", true)]
		public static bool ToggleValidate()
		{
			Menu.SetChecked("Tools/SimpleMCP/Toggle Server", _listener != null);
			return true;
		}

		public static void Start()
		{
			if (_listener != null) return;
			try
			{
				_listener = new HttpListener();
				_listener.Prefixes.Add($"http://127.0.0.1:{Port}/");
				_listener.Start();
				_thread = new Thread(Listen) { IsBackground = true };
				_thread.Start();
				Debug.Log($"[SimpleMCP] Started on port {Port}");
			}
			catch (Exception e) { Debug.LogError($"[SimpleMCP] {e.Message}"); }
		}

		public static void Stop()
		{
			_listener?.Stop();
			_listener = null;
			Debug.Log("[SimpleMCP] Stopped");
		}

		private static void Listen()
		{
			while (_listener?.IsListening == true)
			{
				try
				{
					var ctx = _listener.GetContext();
					var json = new StreamReader(ctx.Request.InputStream).ReadToEnd();
					_queue.Enqueue((ctx, json));
				}
				catch { }
			}
		}

		private static void ProcessQueue()
		{
			while (_queue.TryDequeue(out var item))
			{
				string res;
				try { res = ProcessRequest(item.json); }
				catch (Exception e) { res = $"{{\"error\":\"{Esc(e.Message)}\"}}"; }

				var bytes = Encoding.UTF8.GetBytes(res);
				item.ctx.Response.ContentType = "application/json";
				item.ctx.Response.OutputStream.Write(bytes, 0, bytes.Length);
				item.ctx.Response.Close();
			}
		}

		private static string Esc(string s) => s?.Replace("\\", "\\\\").Replace("\"", "\\\"").Replace("\n", " ").Replace("\r", "") ?? "";

		private static string ProcessRequest(string json)
		{
			var req = JObject.Parse(json);
			var action = req["action"]?.ToString() ?? "";

			return action switch
			{
				"gameobject" => HandleGameObject(req),
				"component" => HandleComponent(req),
				"scene" => HandleScene(req),
				"editor" => HandleEditor(req),
				"prefab" => HandlePrefab(req),
				"console" => HandleConsole(req),
				"menu" => HandleMenu(req),
				_ => "{\"error\":\"unknown action\"}"
			};
		}

		// Find GameObject - supports both scene and prefab edit mode
		private static GameObject FindGO(string name)
		{
			if (string.IsNullOrEmpty(name)) return null;

			// Check prefab stage first
			var stage = PrefabStageUtility.GetCurrentPrefabStage();
			if (stage != null)
			{
				var root = stage.prefabContentsRoot;
				if (root.name == name) return root;
				var found = root.transform.Find(name);
				if (found) return found.gameObject;
				// Deep search
				foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
					if (t.name == name) return t.gameObject;
			}

			return GameObject.Find(name);
		}

		private static float[] ToFloatArray(JToken token)
		{
			if (token == null) return null;
			var arr = token as JArray;
			if (arr == null || arr.Count < 3) return null;
			return new[] { (float)arr[0], (float)arr[1], (float)arr[2] };
		}

		// Parse Unity struct types from comma-separated string
		private static object ParseUnityType(Type targetType, string valueStr)
		{
			var parts = valueStr.Split(',');
			var floats = new float[parts.Length];
			for (int i = 0; i < parts.Length; i++)
				float.TryParse(parts[i].Trim(), out floats[i]);

			if (targetType == typeof(Vector2) && floats.Length >= 2)
				return new Vector2(floats[0], floats[1]);
			if (targetType == typeof(Vector3) && floats.Length >= 3)
				return new Vector3(floats[0], floats[1], floats[2]);
			if (targetType == typeof(Vector4) && floats.Length >= 4)
				return new Vector4(floats[0], floats[1], floats[2], floats[3]);
			if (targetType == typeof(Color) && floats.Length >= 3)
				return new Color(floats[0], floats[1], floats[2], floats.Length >= 4 ? floats[3] : 1f);
			if (targetType == typeof(Quaternion) && floats.Length >= 4)
				return new Quaternion(floats[0], floats[1], floats[2], floats[3]);
			if (targetType == typeof(Rect) && floats.Length >= 4)
				return new Rect(floats[0], floats[1], floats[2], floats[3]);

			return null;
		}

		private static bool IsUnityStructType(Type t) =>
			t == typeof(Vector2) || t == typeof(Vector3) || t == typeof(Vector4) ||
			t == typeof(Color) || t == typeof(Quaternion) || t == typeof(Rect);

		// ==================== GAMEOBJECT ====================
		private static string HandleGameObject(JObject req)
		{
			var op = req["name"]?.ToString() ?? "";
			var target = req["target"]?.ToString() ?? "";

			switch (op)
			{
				case "get":
					var names = new List<string>();
					var stage = PrefabStageUtility.GetCurrentPrefabStage();
					if (stage != null)
					{
						foreach (Transform tr in stage.prefabContentsRoot.GetComponentsInChildren<Transform>(true))
							names.Add(Esc(tr.name));
					}
					else
					{
						foreach (var go in UnityEngine.Object.FindObjectsByType<GameObject>(FindObjectsSortMode.None))
							names.Add(Esc(go.name));
					}
					return $"{{\"objects\":[{string.Join(",", names.ConvertAll(n => $"\"{n}\""))}]}}";

				case "create":
					var objName = req["target"]?.ToString() ?? "NewObject";
					var objType = req["type"]?.ToString() ?? "";
					GameObject newObj;

					switch (objType.ToLower())
					{
						case "cube": newObj = GameObject.CreatePrimitive(PrimitiveType.Cube); break;
						case "sphere": newObj = GameObject.CreatePrimitive(PrimitiveType.Sphere); break;
						case "capsule": newObj = GameObject.CreatePrimitive(PrimitiveType.Capsule); break;
						case "cylinder": newObj = GameObject.CreatePrimitive(PrimitiveType.Cylinder); break;
						case "plane": newObj = GameObject.CreatePrimitive(PrimitiveType.Plane); break;
						case "quad": newObj = GameObject.CreatePrimitive(PrimitiveType.Quad); break;
						default: newObj = new GameObject(); break;
					}
					newObj.name = objName;

					var pos = ToFloatArray(req["position"]);
					var rot = ToFloatArray(req["rotation"]);
					var scl = ToFloatArray(req["scale"]);
					if (pos != null) newObj.transform.position = new Vector3(pos[0], pos[1], pos[2]);
					if (rot != null) newObj.transform.eulerAngles = new Vector3(rot[0], rot[1], rot[2]);
					if (scl != null) newObj.transform.localScale = new Vector3(scl[0], scl[1], scl[2]);

					var parentName = req["parent"]?.ToString();
					if (!string.IsNullOrEmpty(parentName))
					{
						var parent = FindGO(parentName);
						if (parent) newObj.transform.SetParent(parent.transform, false);
					}
					return "{\"ok\":true}";

				case "delete":
					var delObj = FindGO(target);
					if (delObj) UnityEngine.Object.DestroyImmediate(delObj);
					return "{\"ok\":true}";

				case "rename":
					var renameObj = FindGO(target);
					var newName = req["value"]?.ToString() ?? "";
					if (renameObj && !string.IsNullOrEmpty(newName)) renameObj.name = newName;
					return "{\"ok\":true}";

				case "set_active":
					var activeObj = FindGO(target);
					var active = req["value"]?.ToObject<bool>() ?? true;
					if (activeObj) activeObj.SetActive(active);
					return "{\"ok\":true}";

				case "set_parent":
					var childObj = FindGO(target);
					var newParent = FindGO(req["value"]?.ToString() ?? "");
					if (childObj)
					{
						// Use false for UI (RectTransform) to prevent scale/position issues
						bool worldPositionStays = childObj.GetComponent<RectTransform>() == null;
						childObj.transform.SetParent(newParent?.transform, worldPositionStays);
					}
					return "{\"ok\":true}";

				case "set_transform":
					var tObj = FindGO(target);
					if (tObj != null)
					{
						var p = ToFloatArray(req["position"]);
						var r = ToFloatArray(req["rotation"]);
						var s = ToFloatArray(req["scale"]);
						if (p != null) tObj.transform.position = new Vector3(p[0], p[1], p[2]);
						if (r != null) tObj.transform.eulerAngles = new Vector3(r[0], r[1], r[2]);
						if (s != null) tObj.transform.localScale = new Vector3(s[0], s[1], s[2]);
					}
					return "{\"ok\":true}";

				case "get_transform":
					var gtObj = FindGO(target);
					if (gtObj == null) return "{\"error\":\"not found\"}";
					var t = gtObj.transform;
					return $"{{\"position\":[{t.position.x},{t.position.y},{t.position.z}],\"rotation\":[{t.eulerAngles.x},{t.eulerAngles.y},{t.eulerAngles.z}],\"scale\":[{t.localScale.x},{t.localScale.y},{t.localScale.z}]}}";

				case "get_children":
					var parentObj = FindGO(target);
					if (parentObj == null) return "{\"error\":\"not found\"}";
					var children = new List<string>();
					foreach (Transform child in parentObj.transform)
						children.Add(Esc(child.name));
					return $"{{\"children\":[{string.Join(",", children.ConvertAll(c => $"\"{c}\""))}]}}";

				case "set_layer":
					var layerObj = FindGO(target);
					var layerVal = req["value"];
					if (layerObj != null)
					{
						if (layerVal?.Type == JTokenType.Integer)
							layerObj.layer = layerVal.ToObject<int>();
						else if (layerVal?.Type == JTokenType.String)
							layerObj.layer = LayerMask.NameToLayer(layerVal.ToString());
					}
					return "{\"ok\":true}";

				case "get_layer":
					var glObj = FindGO(target);
					if (glObj == null) return "{\"error\":\"not found\"}";
					return $"{{\"layer\":{glObj.layer},\"name\":\"{LayerMask.LayerToName(glObj.layer)}\"}}";

				case "set_tag":
					var tagObj = FindGO(target);
					var tagVal = req["value"]?.ToString() ?? "Untagged";
					if (tagObj != null) tagObj.tag = tagVal;
					return "{\"ok\":true}";

				case "get_tag":
					var gtObj2 = FindGO(target);
					if (gtObj2 == null) return "{\"error\":\"not found\"}";
					return $"{{\"tag\":\"{Esc(gtObj2.tag)}\"}}";

				default:
					return "{\"error\":\"use get/create/delete/rename/set_active/set_parent/set_transform/get_transform/get_children/set_layer/set_tag/get_layer/get_tag\"}";
			}
		}

		// ==================== COMPONENT ====================
		private static string HandleComponent(JObject req)
		{
			var op = req["name"]?.ToString() ?? "";
			var target = FindGO(req["target"]?.ToString() ?? "");
			if (target == null && op != "list") return "{\"error\":\"target not found\"}";

			switch (op)
			{
				case "list":
					if (target == null) return "{\"error\":\"target not found\"}";
					var comps = new List<string>();
					foreach (var c in target.GetComponents<Component>())
						if (c != null) comps.Add(Esc(c.GetType().Name));
					return $"{{\"components\":[{string.Join(",", comps.ConvertAll(c => $"\"{c}\""))}]}}";

				case "add":
					var compType = req["component"]?.ToString() ?? "";
					var type = GetComponentType(compType);
					if (type != null) target.AddComponent(type);
					return "{\"ok\":true}";

				case "remove":
					var rmType = req["component"]?.ToString() ?? "";
					var rmCompType = GetComponentType(rmType);
					if (rmCompType != null)
					{
						var comp = target.GetComponent(rmCompType);
						if (comp) UnityEngine.Object.DestroyImmediate(comp);
					}
					return "{\"ok\":true}";

				case "get":
					var getCompName = req["component"]?.ToString() ?? "";
					var getProp = req["property"]?.ToString() ?? "";
					var getComp = target.GetComponent(getCompName);
					if (getComp == null) return "{\"error\":\"component not found\"}";
					var propInfo = getComp.GetType().GetProperty(getProp);
					var fieldInfo = getComp.GetType().GetField(getProp);
					object val = propInfo?.GetValue(getComp) ?? fieldInfo?.GetValue(getComp);
					return $"{{\"value\":\"{Esc(val?.ToString() ?? "null")}\"}}";

				case "set":
					var setCompName = req["component"]?.ToString() ?? "";
					var setProp = req["property"]?.ToString() ?? "";
					var setValue = req["value"];
					var setComp = target.GetComponent(setCompName);
					if (setComp == null) return "{\"error\":\"component not found\"}";

					// Special handling for TMP
					if (setComp is TMP_Text tmpText && setProp == "text")
					{
						tmpText.text = setValue?.ToString() ?? "";
						return "{\"ok\":true}";
					}

					var sProp = setComp.GetType().GetProperty(setProp);
					var sField = setComp.GetType().GetField(setProp);
					var valueStr = setValue?.ToString() ?? "";

					if (sProp != null)
					{
						object converted;
						var propType = sProp.PropertyType;

						if (IsUnityStructType(propType))
							converted = ParseUnityType(propType, valueStr);
						else if (propType.IsEnum)
							converted = Enum.Parse(propType, valueStr);
						else if (typeof(UnityEngine.Object).IsAssignableFrom(propType))
							converted = FindGO(valueStr)?.GetComponent(propType);
						else
							converted = Convert.ChangeType(valueStr, propType);

						sProp.SetValue(setComp, converted);
					}
					else if (sField != null)
					{
						object converted;
						var fieldType = sField.FieldType;

						if (IsUnityStructType(fieldType))
							converted = ParseUnityType(fieldType, valueStr);
						else if (fieldType.IsEnum)
							converted = Enum.Parse(fieldType, valueStr);
						else if (typeof(UnityEngine.Object).IsAssignableFrom(fieldType))
							converted = FindGO(valueStr)?.GetComponent(fieldType);
						else
							converted = Convert.ChangeType(valueStr, fieldType);

						sField.SetValue(setComp, converted);
					}
					return "{\"ok\":true}";

				case "move_up":
					var upCompName = req["component"]?.ToString() ?? "";
					var upComp = target.GetComponent(upCompName);
					if (upComp) ComponentUtility.MoveComponentUp(upComp);
					return "{\"ok\":true}";

				case "move_down":
					var downCompName = req["component"]?.ToString() ?? "";
					var downComp = target.GetComponent(downCompName);
					if (downComp) ComponentUtility.MoveComponentDown(downComp);
					return "{\"ok\":true}";

				default:
					return "{\"error\":\"use list/add/remove/get/set/move_up/move_down\"}";
			}
		}

		private static Type GetComponentType(string name)
		{
			return name.ToLower() switch
			{
				"rigidbody" => typeof(Rigidbody),
				"boxcollider" => typeof(BoxCollider),
				"spherecollider" => typeof(SphereCollider),
				"meshrenderer" => typeof(MeshRenderer),
				"light" => typeof(Light),
				"camera" => typeof(Camera),
				"audiosource" => typeof(AudioSource),
				_ => Type.GetType(name) ?? Type.GetType($"UnityEngine.{name}, UnityEngine")
			};
		}

		// ==================== SCENE ====================
		private static string HandleScene(JObject req)
		{
			var op = req["name"]?.ToString() ?? "";
			var path = req["path"]?.ToString() ?? "";

			switch (op)
			{
				case "list":
					return $"{{\"scene\":\"{Esc(SceneManager.GetActiveScene().name)}\"}}";
				case "open":
					EditorSceneManager.OpenScene(path);
					return "{\"ok\":true}";
				case "save":
					EditorSceneManager.SaveOpenScenes();
					return "{\"ok\":true}";
				default:
					return "{\"error\":\"use list/open/save\"}";
			}
		}

		// ==================== EDITOR ====================
		private static string HandleEditor(JObject req)
		{
			var op = req["name"]?.ToString() ?? "";

			switch (op)
			{
				case "play": EditorApplication.isPlaying = true; return "{\"ok\":true}";
				case "stop": EditorApplication.isPlaying = false; return "{\"ok\":true}";
				case "pause": EditorApplication.isPaused = !EditorApplication.isPaused; return "{\"ok\":true}";
				case "status":
					return $"{{\"playing\":{EditorApplication.isPlaying.ToString().ToLower()},\"paused\":{EditorApplication.isPaused.ToString().ToLower()}}}";
				case "refresh":
					AssetDatabase.Refresh();
					return "{\"ok\":true}";
				case "get_selection":
					var selected = new List<string>();
					foreach (var go in Selection.gameObjects)
						selected.Add(Esc(go.name));
					return $"{{\"selection\":[{string.Join(",", selected.ConvertAll(s => $"\"{s}\""))}]}}";
				case "set_selection":
					var selTarget = FindGO(req["target"]?.ToString() ?? "");
					if (selTarget) Selection.activeGameObject = selTarget;
					return "{\"ok\":true}";
				default:
					return "{\"error\":\"use play/stop/pause/status/refresh/get_selection/set_selection\"}";
			}
		}

		// ==================== PREFAB ====================
		private static string HandlePrefab(JObject req)
		{
			var op = req["name"]?.ToString() ?? "";
			var path = req["path"]?.ToString() ?? "";

			switch (op)
			{
				case "instantiate":
					var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
					if (prefab) PrefabUtility.InstantiatePrefab(prefab);
					return "{\"ok\":true}";

				case "open":
					var prefabAsset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
					if (prefabAsset) AssetDatabase.OpenAsset(prefabAsset);
					return "{\"ok\":true}";

				case "save":
					var stage = PrefabStageUtility.GetCurrentPrefabStage();
					if (stage != null) PrefabUtility.SaveAsPrefabAsset(stage.prefabContentsRoot, stage.assetPath);
					return "{\"ok\":true}";

				case "close":
					StageUtility.GoToMainStage();
					return "{\"ok\":true}";

				default:
					return "{\"error\":\"use instantiate/open/save/close\"}";
			}
		}

		// ==================== CONSOLE ====================
		private static string HandleConsole(JObject req)
		{
			var limit = req["limit"]?.ToObject<int>() ?? 20;
			lock (_consoleLogs)
			{
				var count = Math.Min(limit, _consoleLogs.Count);
				var logs = _consoleLogs.GetRange(Math.Max(0, _consoleLogs.Count - count), count);
				return $"{{\"logs\":[{string.Join(",", logs.ConvertAll(l => $"\"{Esc(l)}\""))}]}}";
			}
		}

		// ==================== MENU ====================
		private static string HandleMenu(JObject req)
		{
			var path = req["path"]?.ToString() ?? "";
			EditorApplication.ExecuteMenuItem(path);
			return "{\"ok\":true}";
		}
	}
}
