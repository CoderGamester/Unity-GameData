using System.Collections.Generic;
using System.Collections.ObjectModel;
using UnityEngine;

namespace GameLovers.GameData
{
	/// <summary>
	/// Abstract base class for configuration scriptable objects that store key-value pairs.
	/// Provides a foundation for config containers with serializable dictionary collections using Unity's serialization workaround pattern.
	/// </summary>
	/// <typeparam name="TId">The type of the identifier/key.</typeparam>
	/// <typeparam name="TAsset">The type of the asset/value.</typeparam>
	public abstract class ConfigsScriptableObject<TId, TAsset> : 
		ScriptableObject, IPairConfigsContainer<TId, TAsset>, ISerializationCallbackReceiver
	{
		[SerializeField] private List<Pair<TId, TAsset>> _configs = new();

		/// <inheritdoc />
		public List<Pair<TId, TAsset>> Configs
		{
			get => _configs;
			set => _configs = value;
		}

		/// <summary>Builds a read-only lookup of the current list. Reuse the snapshot for multiple queries.</summary>
		public IReadOnlyDictionary<TId, TAsset> ConfigsDictionary =>
			new ReadOnlyDictionary<TId, TAsset>(BuildLookup(logDuplicates: false));

		/// <inheritdoc />
		public void OnBeforeSerialize() {}

		/// <inheritdoc />
		public virtual void OnAfterDeserialize() => BuildLookup(logDuplicates: true);

		private Dictionary<TId, TAsset> BuildLookup(bool logDuplicates)
		{
			var dictionary = new Dictionary<TId, TAsset>(_configs.Count);
			foreach (var entry in _configs)
			{
				if (!dictionary.TryAdd(entry.Key, entry.Value) && logDuplicates)
				{
					Debug.LogError($"Duplicate key '{entry.Key}' found in {GetType().Name}. Skipping.");
				}
			}

			return dictionary;
		}
	}
}
