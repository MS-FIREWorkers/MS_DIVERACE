using UnityEditor;
using UnityEngine;

[CustomEditor(typeof(TestParticleKey))]
public sealed class TestParticleKeyEditor : Editor
{
    public override void OnInspectorGUI()
    {
        serializedObject.Update();
        var tester = (TestParticleKey)target;
        var entries = serializedObject.FindProperty("_customEffects");
        bool canPlay = Application.isPlaying && tester.isActiveAndEnabled;
        int playIndex = -1;

        EditorGUILayout.LabelField("Custom Effects", EditorStyles.boldLabel);
        EditorGUILayout.HelpBox("同じキーを設定した演出は同時に再生します。Play All はキーが None の演出も含みます。Prefab はカメラ前、シーンの親は配置場所で再生します。0 キーで全停止。", MessageType.Info);
        for (int i = 0; i < entries.arraySize; i++)
        {
            var entry = entries.GetArrayElementAtIndex(i);
            var effect = entry.FindPropertyRelative("effect");
            using (new EditorGUILayout.HorizontalScope())
            {
                EditorGUILayout.PropertyField(effect, GUIContent.none, GUILayout.MinWidth(50));
                EditorGUILayout.PropertyField(entry.FindPropertyRelative("key"), GUIContent.none, GUILayout.Width(85));
                using (new EditorGUI.DisabledScope(!canPlay || !effect.objectReferenceValue))
                    if (GUILayout.Button("Play", GUILayout.Width(42))) playIndex = i;
                if (GUILayout.Button("−", GUILayout.Width(24)))
                {
                    entries.DeleteArrayElementAtIndex(i);
                    break;
                }
            }
        }
        using (new EditorGUILayout.HorizontalScope())
        {
            if (GUILayout.Button("+ Add Effect"))
            {
                entries.arraySize++;
                var entry = entries.GetArrayElementAtIndex(entries.arraySize - 1);
                entry.FindPropertyRelative("effect").objectReferenceValue = null;
                entry.FindPropertyRelative("key").intValue = 0;
            }
            using (new EditorGUI.DisabledScope(!canPlay))
            {
                if (GUILayout.Button("Play All")) tester.PlayAllCustom();
                if (GUILayout.Button("Stop Preview")) tester.StopPreview();
            }
        }
        serializedObject.ApplyModifiedProperties();
        if (playIndex >= 0) tester.PlayCustom(playIndex);
    }
}
