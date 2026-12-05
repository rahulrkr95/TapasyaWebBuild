using System;
using System.IO;
using System.Linq;
using Tapasya.Combat;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Tapasya.Editor
{
    public static class AttackDamageWindowAudit
    {
        static string captureOnly;
        public static void CaptureThrow()
        {
            captureOnly = "ThrowObject";
            try { Capture(); } finally { captureOnly = null; }
        }
        [MenuItem("Tools/Tapasya/Apply Reviewed Attack Damage Windows")]
        public static void ApplyWindows()
        {
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>("Assets/Animations/Player/ShastraCombat.controller");
            var states = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(controller)).OfType<AnimatorState>().ToArray();
            int count = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:CombatMove", new[] { "Assets/Tapasya/Combat", "Assets/Resources/CombatStyles" }))
            {
                var move = AssetDatabase.LoadAssetAtPath<CombatMove>(AssetDatabase.GUIDToAssetPath(guid));
                if (move.damage <= 0 || string.IsNullOrEmpty(move.stateName)) continue;
                string name = move.stateName.Split('.').Last();
                var clip = states.FirstOrDefault(s => s.name == name)?.motion as AnimationClip;
                if (!clip) continue;
                string file = Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(clip));
                float start, end; bool slam = false;
                switch (file)
                {
                    case "Axe_Light_Legacy": start = .12f; end = .62f; break;
                    case "Axe_Counter_Forward": start = .12f; end = .68f; break;
                    case "Axe_Heavy_Backward": start = .10f; end = .58f; break;
                    case "Axe_Light_Left_Legacy": start = .08f; end = .74f; break;
                    case "Axe_Light_Right_Legacy": start = .16f; end = .64f; break;
                    case "Heavy Melee": case "Axe_Counter_RisingCleave": start = .14f; end = .44f; slam = true; break;
                    // Preserve move timing reviewed against the manually edited clip.
                    case "Axe_Heavy_Forward_InPlace": continue;
                    case "Axe_Heavy_Forward_Source": start = .14f; end = .82f; break;
                    case "Axe_Combo_RetreatingCleave": start = .18f; end = .68f; break;
                    case "Axe_Heavy_Left": start = .12f; end = .62f; break;
                    case "Axe_Heavy_Right": start = .12f; end = .66f; break;
                    case "Counter_AxeJab": start = .36f; end = .5f; break;
                    case "Counter_Kick": start = .26f; end = .64f; break;
                    case "Axe_Heavy_Neutral": start = .395f; end = .46f; break;
                    case "Atk_P_1": start = .30f; end = .46f; break;
                    case "Atk_K_2": start = .34f; end = .52f; break;
                    default: continue;
                }
                move.hitStart = start; move.hitEnd = end;
                move.additionalDamageWindows = slam ? new[] { new CombatMove.DamageWindow { start = .56f, end = .76f } } : Array.Empty<CombatMove.DamageWindow>();
                if (file == "Axe_Heavy_Neutral")
                    move.additionalDamageWindows = new[] { new CombatMove.DamageWindow { start = .665f, end = .705f } };
                if (file == "Atk_P_1") move.bodyHitHalfExtents = new Vector3(.085f, .09f, .11f);
                if (file == "Atk_K_2") move.bodyHitHalfExtents = new Vector3(.23f, .23f, .30f);
                move.comboStart = Mathf.Max(move.comboStart, move.LastDamageTime);
                move.comboEnd = Mathf.Max(move.comboEnd, move.comboStart);
                EditorUtility.SetDirty(move); count++;
            }
            AssetDatabase.SaveAssets();
            Debug.Log("REVIEWED DAMAGE WINDOWS applied to " + count + " moves.");
        }
        public static void Capture()
        {
            EditorSceneManager.OpenScene("Assets/Tapasya/Scenes/ForestArena.unity");
            var player = UnityEngine.Object.FindFirstObjectByType<ShastraCombatController>();
            foreach (var enemy in UnityEngine.Object.FindObjectsByType<EnemyAI>(FindObjectsSortMode.None)) enemy.gameObject.SetActive(false);
            foreach (var hud in UnityEngine.Object.FindObjectsByType<Tapasya.UI.ShastraMobileHUD>(FindObjectsSortMode.None)) hud.gameObject.SetActive(false);
            var animator = player.GetComponent<Animator>();
            var mount = player.GetComponent<HandWeaponMount>(); mount.Equip();
            var controller = (AnimatorController)animator.runtimeAnimatorController;
            var states = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(controller)).OfType<AnimatorState>().ToArray();
            var camera = new GameObject("Transient audit camera").AddComponent<Camera>();
            camera.enabled = false; camera.fieldOfView = 40;
            var origin = player.transform.position; var rotation = player.transform.rotation;
            var center = origin + Vector3.up * 1.05f;
            camera.transform.position = center + player.transform.right * 3.9f + player.transform.forward * 5.5f + Vector3.up * 1.1f;
            camera.transform.LookAt(center);
            var target = new RenderTexture(640, 360, 24); target.Create(); camera.targetTexture = target;
            var pixels = new Texture2D(640, 360, TextureFormat.RGB24, false);
            Directory.CreateDirectory("Artifacts/AttackPoseAudit");
            using (var index = new StreamWriter("Artifacts/AttackPoseAudit/index.tsv"))
            {
                foreach (var state in states.Where(s => s.motion is AnimationClip).GroupBy(s => AssetDatabase.GetAssetPath(s.motion)).Select(g => g.First()))
                {
                    if (captureOnly != null && state.name != captureOnly) continue;
                    string path = AssetDatabase.GetAssetPath(state.motion);
                    if (!(path.StartsWith("Assets/Animations/Player/Combat/Axe/") || path == CounterAnimationSetup.JabPath || state.name == "CounterKick" || state.name == "FistHook" || state.name == "FistRoundhouse" || state.name == "ThrowObject")) continue;
                    var sheet = new Texture2D(1600, 1040, TextureFormat.RGB24, false);
                    index.WriteLine(state.name + "\t" + path);
                    for (int i = 0; i < 20; i++)
                    {
                        player.transform.SetPositionAndRotation(origin, rotation);
                        animator.Rebind(); animator.SetBool("CombatActive", true);
                        animator.Play("Base Layer.Combat." + state.name, 0, i / 20f); animator.Update(0);
                        mount.ApplyFingerGrip(); camera.Render();
                        RenderTexture.active = target; pixels.ReadPixels(new Rect(0, 0, 640, 360), 0, 0); pixels.Apply(); RenderTexture.active = null;
                        sheet.SetPixels((i % 5) * 320, (3 - i / 5) * 260, 320, 260, pixels.GetPixels(160, 30, 320, 260));
                    }
                    sheet.Apply(); File.WriteAllBytes("Artifacts/AttackPoseAudit/" + state.name + ".png", sheet.EncodeToPNG());
                    UnityEngine.Object.DestroyImmediate(sheet);
                }
            }
            Debug.Log("ATTACK POSE AUDIT COMPLETE");
        }
    }
}
