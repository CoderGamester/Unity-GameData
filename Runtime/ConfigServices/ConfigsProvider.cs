using System;
using System.Collections;
using System.Collections.Generic;

namespace GameLovers.GameData
{
	/// <summary>
	/// Identifies how a configuration type is registered in a provider.
	/// </summary>
	public enum ConfigKind
	{
		Collection, // Each entry has a caller-supplied ID, which can be zero.
		Singleton // The type has one value and can be retrieved without an ID.
	}

	/// <inheritdoc />
	public class ConfigsProvider : IConfigsAdder
	{
		private const int SingleConfigId = 0;
		private ulong _version;
		private readonly HashSet<Type> _singletons = new HashSet<Type>();

		/// <summary>Version parsed from the deserialized payload; 0 when it was absent or non-numeric.</summary>
		public ulong Version => _version;
		
		private readonly IDictionary<Type, IEnumerable> _configs = new Dictionary<Type, IEnumerable>();

		internal ulong ContentRevision { get; private set; }

		public ConfigsProvider()
		{
#if UNITY_EDITOR
			ConfigsProviderDebugRegistry.Register(this);
#endif
		}

		/// <inheritdoc />
		public bool TryGetConfig<T>(int id, out T config)
		{
			return GetConfigsDictionary<T>().TryGetValue(id, out config);
		}

		/// <inheritdoc />
		public bool TryGetConfig<T>(out T config)
		{
			config = default;

			if (!_singletons.Contains(typeof(T)) || !_configs.TryGetValue(typeof(T), out var enumerable))
			{
				return false;
			}

			return enumerable is IReadOnlyDictionary<int, T> dictionary && dictionary.TryGetValue(SingleConfigId, out config);
		}

		/// <inheritdoc />
		public T GetConfig<T>()
		{
			if (!TryGetConfig<T>(out var config))
			{
				throw new InvalidOperationException($"The Config container for {typeof(T)} is not a single config container. " +
				                                    $"Use either 'GetConfig<T>(int id)' or 'GetConfigsList<T>()' to get your needed config");
			}
			
			return config;
		}

		/// <inheritdoc />
		public T GetConfig<T>(int id)
		{
			return GetConfigsDictionary<T>()[id];
		}

		/// <inheritdoc />
		public List<T> GetConfigsList<T>()
		{
			return new List<T>(GetConfigsDictionary<T>().Values);
		}

		/// <inheritdoc />
		public virtual IReadOnlyDictionary<int, T> GetConfigsDictionary<T>() 
		{
			return _configs[typeof(T)] as IReadOnlyDictionary<int, T>;
		}

		/// <inheritdoc />
		public IEnumerable<T> EnumerateConfigs<T>()
		{
			return GetConfigsDictionary<T>().Values;
		}

		/// <inheritdoc />
		public IEnumerable<KeyValuePair<int, T>> EnumerateConfigsWithIds<T>()
		{
			return GetConfigsDictionary<T>();
		}

		/// <inheritdoc />
		public void AddSingletonConfig<T>(T config)
		{
			_configs.Add(typeof(T), new Dictionary<int, T> {{ SingleConfigId, config }});
			_singletons.Add(typeof(T));
			ContentRevision++;
		}

		/// <inheritdoc />
		public void AddConfigs<T>(Func<T, int> referenceIdResolver, IList<T> configList)
		{
			if (referenceIdResolver == null)
			{
				throw new ArgumentNullException(nameof(referenceIdResolver));
			}

			if (configList == null)
			{
				throw new ArgumentNullException(nameof(configList));
			}

			var dictionary = new Dictionary<int, T>(configList.Count);

			for (int i = 0; i < configList.Count; i++)
			{
				dictionary.Add(referenceIdResolver(configList[i]), configList[i]);
			}

			_configs.Add(typeof(T), dictionary);
			ContentRevision++;
		}
		
		/// <inheritdoc />
		public IReadOnlyDictionary<Type, IEnumerable> GetAllConfigs()
		{
			return _configs as IReadOnlyDictionary<Type, IEnumerable>;
		}

		/// <summary>
		/// Returns the kind of a registered configuration type.
		/// </summary>
		/// <param name="configType">A type registered in this provider.</param>
		/// <returns>The type's registration kind.</returns>
		/// <exception cref="KeyNotFoundException">The type is not registered.</exception>
		public ConfigKind GetConfigKind(Type configType)
		{
			if (!_configs.ContainsKey(configType))
			{
				throw new KeyNotFoundException($"No configuration is registered for {configType}.");
			}

			return _singletons.Contains(configType) ? ConfigKind.Singleton : ConfigKind.Collection;
		}

		/// <inheritdoc />
		public void AddAllConfigs(IReadOnlyDictionary<Type, IEnumerable> configs) => AddAllConfigs(configs, null);

		/// <summary>
		/// Merges configuration containers and applies the supplied registration kinds.
		/// </summary>
		/// <param name="configs">Containers to merge. Other registered types are retained.</param>
		/// <param name="kinds">Kinds for incoming types. Omitted kinds use a previous registration when available.</param>
		/// <exception cref="InvalidOperationException">An incoming container is ambiguous or has an invalid kind.</exception>
		public void AddAllConfigs(IReadOnlyDictionary<Type, IEnumerable> configs,
			IReadOnlyDictionary<Type, ConfigKind> kinds)
		{
			var resolved = new Dictionary<Type, ConfigKind>(configs.Count);
			foreach (var pair in configs)
			{
				var type = pair.Key;
				if (kinds == null || !kinds.TryGetValue(type, out var kind))
				{
					if (_configs.ContainsKey(type))
					{
						kind = GetConfigKind(type);
					}
					else if (HasSingletonShape(pair.Value))
					{
						throw new InvalidOperationException($"Configuration {type} contains only ID 0. Supply its ConfigKind.");
					}
					else
					{
						kind = ConfigKind.Collection;
					}
				}

				ValidateConfigKind(type, pair.Value, kind);
				resolved.Add(type, kind);
			}

			foreach (var pair in configs)
			{
				_configs[pair.Key] = pair.Value;
				if (resolved[pair.Key] == ConfigKind.Singleton)
				{
					_singletons.Add(pair.Key);
				}
				else
				{
					_singletons.Remove(pair.Key);
				}
			}

			if (resolved.Count != 0)
			{
				ContentRevision++;
			}
		}

		/// <inheritdoc />
		public void UpdateTo(ulong version, IReadOnlyDictionary<Type, IEnumerable> toUpdate)
		{
			AddAllConfigs(toUpdate);
			SetVersion(version);
		}

		/// <summary>
		/// Applies a validated merge with explicit kinds and updates the configuration version.
		/// </summary>
		/// <param name="version">Content version to record after the merge succeeds.</param>
		/// <param name="toUpdate">Containers to merge.</param>
		/// <param name="kinds">Registration kinds for incoming types.</param>
		public void UpdateTo(ulong version, IReadOnlyDictionary<Type, IEnumerable> toUpdate,
			IReadOnlyDictionary<Type, ConfigKind> kinds)
		{
			AddAllConfigs(toUpdate, kinds);
			SetVersion(version);
		}

		/// <summary>
		/// Checks whether a container has the legacy singleton representation.
		/// </summary>
		internal static bool HasSingletonShape(IEnumerable container) =>
			container is IDictionary dictionary && dictionary.Count == 1 && dictionary.Contains(SingleConfigId);

		/// <summary>
		/// Rejects invalid registration kinds and singleton containers.
		/// </summary>
		internal static void ValidateConfigKind(Type type, IEnumerable container, ConfigKind kind)
		{
			if (container == null || (kind != ConfigKind.Collection && kind != ConfigKind.Singleton))
			{
				throw new InvalidOperationException($"Invalid configuration container or kind for {type}.");
			}

			if (kind == ConfigKind.Singleton && !HasSingletonShape(container))
			{
				throw new InvalidOperationException($"Singleton configuration {type} must contain exactly ID 0.");
			}
		}

		/// <summary>
		/// Sets the current version number for the current configuration.
		/// Internal to ensure version is only updated through <see cref="UpdateTo"/> for atomicity.
		/// </summary>
		internal void SetVersion(ulong version)
		{
			_version = version;
		}
	}
}
