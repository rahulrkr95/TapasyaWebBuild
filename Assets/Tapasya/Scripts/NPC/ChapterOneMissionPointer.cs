using UnityEngine;

namespace Tapasya.NPC
{
    // Follows the closest actionable main-story destination, including moving NPCs.
    public sealed class ChapterOneMissionPointer : MonoBehaviour
    {
        ChapterOneQuests journal;
        Transform player;
        NpcDialogue[] npcs;
        NpcObjective[] objectives;
        Canvas canvas;
        UnityEngine.UI.Text label, arrow;
        RectTransform panel;
        Camera view;
        public string Destination { get; private set; }
        public void Initialize(ChapterOneQuests quests, Transform actor)
        {
            journal=quests; player=actor;
            npcs=FindObjectsByType<NpcDialogue>(FindObjectsSortMode.None);
            objectives=FindObjectsByType<NpcObjective>(FindObjectsSortMode.None);
            var go=new GameObject("Current mission pointer",typeof(RectTransform),typeof(Canvas),typeof(UnityEngine.UI.CanvasScaler));
            go.transform.SetParent(transform,false);canvas=go.GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=20;
            var scaler=go.GetComponent<UnityEngine.UI.CanvasScaler>();scaler.uiScaleMode=UnityEngine.UI.CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
            panel=(RectTransform)go.transform;
            label=Text("Destination",new Vector2(320,64));arrow=Text("Direction",new Vector2(40,40));arrow.fontSize=32;
        }
        UnityEngine.UI.Text Text(string name,Vector2 size)
        {
            var go=new GameObject(name,typeof(RectTransform),typeof(UnityEngine.UI.Text),typeof(UnityEngine.UI.Outline));go.transform.SetParent(canvas.transform,false);
            var text=go.GetComponent<UnityEngine.UI.Text>();text.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");text.fontSize=20;text.alignment=TextAnchor.MiddleCenter;text.color=new Color(1,.85f,.35f);text.raycastTarget=false;
            text.rectTransform.sizeDelta=size;go.GetComponent<UnityEngine.UI.Outline>().effectColor=new Color(0,0,0,.9f);return text;
        }
        bool Pending(string id)
        {
            if(journal.CurrentQuest==null)return false;
            foreach(var objective in journal.CurrentQuest.objectives)
                if(objective.id==id)return journal.Count(id)<objective.requiredCount;
            return false;
        }
        void LateUpdate()
        {
            if(!journal||!player||!canvas)return;
            if(!view)view=Camera.main;
            bool found=false;Vector3 destination=default;float nearest=float.PositiveInfinity;string title=null;
            foreach(var npc in npcs)
            {
                if(!npc||!npc.IsInteractible(journal))continue;
                string id=npc.displayName.Contains("Jamadagni")?(journal.IsActive("introduction")?"meet-jamadagni":journal.IsActive("training")&&journal.Count("brother-strike")>=2?"jamadagni-unarmed":journal.IsActive("ascent")?(journal.Count("bhargavastra-cast")==0?"bhargavastra-lesson":"kalastambhanastra-lesson"):journal.Count("forest-request")==0?"forest-request":journal.Count("herbs")>=3?"return-herbs":null):npc.displayName.Contains("Renuka")?(journal.Count("water-drawn")>0?"water":"meet-renuka"):npc.displayName.Contains("Brother")?"meet-brother":npc.displayName.Contains("Disciple")?"meet-disciple":null;
                if(Pending(id))Consider(npc.transform.position,npc.displayName,ref found,ref nearest,ref destination,ref title);
            }
            foreach(var objective in objectives)
                if(objective&&objective.isActiveAndEnabled&&Pending(objective.objectiveId)&&objective.Available(journal))
                    Consider(objective.transform.position,objective.prompt,ref found,ref nearest,ref destination,ref title);
            var story = GetComponent<ChildhoodStoryScene>();
            Vector3 activityPosition = default;
            string activityTitle = null;
            bool activityDestination = story && story.TryGetActivityDestination(out activityPosition, out activityTitle);
            if (activityDestination)
            {
                found = false; nearest = float.PositiveInfinity;
                Consider(activityPosition, activityTitle, ref found, ref nearest, ref destination, ref title);
            }
            if(!activityDestination&&((Pending("summit")&&journal.Count("wind-crossing")>0)||Pending("ritual")))
            {
                var summit=new Vector3(90,0,96);if(Terrain.activeTerrain)summit.y=Terrain.activeTerrain.SampleHeight(summit)+Terrain.activeTerrain.transform.position.y;
                Consider(summit,Pending("summit")?"Reach the summit":"Havan Kund ritual",ref found,ref nearest,ref destination,ref title);
            }
            var interactor=player.GetComponent<NpcInteractor>();
            // MissionJournalVisible means this HUD owns the journal, even when collapsed.
            // Opening that journal pauses the game, which is already handled here.
            bool visible=!(story&&story.InCinematic)&&found&&view&&Time.timeScale>0&&!(interactor&&interactor.IsTalking);
            label.enabled=arrow.enabled=visible;Destination=found?title:null;if(!visible)return;
            Vector3 screen=view.WorldToScreenPoint(destination+Vector3.up*2.3f);
            Vector2 center=new Vector2(Screen.width,Screen.height)*.5f;
            Vector2 delta=(Vector2)screen-center;if(screen.z<0)delta=-delta;
            bool off=screen.z<=0||screen.x<100||screen.x>Screen.width-100||screen.y<140||screen.y>Screen.height-140;
            Vector2 point=off?center+delta*(Mathf.Min((center.x-170)/Mathf.Max(1,Mathf.Abs(delta.x)),(center.y-160)/Mathf.Max(1,Mathf.Abs(delta.y)))):(Vector2)screen;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(panel,point,null,out var local);
            arrow.rectTransform.anchoredPosition=local;arrow.text=off?"▲":"◆";
            arrow.rectTransform.localRotation=off?Quaternion.Euler(0,0,Mathf.Atan2(delta.y,delta.x)*Mathf.Rad2Deg-90):Quaternion.identity;
            label.rectTransform.anchoredPosition=local+Vector2.down*45;
            label.text=title+"\n"+Mathf.RoundToInt(Mathf.Sqrt(nearest))+" m";
        }
        void Consider(Vector3 position,string title,ref bool found,ref float nearest,ref Vector3 destination,ref string text)
        {
            float distance=(position-player.position).sqrMagnitude;if(distance>=nearest)return;
            found=true;nearest=distance;destination=position;text=title;
        }
    }
}
