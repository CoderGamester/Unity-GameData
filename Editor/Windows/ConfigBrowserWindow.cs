using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace GameLovers.GameData.Editor
{
	/// <summary>
	/// Editor window that provides a unified interface for browsing, validating, and migrating config data.
	/// Access via <c>Tools/GameLovers/Game Data/Config Browser</c>.
	/// </summary>
	/// <remarks>
	/// <para>The Browse tab displays a tree view of all configs in the assigned provider with JSON preview and validation.</para>
	/// <para>The Migrations tab (visible only when migrations exist) shows migration status and provides in-memory preview.</para>
	/// </remarks>
	public sealed class ConfigBrowserWindow : EditorWindow
	{
		private ConfigBrowserView _view;
		private ProviderMenuController _providerMenuController;

		private (ulong Revision, int TypeCount, int TotalCount)? _renderedContent;

		private ValidationFilter _validationFilter = ValidationFilter.All();
		private ConfigEntryKey _selectedEntry;

		/// <summary>
		/// Opens the Config Browser window.
		/// </summary>
		[MenuItem("Tools/GameLovers/Game Data/Config Browser", priority = 100)]
		public static void ShowWindow()
		{
			var window = GetWindow<ConfigBrowserWindow>("Config Browser");
			window.minSize = new Vector2(720, 420);
			window.Show();
		}

		private void OnEnable()
		{
			EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
		}

		private void OnDisable()
		{
			EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
		}

		/// <summary>
		/// Creates the UI Toolkit GUI when the window is opened or reloaded.
		/// </summary>
		public void CreateGUI()
		{
			_view = new ConfigBrowserView(rootVisualElement);
			_providerMenuController = new ProviderMenuController(_view);
			_providerMenuController.ProviderChanged += OnProviderChanged;

			_view.SearchChanged += _ => RefreshTree();
			_view.ValidateAllRequested += OnValidateAllRequested;
			_view.ExportAllRequested += ExportAllJson;
			_view.ValidateSelectedRequested += OnValidateSelectedRequested;
			_view.ExportSelectedRequested += ExportSelectedJson;
			_view.ClearValidationFilterRequested += OnClearValidationFilterRequested;
			_view.TreeSelectionChanged += OnTreeSelectionChanged;
			_view.ValidationRowClicked += OnValidationRowClicked;
			_view.TabChanged += SetActiveTab;

			rootVisualElement.schedule.Execute(RefreshProviderList).Every(250);
			RefreshProviderList();
			RefreshAll();
		}

		private void OnPlayModeStateChanged(PlayModeStateChange state)
		{
			var isGuiInitialized = _view != null && _view.IsInitialized;

			// Clear selection when entering or exiting play mode to avoid stale references
			if (state == PlayModeStateChange.ExitingEditMode || state == PlayModeStateChange.ExitingPlayMode)
			{
				_providerMenuController?.ClearSelection();

				if (isGuiInitialized)
				{
					RefreshAll();
				}
			}
			else if (state == PlayModeStateChange.EnteredPlayMode || state == PlayModeStateChange.EnteredEditMode)
			{
				if (isGuiInitialized)
				{
					// Refresh to pick up newly registered providers or clear stale state
					RefreshProviderList();
					RefreshAll();
				}
			}
		}

		private void OnProviderChanged()
		{
			if (_view != null && _view.IsInitialized)
			{
				RefreshAll();
			}
		}

		private void RefreshProviderList()
		{
			_providerMenuController.RefreshSnapshots();

			if (GetContentStamp(_providerMenuController.Provider) != _renderedContent)
			{
				RefreshTree();
			}
		}

		private static (ulong Revision, int TypeCount, int TotalCount)? GetContentStamp(IConfigsProvider provider)
		{
			if (provider is ConfigsProvider configsProvider)
			{
				return (configsProvider.ContentRevision, 0, 0);
			}

			if (provider == null)
			{
				return null;
			}

			var (typeCount, totalCount) = ConfigsEditorUtil.ComputeConfigCounts(provider);
			return (0, typeCount, totalCount);
		}

		private void SetActiveTab(bool isBrowse)
		{
			_view.SetActiveTab(isBrowse);

			// Keep migration panel updated when switching.
			if (!isBrowse)
			{
				_view.MigrationPanel.SetProvider(_providerMenuController.Provider);
			}
		}

		private void RefreshAll()
		{
			_selectedEntry = default;
			RefreshTree();
			_view.SetValidationResults(new List<ValidationErrorInfo>(), _validationFilter, _providerMenuController.Provider != null);
			RefreshMigrationsVisibility();
			SetActiveTab(isBrowse: true);
		}

		private void RefreshMigrationsVisibility()
		{
			// Migrations tab is always visible; empty state is handled by MigrationPanelElement.
			_view.MigrationPanel.SetProvider(_providerMenuController.Provider);
		}

		private void RefreshTree()
		{
			var provider = _providerMenuController.Provider;
			var items = ConfigTreeBuilder.BuildTreeItems(provider, _view.SearchText);
			var key = _selectedEntry;
			var itemId = key.IsValid
				? ConfigTreeBuilder.FindTreeItemIdForEntry(items, key.Type, key.Id, key.Kind)
				: null;

			_renderedContent = GetContentStamp(provider);
			if (!itemId.HasValue)
			{
				_selectedEntry = default;
			}

			_view.SetTreeItems(items, itemId);
			RefreshSelection();
		}

		private void OnTreeSelectionChanged(IEnumerable<object> selected)
		{
			_selectedEntry = selected.FirstOrDefault() is ConfigNode node && node.Kind == ConfigNodeKind.Entry
				? node.Key
				: default;
			RefreshSelection();
		}

		private void RefreshSelection()
		{
			var selection = ConfigsEditorUtil.ResolveSelection(_providerMenuController.Provider, _selectedEntry);
			if (!selection.IsValid)
			{
				_view.SetSelection(default, string.Empty, string.Empty);
				return;
			}

			_view.SetSelection(selection, selection.Key.DisplayName, ConfigExportService.ToJson(selection.Value));
		}

		private void OnValidateAllRequested()
		{
			_validationFilter = ValidationFilter.All();
			var errors = ConfigValidationService.ValidateAll(_providerMenuController.Provider);
			_view.SetValidationResults(errors, _validationFilter, _providerMenuController.Provider != null);
		}

		private void OnValidateSelectedRequested()
		{
			var selection = ConfigsEditorUtil.ResolveSelection(_providerMenuController.Provider, _selectedEntry);
			if (!selection.IsValid)
			{
				return;
			}

			_validationFilter = ValidationFilter.Single(selection.Key.Type, selection.Key.Id);
			var errors = ConfigValidationService.ValidateSingle(selection);
			_view.SetValidationResults(errors, _validationFilter, true);
		}

		private void OnClearValidationFilterRequested()
		{
			_validationFilter = ValidationFilter.All();
			var errors = ConfigValidationService.ValidateAll(_providerMenuController.Provider);
			_view.SetValidationResults(errors, _validationFilter, _providerMenuController.Provider != null);
		}

		private void OnValidationRowClicked(string configTypeName, int? configId)
		{
			// Best-effort: select matching node in tree by scanning visible items.
			var provider = _providerMenuController.Provider;
			if (provider == null) return;
			var targetType = provider.GetAllConfigs().Keys.FirstOrDefault(t => t.Name == configTypeName);
			if (targetType == null) return;

			var roots = ConfigTreeBuilder.BuildTreeItems(provider, _view.SearchText);
			var kind = configId.HasValue ? ConfigKind.Collection : ConfigKind.Singleton;
			var itemId = ConfigTreeBuilder.FindTreeItemIdForEntry(roots, targetType, configId.GetValueOrDefault(), kind);
			if (itemId.HasValue)
			{
				_view.SetTreeItems(roots);
				_view.SelectTreeItem(itemId.Value);
			}
		}

		private void ExportAllJson()
		{
			var provider = _providerMenuController.Provider;
			if (provider == null)
			{
				EditorUtility.DisplayDialog("Export JSON", "No provider selected.\nEnter Play Mode and create a ConfigsProvider.", "OK");
				return;
			}

			var json = ConfigExportService.ExportProviderToJson(provider);
			var path = EditorUtility.SaveFilePanel("Export All Configs JSON", Application.dataPath, "configs.json", "json");
			if (string.IsNullOrWhiteSpace(path))
			{
				return;
			}

			System.IO.File.WriteAllText(path, json);
			EditorUtility.RevealInFinder(path);
		}

		private void ExportSelectedJson()
		{
			var selection = ConfigsEditorUtil.ResolveSelection(_providerMenuController.Provider, _selectedEntry);
			if (!selection.IsValid)
			{
				EditorUtility.DisplayDialog("Export JSON", "No config selected.", "OK");
				return;
			}

			var key = selection.Key;
			var typeName = key.Type.Name;
			var fileName = key.IsSingleton ? $"{typeName}.json" : $"{typeName}_{key.Id}.json";

			var json = ConfigExportService.ToJson(selection.Value);
			var path = EditorUtility.SaveFilePanel("Export Config JSON", Application.dataPath, fileName, "json");
			if (string.IsNullOrWhiteSpace(path))
			{
				return;
			}

			System.IO.File.WriteAllText(path, json);
			EditorUtility.RevealInFinder(path);
		}
	}
}
