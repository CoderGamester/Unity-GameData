using System;
using System.Collections.Generic;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

namespace GameLovers.GameData.Editor
{
	/// <summary>
	/// Constructs and manages the entire Config Browser UI layout using UI Toolkit.
	/// Exposes events for user interactions (search, validate, export, tab switching, tree selection)
	/// that <see cref="ConfigBrowserWindow"/> subscribes to. This class is purely presentational.
	/// </summary>
	internal sealed class ConfigBrowserView
	{
		private Toolbar _toolbar;
		private ToolbarMenu _providerMenu;
		private ToolbarToggle _browseTab;
		private ToolbarToggle _migrationsTab;

		private Toolbar _browseActionBar;
		private ToolbarSearchField _searchField;
		private Button _validateAllButton;
		private Button _exportAllButton;

		private VisualElement _browseRoot;
		private VisualElement _migrationsRoot;
		private MigrationPanelElement _migrationPanel;

		private TreeView _treeView;
		private JsonViewerElement _jsonViewer;
		private Label _detailsHeader;
		private Button _validateSelectedButton;
		private Button _exportSelectedButton;

		private VisualElement _validationPanel;
		private Label _validationHeaderLabel;
		private Button _clearValidationFilterButton;
		private ScrollView _validationList;

		public event Action<string> SearchChanged;
		public event Action ValidateAllRequested;
		public event Action ExportAllRequested;
		public event Action ValidateSelectedRequested;
		public event Action ExportSelectedRequested;
		public event Action ClearValidationFilterRequested;
		/// <summary>Raised with the newly selected config nodes.</summary>
		public event Action<IEnumerable<object>> TreeSelectionChanged;
		/// <summary>Raised with the config name and optional row index of a clicked validation error.</summary>
		public event Action<string, int?> ValidationRowClicked;
		public event Action<bool> TabChanged;

		public ConfigBrowserView(VisualElement root)
		{
			Build(root);
		}

		/// <summary>Returns true after <see cref="Build"/> has completed.</summary>
		public bool IsInitialized => _detailsHeader != null;

		public Toolbar Toolbar => _toolbar;
		public ToolbarMenu ProviderMenu => _providerMenu;
		public VisualElement BrowseRoot => _browseRoot;
		public VisualElement MigrationsRoot => _migrationsRoot;
		public MigrationPanelElement MigrationPanel => _migrationPanel;
		public string SearchText => _searchField?.value;

		public void ReplaceProviderMenu(ToolbarMenu newMenu)
		{
			if (_toolbar == null || _providerMenu == null || newMenu == null) return;
			_toolbar.Insert(_toolbar.IndexOf(_providerMenu), newMenu);
			_toolbar.Remove(_providerMenu);
			_providerMenu = newMenu;
		}

		/// <summary>
		/// Switches the visible tab. When <paramref name="isBrowse"/> is true the Browse tab is shown;
		/// otherwise the Migrations tab is shown.
		/// </summary>
		public void SetActiveTab(bool isBrowse)
		{
			_browseRoot.style.display = isBrowse ? DisplayStyle.Flex : DisplayStyle.None;
			_migrationsRoot.style.display = isBrowse ? DisplayStyle.None : DisplayStyle.Flex;
			_browseTab.SetValueWithoutNotify(isBrowse);
			_migrationsTab.SetValueWithoutNotify(!isBrowse);
		}

		public void SetTreeItems(IList<TreeViewItemData<ConfigNode>> items, int? selectedItemId = null)
		{
			_treeView.SetSelectionWithoutNotify(Array.Empty<int>());
			_treeView.SetRootItems(items);
			_treeView.Rebuild();

			if (selectedItemId.HasValue)
			{
				_treeView.SetSelectionByIdWithoutNotify(new[] { selectedItemId.Value });
			}
		}

		/// <summary>
		/// Programmatically selects the tree item with the given <paramref name="itemId"/> and scrolls it into view.
		/// </summary>
		public void SelectTreeItem(int itemId)
		{
			_treeView.SetSelectionById(itemId);
			_treeView.ScrollToItemById(itemId);
		}

		/// <summary>
		/// Updates the details panel to display the given <paramref name="selection"/>.
		/// Shows the config <paramref name="displayName"/> in the header and the serialized <paramref name="json"/> in the viewer.
		/// </summary>
		public void SetSelection(ConfigSelection selection, string displayName, string json)
		{
			if (!selection.IsValid)
			{
				_detailsHeader.text = "No selection";
				_validateSelectedButton.SetEnabled(false);
				_exportSelectedButton.SetEnabled(false);
				_jsonViewer.SetJson(string.Empty);
				return;
			}

			_detailsHeader.text = displayName;
			_validateSelectedButton.SetEnabled(true);
			_exportSelectedButton.SetEnabled(true);
			_jsonViewer.SetJson(json);
		}

		/// <summary>
		/// Populates the validation panel with the given <paramref name="errors"/> list,
		/// updating the header to reflect the active <paramref name="filter"/> scope.
		/// When <paramref name="providerExists"/> is false, shows an informational message.
		/// </summary>
		public void SetValidationResults(List<ValidationErrorInfo> errors, ValidationFilter filter, bool providerExists)
		{
			_validationList.Clear();

			var showing = filter.IsAll ? "All" : $"{filter.ConfigType?.Name} (ID:{filter.ConfigId})";
			_validationHeaderLabel.text = $"Validation Results  Showing: {showing}  Errors: {errors.Count}";
			_clearValidationFilterButton.SetEnabled(!filter.IsAll);

			if (!providerExists)
			{
				_validationList.Add(new HelpBox("No provider selected.\nEnter Play Mode and create a ConfigsProvider.", HelpBoxMessageType.Info));
				return;
			}

			if (errors.Count == 0)
			{
				_validationList.Add(new HelpBox("No validation errors.", HelpBoxMessageType.Info));
				return;
			}

			for (int i = 0; i < errors.Count; i++)
			{
				var e = errors[i];
				var row = new ValidationErrorElement();
				row.Bind(e.ConfigTypeName, e.ConfigId, e.FieldName, e.Message);
				row.Clicked += (typeName, configId) => ValidationRowClicked?.Invoke(typeName, configId);
				_validationList.Add(row);
			}
		}

		public void ClearValidationList()
		{
			_validationList.Clear();
		}

		private void Build(VisualElement root)
		{
			root.Clear();
			root.style.flexGrow = 1;

			root.Add(BuildToolbar());

			_browseRoot = BuildBrowseRoot();
			_migrationsRoot = BuildMigrationsRoot();

			var content = new VisualElement { style = { flexGrow = 1 } };
			content.Add(_browseRoot);
			content.Add(_migrationsRoot);
			root.Add(content);
		}

		private VisualElement BuildToolbar()
		{
			_toolbar = new Toolbar();

			_providerMenu = new ToolbarMenu { text = "No providers" };
			_providerMenu.style.minWidth = 280;

			_browseTab = new ToolbarToggle { text = "Browse", value = true };
			_migrationsTab = new ToolbarToggle { text = "Migrations", value = false };

			_browseTab.RegisterValueChangedCallback(evt =>
			{
				if (evt.newValue)
				{
					_migrationsTab.SetValueWithoutNotify(false);
					TabChanged?.Invoke(true);
				}
			});

			_migrationsTab.RegisterValueChangedCallback(evt =>
			{
				if (evt.newValue)
				{
					_browseTab.SetValueWithoutNotify(false);
					TabChanged?.Invoke(false);
				}
			});

			var spacer = new VisualElement { style = { flexGrow = 1 } };

			_toolbar.Add(_providerMenu);
			_toolbar.Add(_browseTab);
			_toolbar.Add(_migrationsTab);
			_toolbar.Add(spacer);

			return _toolbar;
		}

		private VisualElement BuildBrowseActionBar()
		{
			_browseActionBar = new Toolbar();

			_searchField = new ToolbarSearchField();
			_searchField.style.flexGrow = 1;
			_searchField.RegisterValueChangedCallback(evt => SearchChanged?.Invoke(evt.newValue));

			_validateAllButton = new Button(() => ValidateAllRequested?.Invoke())
			{
				text = "Validate All"
			};

			_exportAllButton = new Button(() => ExportAllRequested?.Invoke())
			{
				text = "Export All"
			};

			_browseActionBar.Add(_searchField);
			_browseActionBar.Add(_validateAllButton);
			_browseActionBar.Add(_exportAllButton);

			return _browseActionBar;
		}

		private VisualElement BuildBrowseRoot()
		{
			var root = new VisualElement { style = { flexGrow = 1 } };

			root.Add(BuildBrowseActionBar());

			var horizontalSplit = new TwoPaneSplitView(0, 260, TwoPaneSplitViewOrientation.Horizontal);
			horizontalSplit.viewDataKey = "ConfigBrowser_HorizontalSplit_v2";
			horizontalSplit.style.flexGrow = 1;
			horizontalSplit.style.minHeight = 200;

			_treeView = new TreeView
			{
				selectionType = SelectionType.Single,
				showBorder = true,
				style = { flexGrow = 1, minWidth = 200, minHeight = 100 },
				makeItem = () => new Label { style = { unityTextAlign = TextAnchor.MiddleLeft, paddingLeft = 4 } },
				bindItem = (element, index) =>
				{
					var node = _treeView.GetItemDataForIndex<ConfigNode>(index);
					var label = (Label)element;
					label.text = node.DisplayName;

					label.style.unityFontStyleAndWeight = node.Kind == ConfigNodeKind.Header
						? FontStyle.Bold
						: FontStyle.Normal;
				}
			};
			_treeView.selectionChanged += selection => TreeSelectionChanged?.Invoke(selection);

			// Wrap TreeView in a container with minimum dimensions to prevent collapse
			var treeContainer = new VisualElement { style = { flexGrow = 1, minWidth = 200 } };
			treeContainer.Add(_treeView);
			horizontalSplit.Add(treeContainer);
			horizontalSplit.Add(BuildDetailsPanel());

			var verticalSplit = new TwoPaneSplitView(1, 180, TwoPaneSplitViewOrientation.Vertical);
			verticalSplit.viewDataKey = "ConfigBrowser_BrowseVerticalSplit_v2";
			verticalSplit.style.flexGrow = 1;

			verticalSplit.Add(horizontalSplit);
			verticalSplit.Add(BuildValidationPanel());

			root.Add(verticalSplit);
			return root;
		}

		private VisualElement BuildMigrationsRoot()
		{
			var root = new VisualElement { style = { flexGrow = 1 } };
			_migrationPanel = new MigrationPanelElement();
			root.Add(_migrationPanel);
			return root;
		}

		private VisualElement BuildDetailsPanel()
		{
			var panel = new VisualElement
			{
				style =
				{
					flexGrow = 1,
					paddingLeft = 8,
					paddingRight = 8,
					paddingTop = 6,
					paddingBottom = 6
				}
			};

			var header = new VisualElement
			{
				style =
				{
					flexDirection = FlexDirection.Row,
					alignItems = Align.Center,
					justifyContent = Justify.SpaceBetween,
					marginBottom = 6
				}
			};

			_detailsHeader = new Label("No selection");
			_detailsHeader.style.unityFontStyleAndWeight = FontStyle.Bold;

			var buttonContainer = new VisualElement
			{
				style =
				{
					flexDirection = FlexDirection.Row,
					alignItems = Align.Center
				}
			};

			_validateSelectedButton = new Button(() => ValidateSelectedRequested?.Invoke())
			{
				text = "Validate"
			};
			_validateSelectedButton.SetEnabled(false);

			_exportSelectedButton = new Button(() => ExportSelectedRequested?.Invoke())
			{
				text = "Export"
			};
			_exportSelectedButton.SetEnabled(false);

			buttonContainer.Add(_validateSelectedButton);
			buttonContainer.Add(_exportSelectedButton);

			header.Add(_detailsHeader);
			header.Add(buttonContainer);

			_jsonViewer = new JsonViewerElement();

			panel.Add(header);
			panel.Add(_jsonViewer);

			return panel;
		}

		private VisualElement BuildValidationPanel()
		{
			_validationPanel = new VisualElement
			{
				style =
				{
					flexGrow = 1,
					minHeight = 100,
					borderTopWidth = 1,
					borderTopColor = new StyleColor(new Color(0f, 0f, 0f, 0.2f))
				}
			};

			var header = new VisualElement
			{
				style =
				{
					flexDirection = FlexDirection.Row,
					alignItems = Align.Center,
					justifyContent = Justify.SpaceBetween,
					paddingLeft = 8,
					paddingRight = 8,
					paddingTop = 4,
					paddingBottom = 4
				}
			};

			_validationHeaderLabel = new Label("Validation Results");
			_validationHeaderLabel.style.unityFontStyleAndWeight = FontStyle.Bold;

			_clearValidationFilterButton = new Button(() => ClearValidationFilterRequested?.Invoke())
			{
				text = "Clear"
			};

			header.Add(_validationHeaderLabel);
			header.Add(_clearValidationFilterButton);

			_validationList = new ScrollView(ScrollViewMode.Vertical);
			_validationList.style.flexGrow = 1;

			_validationPanel.Add(header);
			_validationPanel.Add(_validationList);

			return _validationPanel;
		}
	}
}
