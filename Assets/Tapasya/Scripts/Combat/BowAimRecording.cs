#if UNITY_EDITOR
using System;
using System.IO;
using Tapasya.Combat;
using UnityEditor;
using UnityEditor.Media;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Tapasya.Editor
{
    [InitializeOnLoad]
    public static class BowAimRecordingMenu
    {
        static BowAimRecordingMenu()
        {
            EditorApplication.playModeStateChanged += state =>
            {
                if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("BowReview.Record", false)) return;
                SessionState.SetBool("BowReview.Record", false);
                new GameObject("Transient bow recording").AddComponent<BowAimRecording>();
            };
        }

        [MenuItem("Tools/Tapasya/Record Bow Aim And Shoot")]
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/Tapasya/Scenes/ForestArena.unity");
            SessionState.SetBool("BowReview.Record", true);
            Application.runInBackground = true;
            EditorApplication.isPlaying = true;
        }
    }

    [DefaultExecutionOrder(2000)]
    public sealed class BowAimRecording : MonoBehaviour
    {
        const string Folder = "Artifacts/BowAimReview";
        const int Width = 1280, Height = 720, Rate = 30;
        ShastraCombatController player;
        Camera captureCamera;
        RenderTexture target;
        Texture2D pixels;
        MediaEncoder encoder;
        StreamWriter events;
        int frame, aimFrame = -1, shootFrame = -1, sweepCount;
        bool ready, done;
        float maxAimError, finalFacingError;

        void Start()
        {
            try
            {
                Directory.CreateDirectory(Folder);
                player = FindFirstObjectByType<ShastraCombatController>();
                if (!player) throw new InvalidOperationException("No player in arena");
                foreach (var wave in FindObjectsByType<EnemyWaveController>(FindObjectsSortMode.None)) wave.enabled = false;
                foreach (var enemy in FindObjectsByType<EnemyAI>(FindObjectsInactive.Include, FindObjectsSortMode.None)) enemy.gameObject.SetActive(false);
                foreach (var hud in FindObjectsByType<Tapasya.UI.ShastraMobileHUD>(FindObjectsSortMode.None)) hud.gameObject.SetActive(false);
                player.GetComponent<CombatInput>().enabled = false;
                var input = player.GetComponent<StarterAssets.StarterAssetsInputs>();
                input.MoveInput(Vector2.zero); input.LookInput(Vector2.zero);
                input.JumpInput(false); input.SprintInput(false);
                player.Interrupt(); player.SetBlockHeld(false);
                foreach (var brain in FindObjectsByType<Unity.Cinemachine.CinemachineBrain>(FindObjectsSortMode.None)) brain.enabled = false;
                captureCamera = Camera.main;
                Vector3 center = player.transform.position + Vector3.up * 1.05f;
                captureCamera.transform.position = center - player.transform.forward * 4.7f + player.transform.right * 1.5f + Vector3.up * 1.05f;
                captureCamera.transform.LookAt(center + player.transform.forward * 2f);
                captureCamera.fieldOfView = 42;
                target = new RenderTexture(Width, Height, 24); target.Create();
                captureCamera.targetTexture = target;
                pixels = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
                encoder = new MediaEncoder(Path.GetFullPath(Folder + "/bow-aim-and-shoot.mp4"),
                    new VideoTrackAttributes { width = Width, height = Height, frameRate = new MediaRational(Rate), includeAlpha = false });
                events = new StreamWriter(Folder + "/events.csv");
                events.WriteLine("frame,time,phase,clipProgress,bodyYaw,leftX,leftY,leftZ,rightX,rightY,rightZ,aimError");
                ArrowProjectile.DebugSweep += ArrowSweep;
                Time.captureFramerate = Rate; Time.timeScale = 1;
                ready = true;
            }
            catch (Exception e) { Finish(e); }
        }

        void Update()
        {
            if (!ready || done) return;
            try
            {
                if (frame == 60 && !player.Bow.BeginDraw()) throw new InvalidOperationException("BeginDraw rejected");
                if (aimFrame < 0 && player.Bow.CurrentPhase == BowCombat.Phase.Aiming) aimFrame = frame;
                if (aimFrame >= 0 && shootFrame < 0 && frame >= aimFrame + 60)
                {
                    if (!player.Bow.RequestShoot()) throw new InvalidOperationException("Shoot rejected");
                    shootFrame = frame;
                }
                if (frame > 360) throw new InvalidOperationException("Bow sequence timed out");
            }
            catch (Exception e) { Finish(e); }
        }

        void LateUpdate()
        {
            if (!ready || done) return;
            try
            {
                var animator = player.animationBridge.animator;
                Vector3 left = animator.GetBoneTransform(HumanBodyBones.LeftHand).position;
                Vector3 right = animator.GetBoneTransform(HumanBodyBones.RightHand).position;
                float error = Vector3.Angle(left - right, captureCamera.transform.forward);
                if (player.Bow.CurrentPhase == BowCombat.Phase.Aiming) maxAimError = Mathf.Max(maxAimError, error);
                events.WriteLine(FormattableString.Invariant($"{frame},{frame / (float)Rate:F3},{player.Bow.CurrentPhase},{player.Bow.AnimationProgress:F4},{player.transform.eulerAngles.y:F3},{left.x:F4},{left.y:F4},{left.z:F4},{right.x:F4},{right.y:F4},{right.z:F4},{error:F3}"));
                captureCamera.Render();
                var previous = RenderTexture.active; RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, Width, Height), 0, 0); pixels.Apply(); RenderTexture.active = previous;
                if (!encoder.AddFrame(pixels)) throw new InvalidOperationException("Encoder rejected frame");
                if (frame == 45 || (frame >= 60 && frame <= 100 && frame % 5 == 0) ||
                    (aimFrame >= 0 && frame == aimFrame + 30) ||
                    (shootFrame >= 0 && (frame == shootFrame + 5 || frame == shootFrame + 25 || frame == shootFrame + 60)))
                    File.WriteAllBytes(Folder + $"/frame-{frame:D3}.png", pixels.EncodeToPNG());
                frame++;
                if (shootFrame >= 0 && frame >= shootFrame + 75)
                {
                    if (!player.Bow.IsActive || player.Bow.CurrentPhase == BowCombat.Phase.Shooting || sweepCount == 0)
                        throw new InvalidOperationException("Shot did not return to drawing/aiming or no projectile physics observed");
                    finalFacingError = error;
                    player.Bow.ToggleAim();
                    Finish(null);
                }
            }
            catch (Exception e) { Finish(e); }
        }

        void ArrowSweep(Vector3 a, Vector3 b, float radius, float damage) { sweepCount++; }

        void Finish(Exception error)
        {
            if (done) return;
            done = true;
            encoder?.Dispose(); encoder = null; events?.Dispose(); events = null;
            Directory.CreateDirectory(Folder);
            File.WriteAllText(Folder + "/verification.txt", error != null ? "FAIL: " + error :
                $"PASS: {frame} gameplay frames at {Rate} fps. Idle: 0-2 seconds. Aiming at frame {aimFrame}; shoot request at frame {shootFrame}. Projectile sweeps: {sweepCount}. Maximum hand-axis aim error: {maxAimError:F2} degrees. Aim remained active after shooting; final hand-axis error: {finalFacingError:F2} degrees.");
            if (error != null) Debug.LogException(error);
            Time.captureFramerate = 0;
            EditorApplication.isPlaying = false;
        }

        void OnDestroy()
        {
            ArrowProjectile.DebugSweep -= ArrowSweep;
            encoder?.Dispose(); events?.Dispose();
            if (captureCamera) captureCamera.targetTexture = null;
            if (target) { target.Release(); Destroy(target); }
            if (pixels) Destroy(pixels);
            Time.captureFramerate = 0;
        }
    }
}

#endif

