using UnityEngine;
using UnityEditor;
using System.IO;

public class IconGenerator : EditorWindow
{
	private GameObject _targetObject;
	private string _savePath = "Assets/Resources/Icons";
	private int _iconSize = 512;
	private Color _backgroundColor = new Color(0, 0, 0, 0); // Transparent default

	// Camera Controls
	private Vector3 _previewRotation = new Vector3(0, 135, 0);
	private Vector3 _previewPositionOffset = Vector3.zero; // Local offset for the object
	private bool _isOrthographic = false;
	private float _fieldOfView = 30f;
	private float _orthographicSize = 1.0f;
	private float _cameraDistance = 2.0f;

	// Quality Settings
	private int _antiAliasing = 8; // 1, 2, 4, 8

	// Particle Settings
	private float _particleSimulationTime = 0.5f;

	// Scene Objects
	private GameObject _spawnedObject;
	private GameObject _cameraRoot;
	private Camera _captureCamera;
	private Light _previewLight; // Optional dedicated light

	// Setup Location (Hidden far away or user defined? Let's hide it far down)
	// Using a very far location to avoid interfering with main scene content,
	// but close enough to maybe share global volume if global.
	// Ideally we spawn at (0, -1000, 0).
	private Vector3 _spawnOrigin = new Vector3(0, -9999, 0);

	[MenuItem("Tools/IconGenerator")]
	public static void ShowWindow()
	{
		GetWindow<IconGenerator>("Icon Generator");
	}

	private void OnEnable()
	{
		// Init logic if needed
	}

	private void OnDisable()
	{
		CleanupSceneObjects();
	}

	private void CleanupSceneObjects()
	{
		if (_spawnedObject != null) DestroyImmediate(_spawnedObject);
		if (_cameraRoot != null) DestroyImmediate(_cameraRoot);
		// Light is child of camera root usually or separate, we'll put it in camera root
	}

	private void CreateSceneRig()
	{
		if (_cameraRoot == null)
		{
			_cameraRoot = new GameObject("IconGenerator_Rig");
			_cameraRoot.transform.position = _spawnOrigin;
			_cameraRoot.hideFlags = HideFlags.HideAndDontSave;

			// Camera
			GameObject camObj = new GameObject("CaptureCamera");
			camObj.transform.SetParent(_cameraRoot.transform);
			camObj.transform.localPosition = Vector3.zero;
			_captureCamera = camObj.AddComponent<Camera>();
			_captureCamera.cameraType = CameraType.Game; // Act like a game camera to pick up PostProcessing
			_captureCamera.clearFlags = CameraClearFlags.SolidColor;
			_captureCamera.backgroundColor = _backgroundColor;
			// Force rendering path if needed? Usually Use Graphics Settings

			// Light (Directional) - Optional, just to ensure we see something if scene is dark
			GameObject lightObj = new GameObject("PreviewLight");
			lightObj.transform.SetParent(_cameraRoot.transform);
			_previewLight = lightObj.AddComponent<Light>();
			_previewLight.type = LightType.Directional;
			_previewLight.intensity = 1.0f;
			lightObj.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
		}
	}

	private void UpdatePreviewObject()
	{
		if (_spawnedObject != null) DestroyImmediate(_spawnedObject);

		if (_targetObject != null)
		{
			_spawnedObject = Instantiate(_targetObject, _cameraRoot.transform);
			_spawnedObject.transform.localPosition = Vector3.zero;
			_spawnedObject.transform.localRotation = Quaternion.identity;
			_spawnedObject.hideFlags = HideFlags.HideAndDontSave;

			// Enforce Layer to ensure visibility
			SetLayerRecursively(_spawnedObject, 0); // Default Layer
		}
	}

	private void SetLayerRecursively(GameObject obj, int newLayer)
	{
		obj.layer = newLayer;
		foreach (Transform child in obj.transform)
		{
			SetLayerRecursively(child.gameObject, newLayer);
		}
	}

	private void OnGUI()
	{
		GUILayout.Label("Icon Generator (Scene Capture)", EditorStyles.boldLabel);

		EditorGUI.BeginChangeCheck();
		_targetObject = (GameObject)EditorGUILayout.ObjectField("Target Object", _targetObject, typeof(GameObject), false);
		if (EditorGUI.EndChangeCheck())
		{
			CleanupSceneObjects(); // Reset rig
			CreateSceneRig();
			UpdatePreviewObject();
		}

		_savePath = EditorGUILayout.TextField("Save Path", _savePath);
		_iconSize = EditorGUILayout.IntField("Icon Size", _iconSize);
		_backgroundColor = EditorGUILayout.ColorField("Background Color", _backgroundColor);

		// Settings
		GUILayout.Space(10);
		GUILayout.Label("Camera & Preview", EditorStyles.boldLabel);
		_previewRotation = EditorGUILayout.Vector3Field("Object Rotation", _previewRotation);
		_previewPositionOffset = EditorGUILayout.Vector3Field("Position Offset", _previewPositionOffset);

		_isOrthographic = EditorGUILayout.Toggle("Orthographic", _isOrthographic);
		if (_isOrthographic)
			_orthographicSize = EditorGUILayout.Slider("Ortho Size", _orthographicSize, 0.1f, 10f);
		else
			_fieldOfView = EditorGUILayout.Slider("FOV", _fieldOfView, 1f, 179f);

		_cameraDistance = EditorGUILayout.Slider("Distance Multiplier", _cameraDistance, 0.1f, 10f);

		// Quality
		GUILayout.Space(5);
		_antiAliasing = EditorGUILayout.IntPopup("Anti-Aliasing", _antiAliasing, new string[] { "None", "2x", "4x", "8x" }, new int[] { 1, 2, 4, 8 });

		// Particle
		GUILayout.Space(5);
		_particleSimulationTime = EditorGUILayout.Slider("Particle Sim Time", _particleSimulationTime, 0f, 5f);


		GUILayout.Space(10);
		if (GUILayout.Button("Generate Icon", GUILayout.Height(30)))
		{
			GenerateIcon();
		}

		// Preview Area
		if (_targetObject != null)
		{
			if (_cameraRoot == null)
			{
				CreateSceneRig();
				UpdatePreviewObject();
			}

			DrawPreview();
		}
	}

	private void DrawPreview()
	{
		Rect previewRect = GUILayoutUtility.GetRect(_iconSize, _iconSize);
		// Keep ratio
		if (previewRect.width < _iconSize) previewRect.height = previewRect.width;

		// Draw Area Background (Checkerboard or dark box)
		EditorGUI.DrawRect(previewRect, new Color(0.15f, 0.15f, 0.15f, 1f));

		if (_captureCamera == null || _spawnedObject == null) return;

		// Apply properties every frame to be responsive
		UpdateCameraTransform();

		// Simulate particles
		SimulateParticles();

		// Render to temporary RT
		RenderTexture rt = RenderTexture.GetTemporary(_iconSize, _iconSize, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, _antiAliasing);
		_captureCamera.targetTexture = rt;
		_captureCamera.Render();
		_captureCamera.targetTexture = null;

		// Draw in GUI
		GUI.DrawTexture(previewRect, rt, ScaleMode.ScaleToFit, true);

		// Draw Border
		Color borderColor = Color.gray;
		float borderSize = 1f;
		EditorGUI.DrawRect(new Rect(previewRect.x, previewRect.y, previewRect.width, borderSize), borderColor); // Top
		EditorGUI.DrawRect(new Rect(previewRect.x, previewRect.y + previewRect.height - borderSize, previewRect.width, borderSize), borderColor); // Bottom
		EditorGUI.DrawRect(new Rect(previewRect.x, previewRect.y, borderSize, previewRect.height), borderColor); // Left
		EditorGUI.DrawRect(new Rect(previewRect.x + previewRect.width - borderSize, previewRect.y, borderSize, previewRect.height), borderColor); // Right

		RenderTexture.ReleaseTemporary(rt);
	}

	private void UpdateCameraTransform()
	{
		if (_spawnedObject == null) return;

		// 1. Rotate Object
		_spawnedObject.transform.localRotation = Quaternion.Euler(_previewRotation);
		// 2. Position Object (Pan)
		_spawnedObject.transform.localPosition = _previewPositionOffset; // Move object visually

		// 3. Setup Camera
		_captureCamera.backgroundColor = _backgroundColor;
		_captureCamera.clearFlags = CameraClearFlags.SolidColor;
		_captureCamera.orthographic = _isOrthographic;
		if (_isOrthographic) _captureCamera.orthographicSize = _orthographicSize;
		else _captureCamera.fieldOfView = _fieldOfView;

		// Calculate Bounds
		Bounds bounds = new Bounds(_spawnedObject.transform.position, Vector3.zero);
		Renderer[] renderers = _spawnedObject.GetComponentsInChildren<Renderer>();
		foreach (Renderer r in renderers) bounds.Encapsulate(r.bounds);

		// Auto-distance
		float maxDim = Mathf.Max(bounds.size.x, bounds.size.y, bounds.size.z);
		if (maxDim < 0.1f) maxDim = 1f;
		float dist = maxDim * 2f * _cameraDistance;

		Vector3 camLocalPos = new Vector3(0, 0, -dist);
		_captureCamera.transform.localPosition = camLocalPos;
		_captureCamera.transform.LookAt(_cameraRoot.transform.position);
	}

	private void SimulateParticles()
	{
		if (_spawnedObject == null) return;

		ParticleSystem[] particles = _spawnedObject.GetComponentsInChildren<ParticleSystem>();
		foreach (var ps in particles)
		{
			ps.Clear();
			ps.Simulate(_particleSimulationTime, true, true);
		}
	}

	private void GenerateIcon()
	{
		if (_targetObject == null) return;

		if (!Directory.Exists(_savePath)) Directory.CreateDirectory(_savePath);

		UpdateCameraTransform();
		SimulateParticles();

		RenderTexture rt = RenderTexture.GetTemporary(_iconSize, _iconSize, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.Default, _antiAliasing);
		_captureCamera.targetTexture = rt;
		_captureCamera.Render();

		RenderTexture.active = rt;
		Texture2D tex = new Texture2D(_iconSize, _iconSize, TextureFormat.RGBA32, false);
		tex.ReadPixels(new Rect(0, 0, _iconSize, _iconSize), 0, 0);
		tex.Apply();

		RenderTexture.active = null;
		_captureCamera.targetTexture = null;
		RenderTexture.ReleaseTemporary(rt);

		byte[] bytes = tex.EncodeToPNG();
		string fileName = _targetObject.name + "_Icon.png";
		string fullPath = Path.Combine(_savePath, fileName);

		int counter = 1;
		while (File.Exists(fullPath))
		{
			fileName = $"{_targetObject.name}_Icon_{counter}.png";
			fullPath = Path.Combine(_savePath, fileName);
			counter++;
		}

		File.WriteAllBytes(fullPath, bytes);
		AssetDatabase.Refresh();

		Debug.Log($"Icon saved to: {fullPath}");
		Object obj = AssetDatabase.LoadAssetAtPath<Object>(fullPath);
		EditorGUIUtility.PingObject(obj);
	}
}
