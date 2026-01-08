using UnityEngine;
using TMPro;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;
using System.Collections;
using UnityEngine.ResourceManagement.AsyncOperations;

public class LocalizedTextUpdater : MonoBehaviour
{
	public string TableName = "UI_Text";
	public string EntryKey;

	private TextMeshProUGUI _tmpText;

	void Awake()
	{
		_tmpText = GetComponent<TextMeshProUGUI>();
		if (_tmpText == null)
		{
			Debug.LogWarning($"LocalizedTextUpdater on {gameObject.name} requires a TextMeshProUGUI component.");
			enabled = false;
			return;
		}
		UpdateLocalizedText();
	}

	public void UpdateLocalizedText()
	{
		StartCoroutine(LoadAndSetLocalizedText());
	}

	IEnumerator LoadAndSetLocalizedText()
	{
		yield return LocalizationSettings.InitializationOperation;

		var tableLoadHandle = LocalizationSettings.StringDatabase.GetTableAsync(TableName);
		yield return tableLoadHandle;

		if (tableLoadHandle.Status == AsyncOperationStatus.Succeeded)
		{
			StringTable table = tableLoadHandle.Result;
			if (table != null)
			{
				var entry = table.GetEntry(EntryKey);
				if (entry != null)
				{
					_tmpText.text = entry.LocalizedValue;
				}
				else
				{
					Debug.LogWarning($"LocalizedTextUpdater: Entry key '{EntryKey}' not found in table '{TableName}'.");
					_tmpText.text = $"KeyNotFound: {EntryKey}";
				}
			}
			else
			{
				Debug.LogWarning($"LocalizedTextUpdater: String Table '{TableName}' not found.");
				_tmpText.text = $"TableNotFound: {TableName}";
			}
		}
		else
		{
			Debug.LogError($"LocalizedTextUpdater: Failed to load String Table '{TableName}'. Error: {tableLoadHandle.OperationException?.Message}");
			_tmpText.text = $"ErrorLoadingTable: {TableName}";
		}
	}
}
