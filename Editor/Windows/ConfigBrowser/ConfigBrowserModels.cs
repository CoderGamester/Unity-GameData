using System;

namespace GameLovers.GameData.Editor
{
	/// <summary>
	/// Represents the currently selected config entry in the Config Browser tree.
	/// An invalid selection (no config chosen) has a null <see cref="ConfigType"/>.
	/// </summary>
	internal readonly struct ConfigSelection
	{
		public readonly Type ConfigType;
		public readonly int ConfigId;
		public readonly object Value;

		public bool IsValid => ConfigType != null;

		public ConfigSelection(Type configType, int configId, object value)
		{
			ConfigType = configType;
			ConfigId = configId;
			Value = value;
		}

		public static ConfigSelection None() => new ConfigSelection(null, 0, null);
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
		public readonly Type ConfigType;
		public readonly int ConfigId;
		public readonly object Value;

		private ConfigNode(ConfigNodeKind kind, string displayName, Type configType, int configId, object value)
		{
			Kind = kind;
			DisplayName = displayName;
			ConfigType = configType;
			ConfigId = configId;
			Value = value;
		}

		public static ConfigNode Header(string name) => new ConfigNode(ConfigNodeKind.Header, name, null, 0, null);

		public static ConfigNode Type(Type type, string name) => new ConfigNode(ConfigNodeKind.Type, name, type, 0, null);

		public static ConfigNode Entry(Type type, int id, object value, string name) => new ConfigNode(ConfigNodeKind.Entry, name, type, id, value);
	}
}
