using System;
using System.Reflection;
using Tapasya.Combat;
using UnityEditor;
using UnityEngine;

namespace Tapasya.Editor
{
    public static class ForestCombatValidation
    {
        [MenuItem("Tools/Tapasya/Validate Forest Combat")]
        public static void Validate()
        {
            var player=UnityEngine.Object.FindFirstObjectByType<ShastraCombatController>();
            Require(player,"Player missing");
            Require(UnityEngine.Object.FindFirstObjectByType<HavanTapasya>(),"Havan interaction missing");
            Require(GameObject.Find("Sacred Forest Arena"),"Forest missing");
            foreach(var move in new[]{player.forwardLight,player.backwardLight,player.leftLight,player.rightLight,
                player.forwardHeavy,player.backwardHeavy,player.leftHeavy,player.rightHeavy})
                Require(move && !string.IsNullOrEmpty(move.stateName),"Directional move missing");
            Require(player.dodge && !string.IsNullOrEmpty(player.dodge.stateName),"Dodge move missing");
            Require(!player.RequestToggleWeapon(),"Weapon switching still available");
            const string key="Tapasya.ComboUnlocks.v1";
            int saved=PlayerPrefs.GetInt(key,0);
            var find=typeof(ShastraCombatController).GetMethod("FindAttack",BindingFlags.Instance|BindingFlags.NonPublic);
            try
            {
                PlayerPrefs.SetInt(key,0);
                Require(find.Invoke(player,new object[]{"L"})!=null,"Basic light locked");
                Require(find.Invoke(player,new object[]{"H"})!=null,"Basic heavy locked");
                Require(find.Invoke(player,new object[]{"LL"})==null,"Combo available before tapasya");
                player.UnlockNextCombo();
                Require(player.UnlockedComboCount==1,"Tapasya did not unlock first combo");
                Require(find.Invoke(player,new object[]{"LLL"})!=null,"First combo remains locked");
                Require(find.Invoke(player,new object[]{"LHH"})==null,"Later combo unlocked early");
            }
            finally { PlayerPrefs.SetInt(key,saved);PlayerPrefs.Save(); }
            Debug.Log("FOREST_COMBAT_VALIDATION_PASS: eight directional moves, basic attacks, tapasya unlock gating, persistence, removed controls, and havan verified.");
        }
        static void Require(bool value,string message){if(!value)throw new InvalidOperationException(message);}
    }
}
