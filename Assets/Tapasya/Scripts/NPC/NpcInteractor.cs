using UnityEngine;
using UnityEngine.InputSystem;

namespace Tapasya.NPC
{
    public sealed class NpcInteractor : MonoBehaviour
    {
        public ChapterOneQuests journal;
        public UnityEngine.UI.Text caption;
        public UnityEngine.UI.Button actionButton;
        public bool IsTalking => current;
        public bool MissionJournalVisible { get; set; }
        NpcDialogue current, nearest;
        NpcObjective objective;
        NpcDialogue[] npcs;
        NpcObjective[] objectives;
        StarterAssets.ThirdPersonController motor;
        bool motorWasEnabled;
        PlayerInput input;
        bool hasCombatInput;
        DialogueCameraFocus dialogueCamera;
        AudioSource dialogueVoice;
        string currentLine;
        int conversationStartedFrame, voiceSkippedFrame = -1;
        bool VoicePlaying => dialogueVoice && dialogueVoice.clip && (dialogueVoice.isPlaying || AudioListener.pause);
        void Start()
        {
            npcs = FindObjectsByType<NpcDialogue>(FindObjectsSortMode.None);
            objectives = FindObjectsByType<NpcObjective>(FindObjectsSortMode.None);
            motor = GetComponent<StarterAssets.ThirdPersonController>(); input = GetComponent<PlayerInput>();
            hasCombatInput = GetComponent<Tapasya.Combat.CombatInput>();
            dialogueVoice = gameObject.AddComponent<AudioSource>();
            dialogueVoice.playOnAwake = false; dialogueVoice.spatialBlend = 0;
            if (actionButton) actionButton.onClick.AddListener(OnButton);
        }
        public void RefreshTargets() { npcs = FindObjectsByType<NpcDialogue>(FindObjectsSortMode.None); objectives = FindObjectsByType<NpcObjective>(FindObjectsSortMode.None); }
        void OnButton() { TryInteract(); }
        bool Visible(Transform target, float range)
        {
            Vector3 origin = transform.position + Vector3.up, delta = target.position + Vector3.up - origin;
            if (delta.sqrMagnitude > range * range) return false;
            foreach (var hit in Physics.RaycastAll(origin, delta.normalized, delta.magnitude, ~0, QueryTriggerInteraction.Ignore))
                if (!hit.transform.IsChildOf(transform) && !hit.transform.IsChildOf(target)) return false;
            return true;
        }
        void Update()
        {
            if (!journal) return;
            if (dialogueVoice) dialogueVoice.volume = Tapasya.Audio.GameAudio.EffectsVolume;
            if (current && (!current.isActiveAndEnabled || !isActiveAndEnabled)) Close(false);
            if (Time.timeScale <= 0)
            {
                if (actionButton) actionButton.gameObject.SetActive(false);
                return;
            }
            if (current && (!current.IsInteractible(journal) || !Visible(current.transform, current.interactionRange + 1))) Close(false);
            if (current && VoicePlaying && Time.frameCount > conversationStartedFrame &&
                ((Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame) ||
                 (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame))) SkipVoice();
            nearest = null; objective = null;
            float best = float.MaxValue;
            if (!current && npcs != null)
                foreach (var npc in npcs)
                {
                    if (!npc || !npc.IsInteractible(journal) || !Visible(npc.transform, npc.interactionRange)) continue;
                    float d = (npc.transform.position - transform.position).sqrMagnitude;
                    if (d < best) { nearest = npc; best = d; }
                }
            if (!current && !nearest && objectives != null)
                foreach (var item in objectives)
                {
                    if (!item || !item.isActiveAndEnabled || !item.Available(journal) || !Visible(item.transform, item.range)) continue;
                    float d = (item.transform.position - transform.position).sqrMagnitude;
                    if (d < best) { objective = item; best = d; }
                }
            if (caption)
                caption.text = current ? current.displayName + "\n" + currentLine + (VoicePlaying ? "\n[Tap screen to skip voice]" : "\n[Interact: continue / Esc: leave]") : nearest ? "Talk to " + nearest.displayName + " [Interact]" : objective ? objective.prompt + " [Interact]" : journal.ObjectiveText;
            if (caption && !current) caption.text = (MissionJournalVisible ? "" : journal.ObjectiveText + "\n\n") + (nearest ? "Talk to " + nearest.displayName + " [Interact]" : objective ? objective.prompt + " [Interact]" : "");
            if (actionButton) { actionButton.gameObject.SetActive(!MissionJournalVisible || current || nearest || objective); actionButton.interactable = (current || nearest || objective) && !VoicePlaying; }
            if (current && !VoicePlaying && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) Close(false);
            if (!hasCombatInput && input && input.inputIsActive && (input.actions.FindAction("Player/PickupThrow")?.WasPressedThisFrame() ?? false)) TryInteract();
        }
        public bool TryInteract()
        {
            if (!isActiveAndEnabled || !journal || Time.timeScale <= 0 || (input && !input.inputIsActive)) return false;
            if (current) { if (Time.frameCount == conversationStartedFrame || Time.frameCount == voiceSkippedFrame) return true; if (VoicePlaying) { SkipVoice(); return true; } bool handover = current.Commit(journal); Close(handover); return true; }
            var combat = GetComponent<Tapasya.Combat.ShastraCombatController>();
            if (combat && (combat.IsBusy || combat.IsBlocking || (combat.Health && combat.Health.IsDead))) return false;
            if (nearest && nearest.IsInteractible(journal) && Visible(nearest.transform, nearest.interactionRange))
            {
                current = nearest; current.GetComponent<NpcActivity>().BeginConversation(transform);
                conversationStartedFrame = Time.frameCount;
                if (motor) { motorWasEnabled = motor.enabled; motor.enabled = false; }
                var brain = Camera.main ? Camera.main.GetComponent<Unity.Cinemachine.CinemachineBrain>() : null;
                var vcam = brain ? brain.ActiveVirtualCamera as Unity.Cinemachine.CinemachineVirtualCameraBase : null;
                if (vcam)
                {
                    dialogueCamera = vcam.GetComponent<DialogueCameraFocus>();
                    if (!dialogueCamera) dialogueCamera = vcam.gameObject.AddComponent<DialogueCameraFocus>();
                    dialogueCamera.Focus(current.transform, transform);
                }
                currentLine = current.Read(journal);
                dialogueVoice.clip = current.VoiceFor(currentLine);
                dialogueVoice.volume = Tapasya.Audio.GameAudio.EffectsVolume;
                if (dialogueVoice.clip) dialogueVoice.Play();
                else Debug.LogWarning("No voice recording for " + current.displayName + ": " + currentLine, current);
                return true;
            }
            if (objective && Visible(objective.transform, objective.range)) { objective.Record(journal); return true; }
            return false;
        }
        public void SkipVoice()
        {
            if (!current || !VoicePlaying || Time.frameCount == conversationStartedFrame) return;
            dialogueVoice.Stop(); dialogueVoice.clip = null;
            voiceSkippedFrame = Time.frameCount;
        }
        void Close(bool handover)
        {
            if (dialogueVoice) dialogueVoice.Stop();
            if (dialogueCamera) dialogueCamera.Release();
            if (current) current.GetComponent<NpcActivity>().EndConversation(handover);
            current = null; currentLine = null; if (motor) motor.enabled = motorWasEnabled;
        }
        void OnDisable() { if (current) Close(false); if (caption) caption.text = ""; }
        void OnDestroy() { if (actionButton) actionButton.onClick.RemoveListener(OnButton); if (dialogueVoice) Destroy(dialogueVoice); }
    }
}


