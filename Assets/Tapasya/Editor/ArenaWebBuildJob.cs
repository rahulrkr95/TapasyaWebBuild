using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using RealSpellsDemo;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using static RealSpellsDemo.SpellPhaseKind;

public static class ArenaWebBuildJob
{
    private const string Output = "Build/ArenaWeb";
    private const string Staging = "Assets/Tapasya/ArenaWebBuildStaging";
    private const string Archive = "Build/Tapasya-Arena-Web.zip";
    private const long UploadLimit = 200_000_000;
    private static readonly string[] Scenes =
    {
        "Assets/Tapasya/Scenes/MainMenu.unity",
        "Assets/Tapasya/Scenes/ForestArena.unity"
    };
    private static readonly string[] StoryResources =
    {
        "Assets/Resources/HindiNpcVoices.asset",
        "Assets/Resources/ChapterObjective.mat",
        "Assets/Tapasya/Resources/Audio/TempleBell/temple-bell.wav",
        "Assets/Tapasya/Resources/Tiger.prefab"
    };

    [MenuItem("Tapasya/Build/Arena Web ZIP")]
    public static void Build()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
            throw new InvalidOperationException("Switch the active build platform to Web before building the arena ZIP.");
        if (AssetDatabase.IsValidFolder(Staging))
            throw new InvalidOperationException($"Review the existing Web build staging folder at {Staging} before building.");

        var compression = PlayerSettings.WebGL.compressionFormat;
        var fallback = PlayerSettings.WebGL.decompressionFallback;
        var originals = new Dictionary<string, byte[]>();
        var moved = new Dictionary<string, string>();
        var dependencies = new HashSet<string>(AssetDatabase.GetDependencies(Scenes));
        try
        {
            AssetDatabase.CreateFolder("Assets/Tapasya", "ArenaWebBuildStaging");
            foreach (string source in StoryResources)
            {
                if (!File.Exists(source) || dependencies.Contains(source)) continue;
                string target = Staging + "/" + Path.GetFileName(source);
                MoveAsset(source, target);
                moved.Add(target, source);
            }

            const string playlist = "Assets/Tapasya/Resources/Audio/Music/Playlist.asset";
            Edit(playlist, originals, asset => asset.FindProperty("chapterOne").objectReferenceValue = null);
            TrimSpells(originals);

            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = true;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = Scenes,
                target = BuildTarget.WebGL,
                locationPathName = Output,
                options = BuildOptions.DetailedBuildReport
            });
            using (var output = File.CreateText("Build/ArenaWebAssets.tsv"))
                foreach (var packed in report.packedAssets)
                    foreach (var entry in packed.contents)
                        output.WriteLine($"{entry.packedSize}\t{entry.sourceAssetPath}");

            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Arena Web build failed: " + report.summary.result);

            Package();
        }
        finally
        {
            PlayerSettings.WebGL.compressionFormat = compression;
            PlayerSettings.WebGL.decompressionFallback = fallback;
            foreach (var entry in originals)
                File.WriteAllBytes(entry.Key, entry.Value);
            foreach (var entry in moved)
                MoveAsset(entry.Key, entry.Value);
            AssetDatabase.DeleteAsset(Staging);
            AssetDatabase.Refresh();
        }
    }

    private static void MoveAsset(string source, string target)
    {
        string error = AssetDatabase.MoveAsset(source, target);
        if (!string.IsNullOrEmpty(error)) throw new IOException(error);
    }

    private static void Edit(string path, Dictionary<string, byte[]> originals, Action<SerializedObject> edit)
    {
        var asset = AssetDatabase.LoadMainAssetAtPath(path);
        if (!asset || EditorUtility.IsDirty(asset))
            throw new InvalidOperationException("Save this asset before building: " + path);
        originals.Add(path, File.ReadAllBytes(path));
        var serialized = new SerializedObject(asset);
        edit(serialized);
        serialized.ApplyModifiedPropertiesWithoutUndo();
        AssetDatabase.SaveAssetIfDirty(asset);
    }

    private static void TrimSpells(Dictionary<string, byte[]> originals)
    {
        // Arena VFX replays these authored phases through AstraSpellVfx.
        // The demo prefab, audio and sheets from the other phases are never loaded by that path.
        Edit("Assets/Resources/AstraVisuals.asset", originals, asset =>
        {
            TrimSpell(asset, "agniImpactSpell", Impact);
            TrimSpell(asset, "himaBurstSpell", Impact);
            TrimSpell(asset, "himaFrozenSpell", Loop);
            TrimSpell(asset, "bhargavaLandingSpell", Impact);
            TrimSpell(asset, "bhookampPoundSpell", Impact);
            TrimSpell(asset, "bhookampGroundFireSpell", Impact);
            TrimSpell(asset, "divineImpactSpell", Impact);
            TrimSpell(asset, "nagapashaBindSpell", Cast);
        });
        Edit("Assets/Tapasya/Resources/Archery/ArrowImpactVisuals.asset", originals, asset =>
        {
            TrimSpell(asset, "frost", Impact, Cast);
            TrimSpell(asset, "poison", Impact, Cast);
            TrimSpell(asset, "shadow", Impact, Cast);
            TrimSpell(asset, "fireRelease", Cast);
            TrimSpell(asset, "lightningRelease", Cast);
            TrimSpell(asset, "neutralRelease", Cast);
        });
    }

    private static void TrimSpell(SerializedObject library, string field, params SpellPhaseKind[] phases)
    {
        var property = library.FindProperty(field);
        if (!(property.objectReferenceValue is SpellDefinition source)) return;
        var copy = UnityEngine.Object.Instantiate(source);
        if (!phases.Contains(Cast)) copy.cast = new SpellPhase();
        if (!phases.Contains(Impact)) copy.impact = new SpellPhase();
        if (!phases.Contains(Loop)) copy.loop = new SpellPhase();
        copy.travel = new SpellPhase();
        copy.telegraph = new SpellPhase();
        copy.prefab = null;
        copy.feel = new SpellFeel();
        var used = new HashSet<int>();
        foreach (var entry in copy.AllLayers()) used.Add(entry.Value.sheetIndex);
        for (int i = 0; i < copy.sheets.Count; i++)
            if (!used.Contains(i)) copy.sheets[i] = new SpellSheet();
        foreach (var phase in phases) copy.GetPhase(phase).sounds.Clear();
        AssetDatabase.CreateAsset(copy, Staging + "/" + library.targetObject.name + "-" + field + ".asset");
        property.objectReferenceValue = copy;
    }

    private static void Package()
    {
        string candidate = Archive + ".tmp";
        File.Delete(candidate);
        ZipFile.CreateFromDirectory(Output, candidate, System.IO.Compression.CompressionLevel.NoCompression, false);
        long size = new FileInfo(candidate).Length;
        if (size >= UploadLimit)
        {
            ReplaceArchive(candidate, Archive + ".oversize");
            throw new InvalidOperationException($"Arena Web ZIP is {size:N0} bytes. The limit is {UploadLimit:N0} bytes.");
        }
        ReplaceArchive(candidate, Archive);
        Debug.Log($"Arena Web ZIP verified at {size:N0} bytes: {Archive}");
    }

    private static void ReplaceArchive(string candidate, string destination)
    {
        if (File.Exists(destination)) File.Replace(candidate, destination, null);
        else File.Move(candidate, destination);
    }
}
