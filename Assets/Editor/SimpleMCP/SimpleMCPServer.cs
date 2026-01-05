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
using UnityEngine.UI;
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
			Application.logMessageReceived += OnLog;
			EditorApplication.update += ProcessQueue;
			Start();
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
			// Clean up existing listener if any
			if (_listener != null)
			{
				try { _listener.Stop(); } catch { }
				_listener = null;
			}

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
				"hierarchy" => HandleHierarchy(req),
				"asset" => HandleAsset(req),
				_ => "{\"error\":\"unknown action\"}"
			};
		}

		// Find GameObject - supports both scene and prefab edit mode, including inactive objects
		private static GameObject FindGO(string name)
		{
			if (string.IsNullOrEmpty(name)) return null;

			// Check prefab stage first
			var stage = PrefabStageUtility.GetCurrentPrefabStage();
			if (stage != null)
			{
				var root = stage.prefabContentsRoot;
				if (root.name == name) return root;
				// Deep search including inactive
				foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
					if (t.name == name) return t.gameObject;
			}

			// Scene search - including inactive objects
			foreach (var rootGO in SceneManager.GetActiveScene().GetRootGameObjects())
			{
				if (rootGO.name == name) return rootGO;
				// Deep search including inactive
				foreach (Transform t in rootGO.GetComponentsInChildren<Transform>(true))
					if (t.name == name) return t.gameObject;
			}

			return null;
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
					var parentName = req["parent"]?.ToString();
					GameObject parentGO = null;

					// Find parent first
					if (!string.IsNullOrEmpty(parentName))
						parentGO = FindGO(parentName);

					// Get or create canvas for UI elements
					GameObject canvas = null;
					if (parentGO != null && parentGO.GetComponentInParent<Canvas>() != null)
						canvas = parentGO.GetComponentInParent<Canvas>().gameObject;

					GameObject newObj = null;
					var resources = GetDefaultResources();

					// Check if it's a UI type
					switch (objType.ToLower())
					{
						case "image":
							newObj = UnityEngine.UI.DefaultControls.CreateImage(resources);
							break;
						case "rawimage":
							newObj = UnityEngine.UI.DefaultControls.CreateRawImage(resources);
							break;
						case "text":
						case "textmeshpro":
						case "tmp":
							newObj = TMPro.TMP_DefaultControls.CreateText(ConvertToTMPResources(resources));
							break;
						case "button":
							newObj = TMPro.TMP_DefaultControls.CreateButton(ConvertToTMPResources(resources));
							break;
						case "slider":
							newObj = UnityEngine.UI.DefaultControls.CreateSlider(resources);
							break;
						case "toggle":
							newObj = CreateToggleTMP(resources);
							break;
						case "inputfield":
							newObj = TMPro.TMP_DefaultControls.CreateInputField(ConvertToTMPResources(resources));
							break;
						case "scrollview":
							newObj = UnityEngine.UI.DefaultControls.CreateScrollView(resources);
							break;
						case "scrollbar":
							newObj = UnityEngine.UI.DefaultControls.CreateScrollbar(resources);
							break;
						case "panel":
							newObj = UnityEngine.UI.DefaultControls.CreatePanel(resources);
							break;
						case "dropdown":
							newObj = TMPro.TMP_DefaultControls.CreateDropdown(ConvertToTMPResources(resources));
							break;
						// 3D primitives
						case "cube": newObj = GameObject.CreatePrimitive(PrimitiveType.Cube); break;
						case "sphere": newObj = GameObject.CreatePrimitive(PrimitiveType.Sphere); break;
						case "capsule": newObj = GameObject.CreatePrimitive(PrimitiveType.Capsule); break;
						case "cylinder": newObj = GameObject.CreatePrimitive(PrimitiveType.Cylinder); break;
						case "plane": newObj = GameObject.CreatePrimitive(PrimitiveType.Plane); break;
						case "quad": newObj = GameObject.CreatePrimitive(PrimitiveType.Quad); break;
						default:
							// Empty object - check if parent is UI
							bool isUIParent = parentGO != null && parentGO.GetComponent<RectTransform>() != null;
							if (isUIParent)
								newObj = new GameObject(objName, typeof(RectTransform));
							else
								newObj = new GameObject(objName);
							break;
					}

					if (newObj != null)
					{
						newObj.name = objName;

						// Set parent
						if (parentGO != null)
						{
							newObj.transform.SetParent(parentGO.transform, false);
						}
						else if (canvas != null)
						{
							newObj.transform.SetParent(canvas.transform, false);
						}

						// Apply position/rotation/scale for non-UI objects
						if (newObj.GetComponent<RectTransform>() == null)
						{
							var pos = ToFloatArray(req["position"]);
							var rot = ToFloatArray(req["rotation"]);
							var scl = ToFloatArray(req["scale"]);
							if (pos != null) newObj.transform.position = new Vector3(pos[0], pos[1], pos[2]);
							if (rot != null) newObj.transform.eulerAngles = new Vector3(rot[0], rot[1], rot[2]);
							if (scl != null) newObj.transform.localScale = new Vector3(scl[0], scl[1], scl[2]);
						}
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
					if (type == null)
						return $"{{\"error\":\"component type '{Esc(compType)}' not found\"}}";
					if (target.GetComponent(type) != null)
						return "{\"ok\":true,\"existed\":true}";
					target.AddComponent(type);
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

				case "set_ref":
					// Set SerializeField object reference
					var refCompName = req["component"]?.ToString() ?? "";
					var refProp = req["property"]?.ToString() ?? "";
					var refValue = req["value"]?.ToString() ?? "";

					var refComp = target.GetComponent(refCompName);
					if (refComp == null) return "{\"error\":\"component not found\"}";

					var so = new SerializedObject(refComp);
					var prop = so.FindProperty(refProp);
					if (prop == null) return $"{{\"error\":\"property '{Esc(refProp)}' not found\"}}";

					// Find the referenced object
					var refGO = FindGO(refValue);
					if (refGO == null) return $"{{\"error\":\"reference object '{Esc(refValue)}' not found\"}}";

					// Determine what to assign based on property type
					if (prop.propertyType == SerializedPropertyType.ObjectReference)
					{
						// Get the expected type from the field
						var fieldType = prop.type.Replace("PPtr<", "").Replace(">", "").Replace("$", "");

						if (fieldType == "GameObject")
						{
							prop.objectReferenceValue = refGO;
						}
						else
						{
							// Find component of the expected type
							var refComponent = refGO.GetComponent(fieldType);
							if (refComponent == null)
							{
								// Try all components for matching type name
								foreach (var c in refGO.GetComponents<Component>())
								{
									if (c != null && c.GetType().Name == fieldType)
									{
										refComponent = c;
										break;
									}
								}
							}
							if (refComponent != null)
								prop.objectReferenceValue = refComponent;
							else
								return $"{{\"error\":\"component of type '{Esc(fieldType)}' not found on '{Esc(refValue)}'\"}}";
						}
						so.ApplyModifiedProperties();
						return "{\"ok\":true}";
					}
					return "{\"error\":\"property is not an object reference\"}";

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

					// RectTransform 프로퍼티 제한 (AI 실수 방지)
					if (setCompName == "RectTransform" && setProp != "anchoredPosition" && setProp != "sizeDelta")
						return $"{{\"error\":\"RectTransform은 anchoredPosition, sizeDelta만 설정 가능합니다. (AI 실수 방지용 제한)\"}}";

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

				case "set_asset_ref":
					// Set SerializeField to asset reference (prefab, sprite, etc.)
					var assetCompName = req["component"]?.ToString() ?? "";
					var assetProp = req["property"]?.ToString() ?? "";
					var assetPath = req["path"]?.ToString() ?? "";

					var assetComp = target.GetComponent(assetCompName);
					if (assetComp == null) return "{\"error\":\"component not found\"}";

					var assetSo = new SerializedObject(assetComp);
					var assetSerializedProp = assetSo.FindProperty(assetProp);
					if (assetSerializedProp == null) return $"{{\"error\":\"property '{Esc(assetProp)}' not found\"}}";

					var asset = AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(assetPath);
					if (asset == null) return $"{{\"error\":\"asset at '{Esc(assetPath)}' not found\"}}";

					assetSerializedProp.objectReferenceValue = asset;
					assetSo.ApplyModifiedProperties();
					return "{\"ok\":true}";

				default:
					return "{\"error\":\"use list/add/remove/get/set/move_up/move_down\"}";
			}
		}

		private static Type GetComponentType(string name)
		{
			if (string.IsNullOrEmpty(name)) return null;

			// Search all loaded assemblies for exact name match
			foreach (var assembly in System.AppDomain.CurrentDomain.GetAssemblies())
			{
				try
				{
					foreach (var type in assembly.GetTypes())
					{
						if (type.Name == name && typeof(Component).IsAssignableFrom(type))
							return type;
					}
				}
				catch { } // Skip assemblies that can't be reflected
			}

			return null;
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

				case "create":
					// 씬에 있는 GameObject를 프리팹으로 저장
					var sourceGO = FindGO(req["target"]?.ToString() ?? "");
					if (sourceGO == null) return "{\"error\":\"target not found\"}";
					if (string.IsNullOrEmpty(path)) return "{\"error\":\"path required\"}";

					// 디렉토리 생성
					var dir = System.IO.Path.GetDirectoryName(path);
					if (!string.IsNullOrEmpty(dir) && !System.IO.Directory.Exists(dir))
						System.IO.Directory.CreateDirectory(dir);

					// 스크립트 필드 ↔ 자식 오브젝트 자동 연결
					AutoWireSerializedFields(sourceGO);

					PrefabUtility.SaveAsPrefabAsset(sourceGO, path);
					AssetDatabase.Refresh();
					return "{\"ok\":true}";

				default:
					return "{\"error\":\"use instantiate/open/save/close/create\"}";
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

		// ==================== HIERARCHY ====================
		private static string HandleHierarchy(JObject req)
		{
			var op = req["name"]?.ToString() ?? "";
			var target = req["target"]?.ToString() ?? "";

			switch (op)
			{
				case "get_tree":
					// 전체 계층 구조를 JSON 트리로 반환
					var sb = new StringBuilder();
					sb.Append("{\"hierarchy\":[");
					var roots = new List<GameObject>();

					var stage = PrefabStageUtility.GetCurrentPrefabStage();
					if (stage != null)
					{
						roots.Add(stage.prefabContentsRoot);
					}
					else
					{
						foreach (var go in SceneManager.GetActiveScene().GetRootGameObjects())
							roots.Add(go);
					}

					for (int i = 0; i < roots.Count; i++)
					{
						if (i > 0) sb.Append(",");
						BuildHierarchyJson(roots[i].transform, sb);
					}
					sb.Append("]}");
					return sb.ToString();

				default:
					return "{\"error\":\"use get_tree\"}";
			}
		}

		private static void BuildHierarchyJson(Transform t, StringBuilder sb)
		{
			sb.Append($"{{\"name\":\"{Esc(t.name)}\",\"active\":{t.gameObject.activeSelf.ToString().ToLower()}");
			if (t.childCount > 0)
			{
				sb.Append(",\"children\":[");
				for (int i = 0; i < t.childCount; i++)
				{
					if (i > 0) sb.Append(",");
					BuildHierarchyJson(t.GetChild(i), sb);
				}
				sb.Append("]");
			}
			sb.Append("}");
		}

		// ==================== ASSET ====================
		private static string HandleAsset(JObject req)
		{
			var op = req["name"]?.ToString() ?? "";
			var path = req["path"]?.ToString() ?? "";
			var target = req["target"]?.ToString() ?? "";

			switch (op)
			{
				case "list":
					// 폴더 내 에셋 목록
					if (string.IsNullOrEmpty(path)) return "{\"error\":\"path required\"}";
					var guids = AssetDatabase.FindAssets("", new[] { path });
					var assets = new List<string>();
					foreach (var guid in guids)
					{
						var assetPath = AssetDatabase.GUIDToAssetPath(guid);
						// 직접 자식만 (하위 폴더 제외)
						if (System.IO.Path.GetDirectoryName(assetPath).Replace("\\", "/") == path.TrimEnd('/'))
							assets.Add(Esc(assetPath));
					}
					return $"{{\"assets\":[{string.Join(",", assets.ConvertAll(a => $"\"{a}\""))}]}}";

				case "list_recursive":
					// 폴더 내 모든 에셋 (재귀)
					if (string.IsNullOrEmpty(path)) return "{\"error\":\"path required\"}";
					var guidsR = AssetDatabase.FindAssets("", new[] { path });
					var assetsR = new List<string>();
					foreach (var guid in guidsR)
						assetsR.Add(Esc(AssetDatabase.GUIDToAssetPath(guid)));
					return $"{{\"assets\":[{string.Join(",", assetsR.ConvertAll(a => $"\"{a}\""))}]}}";

				case "get_path":
					// GameObject의 프리팹 경로
					var go = FindGO(target);
					if (go == null) return "{\"error\":\"target not found\"}";
					var prefabPath = PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(go);
					return $"{{\"path\":\"{Esc(prefabPath ?? "")}\",\"isPrefab\":{(!string.IsNullOrEmpty(prefabPath)).ToString().ToLower()}}}";

				case "get_compile_status":
					// 컴파일 상태
					return $"{{\"isCompiling\":{EditorApplication.isCompiling.ToString().ToLower()}}}";

				case "dump_component":
					// 컴포넌트의 모든 SerializeField 덤프
					var dumpGO = FindGO(target);
					if (dumpGO == null) return "{\"error\":\"target not found\"}";
					var compName = req["component"]?.ToString() ?? "";
					var dumpComp = dumpGO.GetComponent(compName);
					if (dumpComp == null) return "{\"error\":\"component not found\"}";

					var so = new SerializedObject(dumpComp);
					var prop = so.GetIterator();
					var props = new List<string>();
					while (prop.NextVisible(true))
					{
						var valStr = GetSerializedPropertyValue(prop);
						props.Add($"\"{Esc(prop.name)}\":\"{Esc(valStr)}\"");
					}
					return $"{{{string.Join(",", props)}}}";

				default:
					return "{\"error\":\"use list/list_recursive/get_path/get_compile_status/dump_component\"}";
			}
		}

		private static string GetSerializedPropertyValue(SerializedProperty prop)
		{
			switch (prop.propertyType)
			{
				case SerializedPropertyType.Integer: return prop.intValue.ToString();
				case SerializedPropertyType.Boolean: return prop.boolValue.ToString();
				case SerializedPropertyType.Float: return prop.floatValue.ToString();
				case SerializedPropertyType.String: return prop.stringValue ?? "";
				case SerializedPropertyType.ObjectReference: return prop.objectReferenceValue?.name ?? "null";
				case SerializedPropertyType.Enum: return prop.enumNames.Length > prop.enumValueIndex && prop.enumValueIndex >= 0 ? prop.enumNames[prop.enumValueIndex] : prop.enumValueIndex.ToString();
				case SerializedPropertyType.Vector2: return $"{prop.vector2Value.x},{prop.vector2Value.y}";
				case SerializedPropertyType.Vector3: return $"{prop.vector3Value.x},{prop.vector3Value.y},{prop.vector3Value.z}";
				case SerializedPropertyType.Color: return $"{prop.colorValue.r},{prop.colorValue.g},{prop.colorValue.b},{prop.colorValue.a}";
				default: return prop.propertyType.ToString();
			}
		}

		// ==================== UI CREATION HELPERS ====================
		private static UnityEngine.UI.DefaultControls.Resources GetDefaultResources()
		{
			return new UnityEngine.UI.DefaultControls.Resources
			{
				standard = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd"),
				background = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd"),
				inputField = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/InputFieldBackground.psd"),
				knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd"),
				checkmark = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Checkmark.psd"),
				dropdown = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/DropdownArrow.psd"),
				mask = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UIMask.psd")
			};
		}

		private static TMPro.TMP_DefaultControls.Resources ConvertToTMPResources(UnityEngine.UI.DefaultControls.Resources resources)
		{
			return new TMPro.TMP_DefaultControls.Resources
			{
				standard = resources.standard,
				background = resources.background,
				inputField = resources.inputField,
				knob = resources.knob,
				checkmark = resources.checkmark,
				dropdown = resources.dropdown,
				mask = resources.mask
			};
		}

		private static GameObject CreateToggleTMP(UnityEngine.UI.DefaultControls.Resources resources)
		{
			// Toggle with TMP Label (based on DefaultControls.CreateToggle)
			GameObject toggleRoot = new GameObject("Toggle", typeof(RectTransform), typeof(UnityEngine.UI.Toggle));
			var rt = toggleRoot.GetComponent<RectTransform>();
			rt.sizeDelta = new Vector2(160, 20);

			GameObject background = new GameObject("Background", typeof(RectTransform), typeof(UnityEngine.UI.Image));
			background.transform.SetParent(toggleRoot.transform, false);
			var bgImage = background.GetComponent<UnityEngine.UI.Image>();
			bgImage.sprite = resources.standard;
			bgImage.type = UnityEngine.UI.Image.Type.Sliced;
			bgImage.color = new Color(1, 1, 1, 1);
			var bgRect = background.GetComponent<RectTransform>();
			bgRect.anchorMin = new Vector2(0f, 1f);
			bgRect.anchorMax = new Vector2(0f, 1f);
			bgRect.anchoredPosition = new Vector2(10f, -10f);
			bgRect.sizeDelta = new Vector2(20f, 20f);

			GameObject checkmark = new GameObject("Checkmark", typeof(RectTransform), typeof(UnityEngine.UI.Image));
			checkmark.transform.SetParent(background.transform, false);
			var checkImage = checkmark.GetComponent<UnityEngine.UI.Image>();
			checkImage.sprite = resources.checkmark;
			var checkRect = checkmark.GetComponent<RectTransform>();
			checkRect.anchorMin = new Vector2(0.5f, 0.5f);
			checkRect.anchorMax = new Vector2(0.5f, 0.5f);
			checkRect.anchoredPosition = Vector2.zero;
			checkRect.sizeDelta = new Vector2(20f, 20f);

			// TMP Label instead of Legacy Text
			GameObject label = new GameObject("Label", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI));
			label.transform.SetParent(toggleRoot.transform, false);
			var labelText = label.GetComponent<TMPro.TextMeshProUGUI>();
			labelText.text = "Toggle";
			labelText.fontSize = 14;
			labelText.color = Color.white;
			labelText.alignment = TMPro.TextAlignmentOptions.Left;
			var labelRect = label.GetComponent<RectTransform>();
			labelRect.anchorMin = Vector2.zero;
			labelRect.anchorMax = Vector2.one;
			labelRect.offsetMin = new Vector2(23f, 1f);
			labelRect.offsetMax = new Vector2(-5f, -2f);

			var toggle = toggleRoot.GetComponent<UnityEngine.UI.Toggle>();
			toggle.isOn = true;
			toggle.graphic = checkImage;
			toggle.targetGraphic = bgImage;

			return toggleRoot;
		}

		/// <summary>
		/// 스크립트의 SerializeField와 자식 오브젝트를 자동 연결
		/// 필드명에서 언더스코어와 대소문자를 무시하고 자식 오브젝트명과 매칭
		/// 예: _stageImage → StageImage, _lockOverlay → LockOverlay
		/// </summary>
		private static void AutoWireSerializedFields(GameObject go)
		{
			var components = go.GetComponents<Component>();
			foreach (var comp in components)
			{
				if (comp == null) continue;
				var compType = comp.GetType();

				// Unity 내장 컴포넌트 스킵 (UnityEngine 네임스페이스)
				if (compType.Namespace != null && compType.Namespace.StartsWith("UnityEngine")) continue;
				if (compType.Namespace != null && compType.Namespace.StartsWith("TMPro")) continue;

				var so = new SerializedObject(comp);
				var prop = so.GetIterator();

				while (prop.NextVisible(true))
				{
					// ObjectReference 타입만 처리
					if (prop.propertyType != SerializedPropertyType.ObjectReference) continue;
					// 이미 값이 있으면 스킵
					if (prop.objectReferenceValue != null) continue;

					// 필드명 정규화: _ 제거, 소문자 변환
					var fieldName = prop.name.TrimStart('_').ToLower();

					// 자식 오브젝트에서 매칭되는 이름 찾기
					var matchedChild = FindChildByNormalizedName(go.transform, fieldName);
					if (matchedChild == null) continue;

					// 필드 타입 확인
					var fieldType = prop.type.Replace("PPtr<", "").Replace(">", "").Replace("$", "");

					if (fieldType == "GameObject")
					{
						prop.objectReferenceValue = matchedChild.gameObject;
					}
					else if (fieldType == "Transform")
					{
						prop.objectReferenceValue = matchedChild;
					}
					else
					{
						// 컴포넌트 타입 찾기
						var matchedComp = matchedChild.GetComponent(fieldType);
						if (matchedComp != null)
							prop.objectReferenceValue = matchedComp;
					}
				}
				so.ApplyModifiedProperties();
			}
		}

		private static Transform FindChildByNormalizedName(Transform parent, string normalizedName)
		{
			// 자기 자신도 포함 (Toggle 참조 시 자기 자신일 수 있음)
			if (parent.name.ToLower().Replace("_", "") == normalizedName)
				return parent;

			foreach (Transform child in parent)
			{
				var childNormalized = child.name.ToLower().Replace("_", "").Replace(" ", "");
				if (childNormalized == normalizedName)
					return child;

				// 재귀 검색
				var found = FindChildByNormalizedName(child, normalizedName);
				if (found != null)
					return found;
			}
			return null;
		}
	}
}
