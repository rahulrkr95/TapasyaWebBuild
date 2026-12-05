if (!UnityEngine.Application.isPlaying) throw new System.Exception("Play mode required");
var h = UnityEngine.Object.FindObjectsByType<Tapasya.SageHairPhysics>(UnityEngine.FindObjectsSortMode.None).Single(x => x.name == "ArenaPlayerHair");
var r = h.GetComponent<UnityEngine.SkinnedMeshRenderer>();
var player = h.GetComponentInParent<UnityEngine.Animator>().transform;
// Keep arena combat from ending this temporary measurement session.
var health = player.GetComponent<Tapasya.Combat.CombatHealth>();
health.SetMaximum(1000000); health.RestoreFullHealth();
var originalPosition = player.position;
var attachment = h.transform.localPosition;
var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
var resolve = typeof(Tapasya.SageHairPhysics).GetMethod("ResolveSurface", flags);
var source = (UnityEngine.Mesh)typeof(Tapasya.SageHairPhysics).GetField("sourceMesh", flags).GetValue(h);
if (!source || !r.sharedMesh.name.Contains("Physics Instance")) throw new System.Exception("Surface simulation inactive");
var originals = source.vertices; var weights = source.boneWeights;
var bake = new UnityEngine.Mesh();
int firstFrame = UnityEngine.Time.frameCount, lastFrame = -1, samples = 0;
float started = UnityEngine.Time.realtimeSinceStartup, peakSway = 0, maxPenetration = 0, attachmentError = 0, anchoredError = 0, travel = 0;
float stoppedSway = 0;
bool turned = false, stopped = false, movingCapture = false;
var keyboard = UnityEngine.InputSystem.Keyboard.current;
void Key(UnityEngine.InputSystem.Controls.KeyControl key, bool down)
{
    using (UnityEngine.InputSystem.LowLevel.StateEvent.From(key.device, out var eventPtr))
    {
        UnityEngine.InputSystem.InputControlExtensions.WriteValueIntoEvent(key, down ? 1f : 0f, eventPtr);
        UnityEngine.InputSystem.InputSystem.QueueEvent(eventPtr);
    }
    UnityEngine.InputSystem.InputSystem.Update();
}
void Capture(string name)
{
    var cameraObject = new UnityEngine.GameObject("Hair verification camera");
    var camera = cameraObject.AddComponent<UnityEngine.Camera>();
    camera.enabled = false; camera.orthographic = true; camera.orthographicSize = .43f;
    camera.nearClipPlane = .01f; camera.farClipPlane = 30;
    var center = h.head.position - player.up * .14f;
    camera.transform.position = center + player.right * 1.6f - player.forward * .65f;
    camera.transform.LookAt(center);
    var rt = new UnityEngine.RenderTexture(800, 800, 24);
    var tex = new UnityEngine.Texture2D(800, 800, UnityEngine.TextureFormat.RGB24, false);
    var previous = UnityEngine.RenderTexture.active;
    try {
        camera.targetTexture = rt; camera.Render(); UnityEngine.RenderTexture.active = rt;
        tex.ReadPixels(new UnityEngine.Rect(0, 0, 800, 800), 0, 0); tex.Apply();
        System.IO.File.WriteAllBytes("Screenshots/" + name + ".png", tex.EncodeToPNG());
    } finally {
        UnityEngine.RenderTexture.active = previous; camera.targetTexture = null;
        UnityEngine.Object.Destroy(cameraObject); UnityEngine.Object.Destroy(rt); UnityEngine.Object.Destroy(tex);
    }
}
System.Action<UnityEngine.Rendering.ScriptableRenderContext, UnityEngine.Camera[]> update = null;
update = (context, cameras) => {
    if (!UnityEngine.Application.isPlaying || !h) { UnityEngine.Rendering.RenderPipelineManager.endFrameRendering -= update; UnityEngine.Object.Destroy(bake); return; }
    if (lastFrame == UnityEngine.Time.frameCount) return;
    lastFrame = UnityEngine.Time.frameCount;
    float elapsed = UnityEngine.Time.realtimeSinceStartup - started;
    try {
        if (elapsed > 1.5f && !turned) { Key(keyboard.wKey, false); Key(keyboard.dKey, true); turned = true; }
        if (elapsed > 3 && !stopped) { Key(keyboard.dKey, false); stopped = true; }
        travel = UnityEngine.Mathf.Max(travel, UnityEngine.Vector3.Distance(originalPosition, player.position));
        attachmentError = UnityEngine.Mathf.Max(attachmentError, UnityEngine.Vector3.Distance(attachment, h.transform.localPosition));
        for (int i = 0; i < h.bones.Length; i++) {
            var rest = (UnityEngine.Vector3)resolve.Invoke(h, new object[] { h.transform.TransformPoint(h.restPositions[i]) });
            float sway = UnityEngine.Vector3.Distance(rest, h.bones[i].position);
            peakSway = UnityEngine.Mathf.Max(peakSway, sway);
            if (elapsed > 4.5f) stoppedSway = UnityEngine.Mathf.Max(stoppedSway, sway);
        }
        if ((lastFrame - firstFrame) % 8 == 0) {
            r.BakeMesh(bake); var vertices = bake.vertices; var corrected = r.sharedMesh.vertices;
            foreach (int i in System.Linq.Enumerable.Range(0, vertices.Length)) {
                if (weights[i].boneIndex0 == 0 && weights[i].weight0 >= .999f) {
                    anchoredError = UnityEngine.Mathf.Max(anchoredError, UnityEngine.Vector3.Distance(corrected[i], originals[i])); continue;
                }
                var world = r.transform.TransformPoint(vertices[i]);
                foreach (var c in h.bodyColliders) {
                    var a = c.bone.TransformPoint(c.start); var b = c.bone.TransformPoint(c.end); var ab = b - a;
                    float t = ab.sqrMagnitude > .000001f ? UnityEngine.Mathf.Clamp01(UnityEngine.Vector3.Dot(world - a, ab) / ab.sqrMagnitude) : 0;
                    var s = c.bone.lossyScale;
                    float radius = c.radius * UnityEngine.Mathf.Max(UnityEngine.Mathf.Abs(s.x), UnityEngine.Mathf.Abs(s.y), UnityEngine.Mathf.Abs(s.z));
                    maxPenetration = UnityEngine.Mathf.Max(maxPenetration, radius - UnityEngine.Vector3.Distance(world, a + ab * t));
                }
            }
            samples++;
        }
        if (elapsed > 2 && !movingCapture) { Capture("hair-runtime-moving"); movingCapture = true; }
        if (elapsed > 5.5f) {
            Capture("hair-runtime-stopped");
            var report = "Runtime frames=" + (lastFrame-firstFrame) + " meshSamples=" + samples + " travel="+travel
                + " peakSway="+peakSway+" stoppedSway="+stoppedSway+" torsoPenetration="+maxPenetration
                + " attachmentError="+attachmentError+" anchoredError="+anchoredError+" localZ="+h.transform.localPosition.z;
            System.IO.File.WriteAllText("Artifacts/HairRuntimeVerification.txt", report);
            UnityEngine.Debug.Log(report);
            UnityEngine.Rendering.RenderPipelineManager.endFrameRendering -= update; UnityEngine.Object.Destroy(bake);
        }
    } catch (System.Exception e) {
        Key(keyboard.wKey,false); Key(keyboard.dKey,false);
        System.IO.File.WriteAllText("Artifacts/HairRuntimeVerification.txt", e.ToString());
        UnityEngine.Rendering.RenderPipelineManager.endFrameRendering -= update; UnityEngine.Object.Destroy(bake);
    }
};
Key(keyboard.wKey, true);
UnityEngine.Rendering.RenderPipelineManager.endFrameRendering += update;
return "Started live run, turn, and stop verification; results will be written after 5.5 seconds.";

