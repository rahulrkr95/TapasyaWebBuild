using System;
using System.IO;
using System.Linq;
using Tapasya.NPC;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using Unity.AI.Navigation;

namespace Tapasya.Editor
{
    public static class ChapterOneNpcSetup
    {
        const string Folder = "Assets/Tapasya/NPC";
        const string Scene = "Assets/Tapasya/Scenes/Chapters/Chapter1JamadagnisAshram.unity";
        const string Dummy = "Assets/Kevin Iglesias/Human Animations/Unity Demo Scenes/Human Melee Animations/Prefabs/Characters/HumanM_Dummy_Red.prefab";
        static AnimationClip Clip(string path) => AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>().First(c => !c.name.StartsWith("__"));
        [InitializeOnLoadMethod]
        static void QueueAppearanceUpgrade() { EditorApplication.delayCall += UpgradeAppearance; }

        // Upgrade already-authored NPCs without regenerating placements or overwriting scene edits.
        static void UpgradeAppearance()
        {
            const string prefabPath = Folder + "/ChapterOneNPC.prefab";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            if (!prefab || prefab.GetComponent<NpcAppearance>()) return;
            var contents = PrefabUtility.LoadPrefabContents(prefabPath);
            try
            {
                var appearance = contents.AddComponent<NpcAppearance>(); appearance.journal = null;
                PrefabUtility.SaveAsPrefabAsset(contents, prefabPath);
            }
            finally { PrefabUtility.UnloadPrefabContents(contents); }
            foreach (var appearance in UnityEngine.Object.FindObjectsByType<NpcAppearance>(FindObjectsSortMode.None)) appearance.Refresh();
            Debug.Log("NPC availability colors installed: green interactible / grey unavailable.");
        }
        static Vector3 Ground(float x, float z)
        {
            var terrain = Terrain.activeTerrain;
            return new Vector3(x, terrain ? terrain.SampleHeight(new Vector3(x, 0, z)) + terrain.transform.position.y + .05f : 25, z);
        }
        [MenuItem("Tools/Tapasya/Chapter 1/Populate NPCs")]
        public static void Install()
        {
            if (Application.isPlaying) throw new InvalidOperationException("Exit Play mode first.");
            if (UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty) throw new InvalidOperationException("Save the current scene first.");
            if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Tapasya", "NPC");
            var scene = EditorSceneManager.OpenScene(Scene);
            var existing = GameObject.Find("Chapter 1 NPCs");
            if (existing) UnityEngine.Object.DestroyImmediate(existing);
            var root = new GameObject("Chapter 1 NPCs");
            var journal = root.AddComponent<ChapterOneQuests>();
            // Reuse the Arena mannequin and its locomotion controller; add civilian states to a local copy.
            string controllerPath = Folder + "/Civilian.controller";
            if (!AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath))
                if (!AssetDatabase.CopyAsset("Assets/Starter Assets/Runtime/ThirdPersonController/Character/Animations/StarterAssetsThirdPerson.controller", controllerPath)) throw new Exception("Locomotion controller missing.");
            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
            var idle = Clip("Assets/Animations/NPC/Male/Idles/HumanM@Idle01.fbx");
            var walk = Clip("Assets/Animations/NPC/Male/Movement/Walk/HumanM@Walk01_Forward.fbx");
            var talk = Clip("Assets/Animations/NPC/Male/Social/Conversation/HumanM@Talk01.fbx");
            var gathering = Clip("Assets/Animations/NPC/Male/Work/Gathering/HumanM@Gathering01.fbx");
            var machine = controller.layers[0].stateMachine;
            foreach (NpcActivity.State state in Enum.GetValues(typeof(NpcActivity.State)))
            {
                string name = "NPC_" + state;
                var node = machine.states.FirstOrDefault(s => s.state.name == name).state;
                if (state == NpcActivity.State.Interacting || state == NpcActivity.State.Sleeping)
                { if (node) machine.RemoveState(node); continue; }
                if (!node) node = machine.AddState(name);
                node.motion = state == NpcActivity.State.Walking ? walk : state == NpcActivity.State.Talking ? talk : state == NpcActivity.State.Working ? gathering : idle;
                if (state == NpcActivity.State.Idle) machine.defaultState = node;
            }
            var baseModel = AssetDatabase.LoadAssetAtPath<GameObject>(Dummy);
            if (!baseModel) throw new Exception("Arena mannequin missing: " + Dummy);
            var template = UnityEngine.Object.Instantiate(baseModel); template.name = "ChapterOneNPC";
            var animator = template.GetComponent<Animator>(); animator.runtimeAnimatorController = controller; animator.applyRootMotion = false;
            var arena = AssetDatabase.LoadAssetAtPath<GameObject>(MeleeEnemySetup.PrefabPath(4));
            var arenaRenderer = arena ? arena.GetComponentInChildren<SkinnedMeshRenderer>() : null;
            if (arenaRenderer) foreach (var renderer in template.GetComponentsInChildren<SkinnedMeshRenderer>()) renderer.sharedMaterials = arenaRenderer.sharedMaterials;
            var agent = template.AddComponent<NavMeshAgent>(); agent.speed = 1.2f; agent.angularSpeed = 180; agent.height = 1.8f; agent.radius = .3f; agent.stoppingDistance = .2f;
            var collider = template.AddComponent<CapsuleCollider>(); collider.height = 1.8f; collider.radius = .3f; collider.center = Vector3.up * .9f;
            template.AddComponent<NpcActivity>(); template.AddComponent<NpcDialogue>(); template.AddComponent<NpcAppearance>();
            var reusable = PrefabUtility.SaveAsPrefabAsset(template, Folder + "/ChapterOneNPC.prefab");
            UnityEngine.Object.DestroyImmediate(template);
            Add(reusable, root, "Sage Jamadagni", "Teachings", -15, -8, "teaching", "altar", "Visit the fire altar and reflect on patience. Return when you are ready.", "Visit the fire altar, then return to me.", "Patience gives strength its purpose.");
            var renuka = Add(reusable, root, "Renuka", "Household and gathering", -25, -8, "gathering", "herbs", "Gather the three herb bundles along the forest route and bring them to me.", "Bring back all three herb bundles from the forest route.", "Thank you, Rama. These herbs will help the household.");
            renuka.requiredCount = 3; renuka.requiresObject = true; Patrol(renuka, root, new Vector2(-25,-12), new Vector2(-23,-26));
            for (int i = 0; i < 4; i++) Add(reusable, root, "Elder Brother " + (i+1), "Physical training", -6 + i*2, 13, "training", "training-route", "Reach the training marker at the end of the clearing, then return.", "Finish the marked training route before returning.", "Well done. Steady effort builds strength.");
            Add(reusable, root, "Ashram Disciple", "Tutorial", -10, -17, "tutorial", "entrance", "Welcome, Rama. Use movement and look controls to explore. Visit the entrance marker, then return; use Interact to speak or gather.", "Try visiting the entrance marker and return to speak with me.", "You are ready. Sage Jamadagni is near the main hermitage.");
            var dweller = Add(reusable, root, "Forest Dweller", "Forest exploration", 0, 56, "exploration", "forest-clearing", "Explore the marked forest clearing and return. Follow the gathering route.", "Follow the route into the forest clearing, then return.", "You have learned the forest path. Travel with care.");
            Patrol(dweller, root, new Vector2(-2,56), new Vector2(2,60));
            Add(reusable, root, "Mountain Sage", "Meditation", 65, 40, "meditation", "rest", "Pause at the nearby resting point. Let your attention settle, then return.", "Visit the resting point beside the trail, then return.", "A quiet mind sees the path clearly.");
            Objective(root, "Fire altar reflection", "teaching", "altar", "Reflect at the fire altar", 0, -3);
            Objective(root, "Entrance marker", "tutorial", "entrance", "Observe the ashram entrance", -10, -23);
            Objective(root, "Training route marker", "training", "training-route", "Complete the training route", -4, 23);
            Objective(root, "Forest clearing marker", "exploration", "forest-clearing", "Explore the forest clearing", 0, 68);
            Objective(root, "Mountain resting point", "meditation", "rest", "Pause and reflect", 63, 39);
            for (int i=0;i<3;i++) Objective(root, "Herb bundle " + (i+1), "gathering", "herbs", "Gather herbs", -3+i*2, 40+i*5, true);
            // Bake physical terrain and structures, excluding NPC colliders from collection.
            foreach (var c in root.GetComponentsInChildren<Collider>()) c.enabled = false;
            var navigation = new GameObject("Chapter 1 NPC Navigation"); navigation.transform.SetParent(root.transform);
            var surface = navigation.AddComponent<NavMeshSurface>(); surface.useGeometry = NavMeshCollectGeometry.PhysicsColliders;
            surface.collectObjects = CollectObjects.Volume; surface.center = new Vector3(20, 40, 25); surface.size = new Vector3(160, 100, 160);
            surface.BuildNavMesh();
            if (!surface.navMeshData) throw new Exception("NPC navigation bake failed.");
            AssetDatabase.CreateAsset(surface.navMeshData, AssetDatabase.GenerateUniqueAssetPath(Folder + "/ChapterOneNavigation.asset"));
            foreach (var c in root.GetComponentsInChildren<Collider>()) c.enabled = true;
            foreach (var npc in root.GetComponentsInChildren<NpcDialogue>())
            {
                if (!NavMesh.SamplePosition(npc.transform.position, out var hit, 3, NavMesh.AllAreas)) throw new Exception("NPC has no walkable placement: " + npc.displayName);
                npc.transform.position = hit.position;
            }
            var player = UnityEngine.Object.FindFirstObjectByType<StarterAssets.ThirdPersonController>();
            if (!player) throw new Exception("Chapter 1 player missing.");
            var interactor = player.GetComponent<NpcInteractor>(); if (!interactor) interactor = player.gameObject.AddComponent<NpcInteractor>();
            interactor.journal = journal;
            BuildUI(root, interactor);
            EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene); AssetDatabase.SaveAssets();
            Directory.CreateDirectory("Artifacts/Chapter1NPC");
            File.WriteAllText("Artifacts/Chapter1NPC/setup-report.txt", "Created 9 NPCs, reusable prefab, copied locomotion controller, baked navigation, dialogue UI, and 8 objective markers.\nAvailable and used: idle, walk, Talk01 (Basic Motions), Gathering01 (Crafting). Farming also available but requires plow prop setup.\nMissing and omitted: sweeping/ritual preparation, giving/receiving, meditation, sleeping. Handover returns to Waiting without an animation; no sleeping state is configured.\nQuest progress is session-only. No new character models, animations or combat systems.\n");
            Debug.Log("Chapter 1 NPC setup complete: 9 mannequins and 8 objective markers.");
        }
        static NpcDialogue Add(GameObject prefab, GameObject root, string name, string role, float x, float z, string quest, string objective, string intro, string reminder, string thanks)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform); go.name = name; go.transform.position = Ground(x,z);
            var dialogue = go.GetComponent<NpcDialogue>(); dialogue.displayName = name; dialogue.role = role; dialogue.questId = quest; dialogue.objectiveId = objective;
            dialogue.introduction = intro; dialogue.reminder = reminder; dialogue.thanks = thanks;
            string path = Folder + "/" + name.Replace(" ", "") + ".prefab";
            PrefabUtility.SaveAsPrefabAssetAndConnect(go, path, InteractionMode.AutomatedAction);
            return dialogue;
        }
        static void Patrol(NpcDialogue npc, GameObject root, params Vector2[] positions)
        {
            var activity = npc.GetComponent<NpcActivity>(); activity.activity = NpcActivity.State.Working;
            activity.route = positions.Select((p,i) => { var waypoint = new GameObject(npc.name + " Activity " + i); waypoint.transform.SetParent(root.transform); waypoint.transform.position = Ground(p.x,p.y); return waypoint.transform; }).ToArray();
        }
        static void Objective(GameObject root, string name, string quest, string id, string prompt, float x, float z, bool collect = false)
        {
            // Reuse scene vegetation/stone materials for visible placeholder objective markers.
            var go = GameObject.CreatePrimitive(collect ? PrimitiveType.Capsule : PrimitiveType.Cylinder); go.name = name;
            go.transform.SetParent(root.transform); go.transform.position = Ground(x,z) + Vector3.up * .2f; go.transform.localScale = collect ? new Vector3(.25f,.2f,.25f) : new Vector3(.8f,.08f,.8f);
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            var marker = go.AddComponent<NpcObjective>(); marker.questId = quest; marker.objectiveId = id; marker.prompt = prompt; marker.collect = collect;
        }
        static void BuildUI(GameObject root, NpcInteractor interactor)
        {
            var canvasObject = new GameObject("NPC Dialogue", typeof(RectTransform), typeof(Canvas), typeof(UnityEngine.UI.CanvasScaler), typeof(UnityEngine.UI.GraphicRaycaster)); canvasObject.transform.SetParent(root.transform);
            var canvas = canvasObject.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 50;
            var scaler = canvasObject.GetComponent<UnityEngine.UI.CanvasScaler>(); scaler.uiScaleMode = UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920,1080);
            var panel = new GameObject("Dialogue text", typeof(RectTransform), typeof(UnityEngine.UI.Image)); panel.transform.SetParent(canvasObject.transform,false);
            var rect = panel.GetComponent<RectTransform>(); rect.anchorMin = new Vector2(.2f,.04f); rect.anchorMax = new Vector2(.8f,.24f); rect.offsetMin = rect.offsetMax = Vector2.zero;
            panel.GetComponent<UnityEngine.UI.Image>().color = new Color(.07f,.06f,.04f,.9f);
            var label = new GameObject("Caption", typeof(RectTransform), typeof(UnityEngine.UI.Text)); label.transform.SetParent(panel.transform,false);
            var textRect = label.GetComponent<RectTransform>(); textRect.anchorMin = Vector2.zero; textRect.anchorMax = Vector2.one; textRect.offsetMin = new Vector2(20,12); textRect.offsetMax = new Vector2(-20,-12);
            var text = label.GetComponent<UnityEngine.UI.Text>(); text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); text.fontSize = 25; text.color = Color.white; text.raycastTarget = false; interactor.caption = text;
            var button = panel.AddComponent<UnityEngine.UI.Button>(); button.targetGraphic = panel.GetComponent<UnityEngine.UI.Image>(); interactor.actionButton = button;
        }
    }
}
