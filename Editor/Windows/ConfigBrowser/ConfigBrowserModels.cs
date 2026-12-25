using System;

namespace GameLovers.GameData.Editor
{
	internal readonly struct ConfigEntryKey
	{
		public readonly Type Type;
		public readonly int Id;
		public readonly ConfigKind Kind;

		public bool IsValid => Type != null;
		public bool IsSingleton => Kind == ConfigKind.Singleton;
		public string IdLabel => IsSingleton ? "singleton" : Id.ToString();
		public string DisplayName => $"{IdLabel}: {Type.Name}";
		public int? ReportedId => IsSingleton ? null : Id;

		public ConfigEntryKey(Type type, int id, ConfigKind kind)
		{
			Type = type;
			Id = id;
			Kind = kind;
		}
	}

	/// <summary>
	/// A config entry resolved from the active provider for a single preview, validation, or export.
	/// </summary>
	internal readonly struct ConfigSelection
	{
		public readonly ConfigEntryKey Key;
		public readonly object Value;

		public bool IsValid => Key.IsValid;

		public ConfigSelection(ConfigEntryKey key, object value)
		{
			Key = key;
			Value = value;
		}

		public ConfigSelection(Type configType, int configId, object value)
			: this(new ConfigEntryKey(configType, configId, ConfigKind.Collection), value) { }
	}

	/// <summary>
	/// Describes which subset of validation errors should be displayed.
	/// Either all errors or errors for a single config entry identified by type and id.
	/// </summary>
	internal readonly struct ValidationFilter
	{
		public readonly bool IsAll;
		public readonly Type ConfigType;
		public readonly int ConfigId;

		private ValidationFilter(bool isAll, Type configType, int configId)
		{
			IsAll = isAll;
			ConfigType = configType;
			ConfigId = configId;
		}

		public static ValidationFilter All() => new ValidationFilter(true, null, 0);

		public static ValidationFilter Single(Type type, int id) => new ValidationFilter(false, type, id);
	}

	/// <summary>
	/// Immutable record holding the details of a single validation error produced by
	/// <see cref="ConfigValidationService"/>. Singleton configs use a null <see cref="ConfigId"/>.
	/// </summary>
	internal readonly struct ValidationErrorInfo
	{
		public readonly string ConfigTypeName;
		public readonly int? ConfigId;
		public readonly string FieldName;
		public readonly string Message;

		public ValidationErrorInfo(string configTypeName, int? configId, string fieldName, string message)
		{
			ConfigTypeName = configTypeName;
			ConfigId = configId;
			FieldName = fieldName;
			Message = message;
		}
	}

	internal enum ConfigNodeKind
	{
		Header,
		Type,
		Entry
	}

	/// <summary>
	/// Data payload for a single node in the Config Browser <see cref="UnityEngine.UIElements.TreeView"/>.
	/// </summary>
	internal readonly struct ConfigNode
	{
		public readonly ConfigNodeKind Kind;
		public readonly string DisplayName;
		public readonly ConfigEntryKey Key;

		public Type ConfigType => Key.Type;
		public int ConfigId => Key.Id;

		private ConfigNode(ConfigNodeKind kind, string displayName, ConfigEntryKey key)
		{
			Kind = kind;
			DisplayName = displayName;
			Key = key;
		}

		public static ConfigNode Header(string name) => new ConfigNode(ConfigNodeKind.Header, name, default);

		public static ConfigNode Type(Type type, string name) =>
			new ConfigNode(ConfigNodeKind.Type, name, new ConfigEntryKey(type, 0, ConfigKind.Collection));

		public static ConfigNode Entry(ConfigEntryKey key) => new ConfigNode(ConfigNodeKind.Entry, key.DisplayName, key);
	}
}
