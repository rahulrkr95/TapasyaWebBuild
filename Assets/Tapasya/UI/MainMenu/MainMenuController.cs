using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;

namespace Tapasya.UI
{
    [ExecuteAlways]
    [RequireComponent(typeof(UIDocument))]
    public sealed class MainMenuController : MonoBehaviour
    {
        static bool showChaptersOnLoad;

        public static void ReturnToChapterSelection()
        {
            showChaptersOnLoad = true;
            Time.timeScale = 1;
            SceneManager.LoadScene("MainMenu");
        }

        public string arenaScene = "ForestArena";
        public string childhoodScene = "Chapter1JamadagnisAshram";
        private Button endlessButton, techTreeButton, storyButton;
        private Label statusLabel;
        private VisualElement homeContent, chapterPanel;
        private Button chapterOneButton, chaptersBackButton;
        private bool loading;
        private float loadProgress;
        private string loadCaption;
        private UIDocument document;
        private VisualElement boundRoot;
        private bool boundForPlay;
        private MainMenuAtmosphere atmosphere;

        private void OnEnable()
        {
            document = GetComponent<UIDocument>();
            BindWhenReady();
        }

        private void Update() => BindWhenReady();

        private void BindWhenReady()
        {
            if (!document) document = GetComponent<UIDocument>();
            var root = document ? document.rootVisualElement : null;
            if (root == null || root.Q<Button>("chapterTwoButton") == null) return;
            bool playing = Application.IsPlaying(gameObject);
            if (boundRoot == root && boundForPlay == playing &&
                (!playing || (endlessButton != null && endlessButton.panel == root.panel))) return;
            Unbind();
            boundRoot = root;
            boundForPlay = playing;
            root.AddToClassList("document-root");
            root.style.unityFontDefinition = FontDefinition.FromFont(Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));
            if (!playing) return;
            atmosphere = new MainMenuAtmosphere(root.Q<VisualElement>("menuScreen"));
            loading = false;
            Time.timeScale = 1;
            UnityEngine.Cursor.lockState = CursorLockMode.None;
            UnityEngine.Cursor.visible = true;
            Tapasya.Audio.AudioMenu.Bind(root);
            endlessButton = root.Q<Button>("endlessButton");
            techTreeButton = root.Q<Button>("techTreeButton");
            storyButton = root.Q<Button>("storyButton");
            homeContent = root.Q<VisualElement>("homeContent");
            chapterPanel = root.Q<VisualElement>("chapterPanel");
            chapterOneButton = root.Q<Button>("chapterOneButton");
            chaptersBackButton = root.Q<Button>("chaptersBackButton");
            chapterOneButton.clicked += StartChapterOne;
            chaptersBackButton.clicked += CloseChapters;
            root.Q<Button>("chapterTwoButton").SetEnabled(false);
            root.Q<VisualElement>("menuScreen").RemoveFromClassList("choosing-chapter");
            chapterPanel.AddToClassList("hidden");
            homeContent.RemoveFromClassList("hidden");
            bool storyAvailable = Application.CanStreamedLevelBeLoaded(childhoodScene);
            if (storyButton != null)
            {
                storyButton.EnableInClassList("hidden", !storyAvailable);
                storyButton.SetEnabled(storyAvailable);
                storyButton.clicked += StartStory;
            }
            statusLabel = root.Q<Label>("statusLabel");
            endlessButton.SetEnabled(true);
            statusLabel.text = "";
            endlessButton.clicked += StartEndless;
            if (techTreeButton != null) techTreeButton.clicked += OpenTechTree;
            if (showChaptersOnLoad)
            {
                showChaptersOnLoad = false;
                if (storyAvailable) StartStory();
                else endlessButton.Focus();
            }
            else (storyAvailable ? storyButton ?? endlessButton : endlessButton).Focus();
        }

        public void OpenTechTree()
        {
            if (loading) return;
            Tapasya.TechTree.TechTreeOverlay.Show(GetComponent<UIDocument>().rootVisualElement,
                () => { if (this && isActiveAndEnabled) techTreeButton?.Focus(); });
        }

        public void StartStory()
        {
            if (loading || !Application.CanStreamedLevelBeLoaded(childhoodScene)) return;
            homeContent.AddToClassList("hidden");
            chapterPanel.RemoveFromClassList("hidden");
            GetComponent<UIDocument>().rootVisualElement.Q<VisualElement>("menuScreen").AddToClassList("choosing-chapter");
            statusLabel.text = "";
            chapterOneButton.Focus();
        }
        private void CloseChapters()
        {
            if (loading) return;
            chapterPanel.AddToClassList("hidden");
            GetComponent<UIDocument>().rootVisualElement.Q<VisualElement>("menuScreen").RemoveFromClassList("choosing-chapter");
            homeContent.RemoveFromClassList("hidden");
            statusLabel.text = "";
            if (showChaptersOnLoad)
            {
                showChaptersOnLoad = false;
                StartStory();
            }
            else storyButton.Focus();
        }
        private void StartChapterOne() { LoadMode(childhoodScene, "Entering Chapter 1: Jamadagni's Ashram…"); }
        public void StartEndless() { LoadMode(arenaScene, "Entering the forest arena…"); }
        private void LoadMode(string scene, string message)
        {
            if (loading) return;
            if (!Application.CanStreamedLevelBeLoaded(scene))
            {
                statusLabel.text = "Level unavailable. Check the build scene list.";
                Debug.LogError("Scene missing from build settings: " + scene, this);
                return;
            }
            loading = true;
            loadProgress = 0;
            loadCaption = message;
            endlessButton.SetEnabled(false);
            storyButton?.SetEnabled(false);
            chapterOneButton?.SetEnabled(false);
            chaptersBackButton?.SetEnabled(false);
            statusLabel.text = message;
            try
            {
                StartCoroutine(LoadWithScreen(scene));
            }
            catch (System.Exception exception)
            {
                loading = false;
                endlessButton.SetEnabled(true);
                storyButton?.SetEnabled(true);
                chapterOneButton?.SetEnabled(true);
                chaptersBackButton?.SetEnabled(true);
                statusLabel.text = "Could not enter the level. Please try again.";
                Debug.LogException(exception, this);
            }
        }

        private System.Collections.IEnumerator LoadWithScreen(string scene)
        {
            yield return null;
            yield return new WaitForEndOfFrame();
            AsyncOperation operation = null;
            try { operation = SceneManager.LoadSceneAsync(scene); }
            catch (System.Exception error) { Debug.LogException(error, this); }
            if (operation == null)
            {
                loading = false;
                endlessButton.SetEnabled(true); storyButton?.SetEnabled(true); chapterOneButton?.SetEnabled(true); chaptersBackButton?.SetEnabled(true);
                statusLabel.text = "Could not enter the level. Please try again."; yield break;
            }
            operation.allowSceneActivation = false;
            float began = Time.realtimeSinceStartup;
            bool warmsArena = scene == Combat.ArenaWarmup.SceneName;
            float sceneShare = warmsArena ? .65f : 1f;
            while (operation.progress < .9f || Time.realtimeSinceStartup - began < .7f)
            {
                loadProgress = Mathf.Clamp01(operation.progress / .9f) * sceneShare;
                yield return null;
            }
            loadProgress = sceneShare;
            if (warmsArena) loadCaption = "Preparing Arena";
            yield return null;
            operation.allowSceneActivation = true;
        }

        private void OnGUI()
        {
            if (loading) Combat.ArenaWarmup.DrawLoadingScreen(loadCaption, loadProgress);
        }

        private void OnDisable()
        {
            Unbind();
            boundRoot = null;
            document = null;
        }

        private void Unbind()
        {
            atmosphere?.Dispose();
            atmosphere = null;
            if (endlessButton != null) endlessButton.clicked -= StartEndless;
            if (storyButton != null) storyButton.clicked -= StartStory;
            if (techTreeButton != null) techTreeButton.clicked -= OpenTechTree;
            if (chapterOneButton != null) chapterOneButton.clicked -= StartChapterOne;
            if (chaptersBackButton != null) chaptersBackButton.clicked -= CloseChapters;
        }
    }
}
