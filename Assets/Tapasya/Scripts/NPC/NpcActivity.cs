using UnityEngine;
using UnityEngine.AI;

namespace Tapasya.NPC
{
    [RequireComponent(typeof(Animator), typeof(NavMeshAgent))]
    public sealed class NpcActivity : MonoBehaviour
    {
        public enum State { Idle, Walking, Working, Talking, Interacting, Waiting, Sleeping }
        public State activity = State.Idle;
        public Transform[] route = new Transform[0];
        public float dwellSeconds = 6;
        [SerializeField] bool followTerrainHeight;
        [System.Serializable] public sealed class Routine
        {
            public string phase;
            public State[] activities = new[] { State.Idle, State.Working };
            public Transform[] route = new Transform[0];
            public float dwellSeconds = 6;
        }
        public Routine[] chapterRoutines = new Routine[0];
        ChapterOneQuests journal;
        int chapterStage = -1, activityIndex;
        State[] cycle;
        public State Current { get; private set; }
        Animator animator;
        NavMeshAgent agent;
        Terrain terrain;
        Transform listener;
        int point;
        float remaining;
        bool conversing;
        void Awake() { animator = GetComponent<Animator>(); agent = GetComponent<NavMeshAgent>(); animator.applyRootMotion = false; }
        public void UseVisualAnimator(Animator visual)
        {
            if (!visual || animator == visual) return;
            if (animator) animator.enabled = false;
            animator = visual;
            animator.applyRootMotion = false;
            Set(Current);
        }

        void OnEnable()
        {
            journal = FindFirstObjectByType<ChapterOneQuests>();
            if (journal) journal.Changed += RefreshRoutine;
            chapterStage = -1;
        }
        void Start()
        {
            if (followTerrainHeight && Terrain.activeTerrain)
            {
                terrain = Terrain.activeTerrain;
                // Keep the agent on the baked paths and place the character on the current terrain.
                agent.updatePosition = false;
                LateUpdate();
            }
            RefreshRoutine(); remaining = dwellSeconds; Set(activity);
        }

        void LateUpdate()
        {
            if (!terrain) return;
            Vector3 position = agent.isOnNavMesh ? agent.nextPosition : transform.position;
            float ground = terrain.SampleHeight(position) + terrain.transform.position.y;
            position.y = Mathf.Max(position.y, ground + .03f);
            transform.position = position;
        }
        void RefreshRoutine()
        {
            if (!journal || chapterRoutines.Length == 0 || chapterStage == journal.Stage) return;
            chapterStage = journal.Stage;
            var routine = chapterRoutines[Mathf.Clamp(chapterStage, 0, chapterRoutines.Length - 1)];
            if (routine == null) return;
            route = routine.route ?? new Transform[0]; cycle = routine.activities;
            activityIndex = point = 0;
            activity = cycle != null && cycle.Length > 0 ? cycle[0] : State.Idle;
            dwellSeconds = Mathf.Max(1, routine.dwellSeconds); remaining = dwellSeconds;
            if (agent && agent.isOnNavMesh) { agent.ResetPath(); agent.isStopped = conversing; }
            if (!conversing && animator) Set(activity);
        }
        void NextActivity()
        {
            if (cycle != null && cycle.Length > 0) activity = cycle[(++activityIndex) % cycle.Length];
            Set(activity); remaining = dwellSeconds;
        }
        void Set(State state)
        {
            Current = state;
            string name = "NPC_" + state;
            if (animator.HasState(0, Animator.StringToHash(name))) animator.CrossFadeInFixedTime(name, .2f);
        }
        public void BeginConversation(Transform player)
        {
            conversing = true; listener = player;
            if (agent.isOnNavMesh) agent.isStopped = true;
            Set(State.Talking);
        }
        public void EndConversation(bool handover)
        {
            conversing = false; listener = null; remaining = handover ? 1.5f : .7f;
            bool hasHandover = handover && animator.HasState(0, Animator.StringToHash("NPC_Interacting"));
            Set(hasHandover ? State.Interacting : State.Waiting);
        }
        void Update()
        {
            RefreshRoutine();
            if (Time.timeScale <= 0) return;
            var pose = animator.GetCurrentAnimatorStateInfo(0);
            if (!animator.IsInTransition(0) && !pose.loop && pose.normalizedTime >= 1)
                animator.Play("NPC_" + Current, 0, 0);
            if (conversing)
            {
                var animation = animator.GetCurrentAnimatorStateInfo(0);
                if (!animator.IsInTransition(0) && !animation.loop && animation.normalizedTime >= 1)
                    animator.Play("NPC_Talking", 0, 0);
                if (listener)
                {
                    var delta = listener.position - transform.position; delta.y = 0;
                    if (delta.sqrMagnitude > .01f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(delta), 180 * Time.deltaTime);
                }
                return;
            }
            if (Current == State.Interacting || Current == State.Waiting)
            {
                remaining -= Time.deltaTime;
                if (remaining > 0) return;
                if (agent.isOnNavMesh) agent.isStopped = false;
                if (route.Length > 0 && agent.isOnNavMesh && agent.hasPath) Set(State.Walking);
                else { Set(activity); remaining = dwellSeconds; }
                return;
            }
            if (route.Length == 0 || !agent.isOnNavMesh)
            { remaining -= Time.deltaTime; if (remaining <= 0) NextActivity(); return; }
            if (Current == State.Walking)
            {
                if (agent.pathPending) return;
                if (!agent.hasPath || agent.remainingDistance <= agent.stoppingDistance + .15f)
                { agent.ResetPath(); NextActivity(); }
                return;
            }
            remaining -= Time.deltaTime;
            if (remaining > 0) return;
            remaining = dwellSeconds;
            var target = route[point]; point = (point + 1) % route.Length;
            if (!target) return;
            var path = new NavMeshPath();
            if (agent.CalculatePath(target.position, path) && path.status == NavMeshPathStatus.PathComplete)
            { agent.isStopped = false; agent.SetPath(path); Set(State.Walking); }
        }
        void OnDisable() { if (journal) journal.Changed -= RefreshRoutine; if (agent && agent.isOnNavMesh) { agent.ResetPath(); agent.isStopped = true; } conversing = false; listener = null; }
        // Existing animation clips may emit footstep events; NPC movement has no player audio dependency.
        void OnFootstep(AnimationEvent evt) { }
        void OnLand(AnimationEvent evt) { }
    }
}
