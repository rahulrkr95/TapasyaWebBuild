using System;
using StarterAssets;
using Tapasya.Combat;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Tapasya.Editor
{
    public static class ArenaPlayerCameraSetup
    {
        [MenuItem("Tools/Tapasya/Frame Player at Arena Start")]
        public static void Apply()
        {
            if(Application.isPlaying)throw new InvalidOperationException("Exit Play mode first.");
            var player=UnityEngine.Object.FindFirstObjectByType<ShastraCombatController>();
            var cameraObject=GameObject.Find("PlayerFollowCamera");
            if(!player || !cameraObject)throw new InvalidOperationException("Player or follow camera missing.");
            var movement=player.GetComponent<ThirdPersonController>();
            var camera=cameraObject.GetComponent<CinemachineCamera>();
            var follow=cameraObject.GetComponent<CinemachineThirdPersonFollow>();
            if(!movement.CinemachineCameraTarget || !camera || !follow)throw new InvalidOperationException("Player camera components missing.");
            var target=movement.CinemachineCameraTarget.transform;
            Undo.RecordObjects(new UnityEngine.Object[]{movement,target,camera,follow},"Frame starting player");
            movement.CameraAngleOverride=10;
            target.rotation=Quaternion.Euler(10,player.transform.eulerAngles.y,0);
            camera.Follow=target;
            camera.LookAt=target;
            follow.ShoulderOffset=new Vector3(.4f,.15f,0);
            follow.VerticalArmLength=.3f;
            // Keep the scene's current distance and side as its default framing.
            var lens=camera.Lens;lens.FieldOfView=50;camera.Lens=lens;
            camera.PreviousStateIsValid=false;
            camera.UpdateCameraState(Vector3.up,-1);
            var main=Camera.main;
            if(main)
            {
                Undo.RecordObject(main.transform,"Initialize starting camera pose");
                Undo.RecordObject(main,"Initialize starting field of view");
                main.fieldOfView=lens.FieldOfView;
                main.transform.SetPositionAndRotation(camera.State.GetFinalPosition(),camera.State.GetFinalOrientation());
                EditorUtility.SetDirty(main);
            }
            foreach(var item in new UnityEngine.Object[]{movement,target,camera,follow})
            {EditorUtility.SetDirty(item);PrefabUtility.RecordPrefabInstancePropertyModifications(item);}
            var scene=player.gameObject.scene;
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
            Debug.Log("ARENA_PLAYER_CAMERA_PASS: player tracking assigned, full-body starting frame saved.");
        }
    }
}
