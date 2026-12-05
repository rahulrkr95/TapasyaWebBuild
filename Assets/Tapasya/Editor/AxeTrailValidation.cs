using System;
using Tapasya.Combat;
using UnityEditor;
using UnityEngine;

namespace Tapasya.Editor
{
    public static class AxeTrailValidation
    {
        public static void Validate()
        {
            if (!Application.isPlaying) throw new InvalidOperationException("Enter Play mode first.");
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Tapasya/Weapons/Parashu/BattleAxe.prefab");
            var weapon = UnityEngine.Object.Instantiate(prefab, new Vector3(60, 25, 60), Quaternion.identity);
            try
            {
                var effect = weapon.AddComponent<AxeAttackTrail>();
                Require(!effect.IsEmitting, "Slash must start off.");
                Require(Resources.Load<Material>("AxeSlash").shader.isSupported, "Slash material unsupported.");
                effect.SetEmitting(true);
                weapon.transform.rotation = Quaternion.Euler(0, 0, 35);
                effect.SendMessage("LateUpdate");
                Require(effect.SlashMesh.vertexCount >= 4, "Moving blade did not generate a swept slash.");
                var vertices = effect.SlashMesh.vertices;
                Require(Vector3.Distance(vertices[vertices.Length - 2], vertices[vertices.Length - 1]) > .1f, "Slash does not span the blade.");
                effect.SetEmitting(false);
                Require(!effect.IsEmitting, "Attack end did not stop emission.");
                effect.SetEmitting(true);
                Require(effect.SampleCount == 1 && effect.SlashMesh.vertexCount == 0, "Combo connected unrelated swings.");
                effect.SendMessage("OnDisable");
                Require(!effect.IsEmitting && effect.SampleCount == 0 && effect.SlashMesh.vertexCount == 0, "Disable did not clear slash.");
                Debug.Log("AXE_SLASH_PASS: blade-driven mesh, supported shader, fresh combo sweep and interruption cleanup.");
            }
            finally { UnityEngine.Object.DestroyImmediate(weapon); }
        }
        static void Require(bool ok, string message) { if (!ok) throw new InvalidOperationException(message); }
    }
}
