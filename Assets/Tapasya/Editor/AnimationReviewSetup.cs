using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.Animations;

namespace Tapasya.Editor
{
    public static class AnimationAssetPaths
    {
        public const string MapPath = "Assets/Animations/UsedAnimationPaths.txt";
        public static string Resolve(string path)
        {
            if (AssetDatabase.LoadMainAssetAtPath(path)) return path;
            if (File.Exists(MapPath))
                foreach (string row in File.ReadLines(MapPath))
                {
                    var columns = row.Split('\t');
                    if (columns.Length == 3 && columns[0] == path) return columns[1];
                }
            return path;
        }
    }
    public static class AnimationReviewSetup
    {
        [MenuItem("Tools/Tapasya/Organize Used Animations For Review")]
        public static string Apply() => BrawlerAnimationSetup.Apply();
    }
}
