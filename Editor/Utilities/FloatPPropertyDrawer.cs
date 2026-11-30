using GameLovers.GameData;
using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;

// ReSharper disable once CheckNamespace
namespace GameLoversEditor.GameData
{
	/// <summary>Displays and edits <see cref="floatP"/> fields as readable floats backed by <c>_raw</c>.</summary>
	[CustomPropertyDrawer(typeof(floatP))]
	public sealed class FloatPPropertyDrawer : PropertyDrawer
	{
		private const string RawFieldName = "_raw";

		/// <summary>UI Toolkit drawer for <see cref="floatP"/> in Unity 6 inspectors.</summary>
		public override VisualElement CreatePropertyGUI(SerializedProperty property)
		{
			var rawProperty = property.FindPropertyRelative(RawFieldName);
			var field = new FloatField(property.displayName);

			field.AddToClassList(BaseField<float>.alignedFieldUssClassName);

			if (rawProperty == null)
			{
				return field;
			}

			field.SetValueWithoutNotify(floatP.FromRaw(rawProperty.uintValue));
			field.RegisterValueChangedCallback(evt =>
			{
				rawProperty.uintValue = ((floatP)evt.newValue).RawValue;
				rawProperty.serializedObject.ApplyModifiedProperties();
			});
			field.TrackPropertyValue(rawProperty, tracked =>
			{
				field.SetValueWithoutNotify(floatP.FromRaw(tracked.uintValue));
			});

			return field;
		}

		/// <summary>IMGUI fallback drawer for custom IMGUI inspectors.</summary>
		public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
		{
			var rawProperty = property.FindPropertyRelative(RawFieldName);

			if (rawProperty == null)
			{
				EditorGUI.LabelField(position, label.text, "Missing _raw field");

				return;
			}

			EditorGUI.BeginProperty(position, label, property);
			EditorGUI.BeginChangeCheck();

			var current = (float)floatP.FromRaw(rawProperty.uintValue);
			var next = EditorGUI.FloatField(position, label, current);

			if (EditorGUI.EndChangeCheck())
			{
				rawProperty.uintValue = ((floatP)next).RawValue;
			}

			EditorGUI.EndProperty();
		}
	}
}
