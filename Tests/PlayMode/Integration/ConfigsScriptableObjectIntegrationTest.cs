using System;
using System.Collections.Generic;
using GameLovers.GameData;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace GameLovers.GameData.Tests.PlayMode.Integration
{
	[TestFixture]
	public class ConfigsScriptableObjectIntegrationTest
	{
		[Serializable]
		public class MockHeroConfigSO : ConfigsScriptableObject<int, string> { }

		[Serializable]
		public struct ConfigPayload : IEquatable<ConfigPayload>
		{
			public int Id;
			public string Value;

			public bool Equals(ConfigPayload other) => Id == other.Id;

			public override bool Equals(object obj) => obj is ConfigPayload other && Equals(other);

			public override int GetHashCode() => Id;
		}

		[Serializable]
		public class MockPayloadConfigSO : ConfigsScriptableObject<int, ConfigPayload> { }

		[Test]
		// ADMIT: ConfigsDictionary must expose the keys and values of the configured rows.
		// RCR: ConfigsScriptableObject.cs BuildLookup — iterate no entries → RED (Count is 0, expected 2). 2026-12-25
		public void ConfigsDictionary_PopulatedList_ReturnsEveryEntry()
		{
			var so = ScriptableObject.CreateInstance<MockHeroConfigSO>();
			so.Configs = new List<Pair<int, string>>
			{
				new Pair<int, string>(1, "Hero1"),
				new Pair<int, string>(2, "Hero2")
			};

			((ISerializationCallbackReceiver)so).OnAfterDeserialize();

			Assert.IsNotNull(so.ConfigsDictionary);
			Assert.AreEqual(2, so.ConfigsDictionary.Count);
			Assert.AreEqual("Hero1", so.ConfigsDictionary[1]);
			Assert.AreEqual("Hero2", so.ConfigsDictionary[2]);
		}

		[TestCase(false)]
		[TestCase(true)]
		// ADMIT: ConfigsDictionary must reflect list replacement and in-place edits without deserialization.
		// RCR: ConfigsScriptableObject.cs ConfigsDictionary — restore the deserialization-only snapshot
		// → RED in both cases (returned "Before", expected "After"). 2026-12-25
		public void ConfigsDictionary_ListChanges_ReturnsCurrentValue(bool replaceList)
		{
			var asset = ScriptableObject.CreateInstance<MockHeroConfigSO>();
			try
			{
				asset.Configs = new List<Pair<int, string>> { new Pair<int, string>(1, "Before") };
				asset.OnAfterDeserialize();
				Assert.AreEqual("Before", asset.ConfigsDictionary[1]);

				if (replaceList)
				{
					asset.Configs = new List<Pair<int, string>> { new Pair<int, string>(1, "After") };
				}
				else
				{
					asset.Configs[0].Value = "After";
				}

				Assert.AreEqual("After", asset.ConfigsDictionary[1]);
			}
			finally
			{
				UnityEngine.Object.DestroyImmediate(asset);
			}
		}

		[Test]
		// ADMIT: Config lookups must include updated payloads when value equality only considers an ID.
		// RCR: ConfigsScriptableObject.cs ConfigsDictionary — reuse a snapshot when EqualityComparer matches old
		// and current entries → RED (returned "Before", expected "After"). 2026-12-25
		public void ConfigsDictionary_ValueReplacedWithEqualId_ReturnsChangedPayload()
		{
			const int id = 1;
			var asset = ScriptableObject.CreateInstance<MockPayloadConfigSO>();
			try
			{
				var original = new ConfigPayload { Id = id, Value = "Before" };
				var replacement = new ConfigPayload { Id = id, Value = "After" };
				asset.Configs.Add(new Pair<int, ConfigPayload>(id, original));
				asset.OnAfterDeserialize();
				Assert.AreEqual("Before", asset.ConfigsDictionary[id].Value);

				asset.Configs[0].Value = replacement;

				Assert.AreEqual("After", asset.ConfigsDictionary[id].Value);
			}
			finally
			{
				UnityEngine.Object.DestroyImmediate(asset);
			}
		}

		[Test]
		// ADMIT: Deserialization logs duplicate keys, and ConfigsDictionary retains the first value for each key.
		// RCR: ConfigsScriptableObject.cs BuildLookup — iterate no entries → RED (Count is 0, expected 1). 2026-12-25
		public void OnAfterDeserialize_DuplicateKeys_LogsError()
		{
			var so = ScriptableObject.CreateInstance<MockHeroConfigSO>();
			so.Configs = new List<Pair<int, string>>
			{
				new Pair<int, string>(1, "First"),
				new Pair<int, string>(1, "Second")
			};

			LogAssert.Expect(LogType.Error, "Duplicate key '1' found in MockHeroConfigSO. Skipping.");
			((ISerializationCallbackReceiver)so).OnAfterDeserialize();

			Assert.AreEqual(1, so.ConfigsDictionary.Count);
			Assert.AreEqual("First", so.ConfigsDictionary[1]);
		}
	}
}
