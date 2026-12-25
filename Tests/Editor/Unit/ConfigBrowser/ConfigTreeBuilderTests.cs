using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using GameLovers.GameData;
using GameLovers.GameData.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace GameLovers.GameData.Tests
{
	/// <summary>
	/// Unit tests for <see cref="ConfigTreeBuilder"/>, verifying that the tree view hierarchy
	/// is correctly constructed from provider data and that search filtering works as expected.
	/// </summary>
	[TestFixture]
	public class ConfigTreeBuilderTests
	{
		[Test]
		// ADMIT: ConfigTreeBuilder.BuildTreeItems classifies a container as a singleton only when it holds exactly
		// one entry at id 0 — that decides which of the two headers it lands under.
		// RCR: ConfigTreeBuilder.cs BuildTreeItems — force `var isSingleton = false;` → RED (the Singletons header
		// has 0 children and Collections has 2). 2026-08-02
		public void BuildTreeItems_WithSingletonAndCollection_BuildsRootsAndEntries()
		{
			var provider = BuildProvider();

			var roots = ConfigTreeBuilder.BuildTreeItems(provider, null);

			Assert.AreEqual(2, roots.Count);
			Assert.AreEqual(ConfigNodeKind.Header, roots[0].data.Kind);
			Assert.AreEqual("Singletons", roots[0].data.DisplayName);
			Assert.AreEqual(ConfigNodeKind.Header, roots[1].data.Kind);
			Assert.AreEqual("Collections", roots[1].data.DisplayName);

			Assert.AreEqual(1, roots[0].children.Count());
			Assert.AreEqual(1, roots[1].children.Count());

			var collectionTypeNode = roots[1].children.First();
			Assert.AreEqual(ConfigNodeKind.Type, collectionTypeNode.data.Kind);
			Assert.AreEqual(2, collectionTypeNode.children.Count());
		}

		[Test]
		// ADMIT: ConfigTreeBuilder.BuildTreeItems must match the search term against the config TYPE name, not only
		// against entry ids.
		// RCR: ConfigTreeBuilder.cs BuildTreeItems — drop the `type.Name...Contains(searchLower)` term from
		// `typeMatches` → RED (the searched type is filtered out along with the others). 2026-08-02
		public void BuildTreeItems_SearchByTypeName_FiltersOtherTypes()
		{
			var provider = BuildProvider();

			var roots = ConfigTreeBuilder.BuildTreeItems(provider, nameof(MockSingletonConfig));
			var entries = FlattenEntries(roots);

			Assert.IsTrue(entries.Any(e => e.ConfigType == typeof(MockSingletonConfig)));
			Assert.IsFalse(entries.Any(e => e.ConfigType == typeof(MockCollectionConfig)));
		}

		[Test]
		// ADMIT: ConfigTreeBuilder.BuildTreeItems falls back to matching the search term against each entry's id
		// string when the type name does not match.
		// RCR: ConfigTreeBuilder.cs BuildTreeItems — change the non-singleton `idStr` to `string.Empty` → RED (the
		// "20" search returns 0 entries, not 1). 2026-08-02
		public void BuildTreeItems_SearchById_FiltersToMatchingEntry()
		{
			var provider = BuildProvider();

			var roots = ConfigTreeBuilder.BuildTreeItems(provider, "20");
			var entries = FlattenEntries(roots);

			Assert.AreEqual(1, entries.Count);
			Assert.AreEqual(typeof(MockCollectionConfig), entries[0].ConfigType);
			Assert.AreEqual(20, entries[0].ConfigId);
		}

		[Test]
		// ADMIT: ConfigTreeBuilder must keep a keyed config under Collections even when its only ID is 0.
		// RCR: ConfigTreeBuilder.cs BuildTreeItems — classify from one entry at ID 0, as on the baseline
		// → RED (the first singleton group entry was a collection type). 2026-12-25
		public void BuildTreeItems_KeyedCollectionWithOnlyIdZero_StaysInCollectionGroup()
		{
			var provider = new ConfigsProvider();
			provider.AddSingletonConfig(new MockSingletonConfig { Value = 1 });
			provider.AddConfigs(config => config.Id, new List<MockCollectionConfig>
			{
				new MockCollectionConfig { Id = 0, Name = "Zero" }
			});

			var roots = ConfigTreeBuilder.BuildTreeItems(provider, null);
			var singletonGroup = roots.Single(root => root.data.DisplayName == "Singletons");
			var collectionGroup = roots.Single(root => root.data.DisplayName == "Collections");

			var singletons = FlattenEntries(new[] { singletonGroup });
			var collectionEntries = FlattenEntries(new[] { collectionGroup });
			CollectionAssert.AreEqual(new[] { typeof(MockSingletonConfig) }, singletons.Select(node => node.ConfigType));
			Assert.AreEqual(1, collectionEntries.Count);
			var collectionEntry = collectionEntries[0];
			Assert.AreEqual(typeof(MockCollectionConfig), collectionEntry.ConfigType);
			Assert.AreEqual(0, collectionEntry.ConfigId);
		}

		[UnityTest]
		// ADMIT: The selected Config Browser preview must reflect a replacement at the same type and ID.
		// RCR: ConfigBrowserWindow.cs RefreshProviderList — restore the count-only refresh and stored selection
		// from the baseline → RED (the preview was empty, with the replacement present in the provider). 2026-12-25
		public IEnumerator Preview_SelectedConfigReplacedWithoutCountChange_ShowsCurrentValue()
		{
			const int configId = 24;
			const string originalName = "Original browser config";
			const string replacementName = "Replacement browser config";
			var provider = new ConfigsProvider();
			provider.AddConfigs(config => config.Id, new List<MockCollectionConfig>
			{
				new MockCollectionConfig { Id = configId, Name = originalName }
			});
			var snapshot = ConfigsProviderDebugRegistry.EnumerateSnapshots().Single(entry =>
				entry.ProviderRef.TryGetTarget(out var target) && ReferenceEquals(target, provider));

			var window = ScriptableObject.CreateInstance<ConfigBrowserWindow>();
			try
			{
				window.Show();
				var root = window.rootVisualElement;
				var deadline = EditorApplication.timeSinceStartup + 5d;
				while (root.Q<TreeView>() == null && EditorApplication.timeSinceStartup < deadline)
				{
					yield return null;
				}

				var tree = root.Q<TreeView>();
				Assert.IsNotNull(tree, "The browser must build its tree before exercising selection.");
				var providerMenu = root.Q<ToolbarMenu>();
				var selectProvider = providerMenu.menu.MenuItems().OfType<DropdownMenuAction>().Single(item =>
					item.name.EndsWith($"##{snapshot.Id}", StringComparison.Ordinal));
				selectProvider.Execute();

				var roots = ConfigTreeBuilder.BuildTreeItems(provider, null);
				var itemId = ConfigTreeBuilder.FindTreeItemIdForEntry(roots, typeof(MockCollectionConfig), configId);
				Assert.IsTrue(itemId.HasValue);
				tree.ExpandAll();
				tree.SetSelectionById(itemId.Value);
				var preview = root.Q<JsonViewerElement>().Q<Label>();
				StringAssert.Contains(originalName, preview.text, "The original selection must be visible.");

				provider.AddAllConfigs(new Dictionary<Type, IEnumerable>
				{
					[typeof(MockCollectionConfig)] = new Dictionary<int, MockCollectionConfig>
					{
						[configId] = new MockCollectionConfig { Id = configId, Name = replacementName }
					}
				});
				Assert.AreEqual(replacementName, provider.GetConfig<MockCollectionConfig>(configId).Name);

				deadline = EditorApplication.timeSinceStartup + 2d;
				while (!preview.text.Contains(replacementName) && EditorApplication.timeSinceStartup < deadline)
				{
					yield return null;
				}

				StringAssert.Contains(replacementName, preview.text, "The selection must resolve the replacement.");
			}
			finally
			{
				window.Close();
			}
		}

		private static ConfigsProvider BuildProvider()
		{
			var provider = new ConfigsProvider();
			provider.AddSingletonConfig(new MockSingletonConfig { Value = 1 });
			provider.AddConfigs(c => c.Id, new List<MockCollectionConfig>
			{
				new MockCollectionConfig { Id = 10, Name = "Alpha" },
				new MockCollectionConfig { Id = 20, Name = "Beta" }
			});
			return provider;
		}

		private static List<ConfigNode> FlattenEntries(IList<TreeViewItemData<ConfigNode>> roots)
		{
			var results = new List<ConfigNode>();
			foreach (var root in roots)
			{
				Collect(root, results);
			}
			return results;

			static void Collect(TreeViewItemData<ConfigNode> node, List<ConfigNode> results)
			{
				if (node.data.Kind == ConfigNodeKind.Entry)
				{
					results.Add(node.data);
				}

				if (node.hasChildren)
				{
					foreach (var child in node.children)
					{
						Collect(child, results);
					}
				}
			}
		}
	}
}
