using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace Tapasya.Editor
{
    public static class SlashReleaseEventSetup
    {
        static bool IsLegacyEvent(AnimationEvent e) => e.functionName == "OnStartSlash" ||
            e.functionName == "OnEndSlash" || e.functionName == "OnReleaseSlash";

        static AnimationEvent[] WithSingleReleases(AnimationEvent[] source)
        {
            var events = source.Where(e => e.functionName != "OnStartSlash" && e.functionName != "OnEndSlash").ToArray();
            foreach (var e in events)
                if (e.functionName == "OnReleaseSlash") e.functionName = "OnSlashRelease";
            return events;
        }

        [MenuItem("Tools/Tapasya/Migrate Legacy Slash Events")]
        public static string Apply()
        {
            var report = new List<string>();
            // Include authored .anim copies as well as imported FBX clips.
            var paths = AssetDatabase.FindAssets("t:AnimationClip", new[] { "Assets" })
                .Concat(AssetDatabase.FindAssets("t:Model", new[] { "Assets/Animations/Player/Combat" }))
                .Select(AssetDatabase.GUIDToAssetPath).Distinct().ToArray();
            foreach (string path in paths)
            {
                if (AssetImporter.GetAtPath(path) is ModelImporter importer)
                {
                    var clips = importer.clipAnimations;
                    if (clips.Length == 0) clips = importer.defaultClipAnimations;
                    bool changed = false;
                    foreach (var clip in clips)
                    {
                        if (!clip.events.Any(IsLegacyEvent)) continue;
                        clip.events = WithSingleReleases(clip.events);
                        report.Add(path + " / " + clip.name + " / " + string.Join(", ", clip.events.Where(e => e.functionName == "OnSlashRelease").Select(e => e.time.ToString("F6"))));
                        changed = true;
                    }
                    if (changed) { importer.clipAnimations = clips; importer.SaveAndReimport(); }
                }
                else if (path.EndsWith(".anim", StringComparison.OrdinalIgnoreCase))
                {
                    var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                    var events = AnimationUtility.GetAnimationEvents(clip);
                    if (!events.Any(IsLegacyEvent)) continue;
                    AnimationUtility.SetAnimationEvents(clip, WithSingleReleases(events));
                    EditorUtility.SetDirty(clip);
                    AssetDatabase.SaveAssetIfDirty(clip);
                    report.Add(path + " / authored clip");
                }
            }
            Directory.CreateDirectory("Artifacts/SlashingWave");
            File.WriteAllLines("Artifacts/SlashingWave/release-events.txt", report);
            return "Updated " + report.Count + " clips with single slash release events.";
        }
    }
}
