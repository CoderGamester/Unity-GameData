using UnityEditor;
using UnityEditor.UIElements;
using UnityEngine;
using UnityEngine.UIElements;
using GameLovers.GameData;

// ReSharper disable once CheckNamespace

namespace GameLoversEditor.GameData
{
	/// <summary>
	/// Displays properties marked with <see cref="ReadOnlyAttribute"/> in UI Toolkit and IMGUI inspectors.
	/// </summary>
	[CustomPropertyDrawer(typeof(ReadOnlyAttribute))]
	public class ReadOnlyPropertyDrawer : PropertyDrawer
	{
		/// <summary>
		/// UI Toolkit implementation for default inspector in Unity 6+.
		/// </summary>
		public override VisualElement CreatePropertyGUI(SerializedProperty property)
		{
			var field = new PropertyField(property);

			field.SetEnabled(false);

			return field;
		}

		/// <summary>
		/// IMGUI implementation for custom inspectors using OnInspectorGUI.
		/// </summary>
		public override void OnGUI(Rect position, SerializedProperty property, GUIContent label)
		{
			var previousGUIState = GUI.enabled;
			GUI.enabled = false;
			EditorGUI.PropertyField(position, property, label, true);
			GUI.enabled = previousGUIState;
		}

		/// <summary>
		/// Returns the proper height for the property in IMGUI mode.
		/// </summary>
		public override float GetPropertyHeight(SerializedProperty property, GUIContent label)
		{
			return EditorGUI.GetPropertyHeight(property, label, true);
		}
	}
}
