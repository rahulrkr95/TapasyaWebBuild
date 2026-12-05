using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Tapasya.NPC;
using UnityEditor;
using UnityEngine;

namespace Tapasya.Editor
{
    public static class NpcHindiVoiceSetup
    {
        const string Folder = "Assets/Tapasya/Audio/Dialogues/Hindi";
        const string AssetPath = "Assets/Resources/HindiNpcVoices.asset";
        [MenuItem("Tools/Tapasya/Chapter 1/Integrate Hindi NPC Recordings")]
        public static void Install()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Exit Play mode before updating voice assets.");
            var lines = new List<NpcDialogue.SpokenLine>();
            foreach (string row in File.ReadAllLines("Documentation/NpcVoiceRecordingScript.md"))
            {
                if (!row.StartsWith("| ")) continue;
                string[] columns = row.Split('|');
                if (columns.Length < 6) continue;
                var match = Regex.Match(columns[2], @"`([^`]+)-en\.wav`");
                if (!match.Success) continue;
                string filename = match.Groups[1].Value;
                AudioClip clip = null;
                foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { Folder }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    if (Path.GetFileNameWithoutExtension(path) == filename) clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
                }
                if (!clip) throw new InvalidOperationException("Missing Hindi recording: " + filename);
                string text = Regex.Replace(columns[3].Trim(), @"\[[^\]]*\]\s*", "");
                lines.Add(new NpcDialogue.SpokenLine { text = text, clip = clip });
            }
            if (lines.Count != 12) throw new InvalidOperationException("Expected 12 Hindi lines; found " + lines.Count);
            var library = AssetDatabase.LoadAssetAtPath<NpcVoiceLibrary>(AssetPath);
            if (!library) { library = ScriptableObject.CreateInstance<NpcVoiceLibrary>(); AssetDatabase.CreateAsset(library, AssetPath); }
            library.lines = lines.ToArray(); EditorUtility.SetDirty(library); AssetDatabase.SaveAssets();
            Debug.Log("Integrated 12 Hindi NPC recordings; English subtitles and exact text matching are preserved.");
        }
    }
}
