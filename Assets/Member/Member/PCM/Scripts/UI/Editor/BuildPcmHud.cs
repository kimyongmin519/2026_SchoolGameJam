using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using PCM.UI.Containers;
using PCM.UI.Components;
using K=PCM.UI.Components.HudInk.Kind;
namespace PCM.UI.Editor
{
    public static class BuildPcmHud
    {
        const string Folder="Assets/Member/Member/PCM/";
        static RectTransform Rect(Transform parent,string name,float x,float y,float w,float h,float ax=.5f,float ay=.5f)
        {
            var t=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            t.gameObject.layer=5;t.SetParent(parent,false);
            t.anchorMin=t.anchorMax=new Vector2(ax,ay);t.sizeDelta=new Vector2(w,h);t.anchoredPosition=new Vector2(x,y);
            return t;
        }
        static HudInk Ink(Transform p,K k,float x,float y,float w,float h,bool cutout=false)
        {
            var g=Rect(p,k.ToString(),x,y,w,h).gameObject.AddComponent<HudInk>();
            g.kind=k;g.color=cutout?Color.black:Color.white;g.raycastTarget=false;return g;
        }
        static Text Label(RectTransform t,string value,int size,bool cutout=false)
        {
            var a=t.gameObject.AddComponent<Text>();
            a.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            a.alignment=TextAnchor.MiddleCenter;a.fontStyle=FontStyle.Bold;a.fontSize=size;
            a.text=value;a.color=cutout?Color.black:Color.white;a.raycastTarget=false;return a;
        }
        static ProgressBarUI Bar(RectTransform t,int amount,int max,bool xp=false)
        {
            var bar=t.gameObject.AddComponent<ProgressBarUI>();
            if(!xp){
                Ink(t,K.Gauge,0,0,280,34);
                bar.normal=Label(Rect(t,"Value",0,0,270,34),amount+"/"+max,23);
            }else{
                var track=Ink(t,K.Divider,0,0,0,3).rectTransform;
                track.anchorMin=new Vector2(0,.5f);track.anchorMax=new Vector2(1,.5f);
            }
            var mask=bar.mask=Rect(t,"Mask",0,0,0,0);
            mask.anchorMin=Vector2.zero;mask.anchorMax=Vector2.one;mask.gameObject.AddComponent<RectMask2D>();
            var fill=bar.content=Rect(mask,"Progress Fill",0,0,0,0,0,.5f);
            fill.pivot=new Vector2(0,.5f);fill.anchorMin=Vector2.zero;fill.anchorMax=Vector2.up;
            if(xp){
                var f=Ink(fill,K.Experience,0,0,0,0).rectTransform;
                f.anchorMin=Vector2.zero;f.anchorMax=Vector2.one;
            }else{
                Ink(fill,K.Capsule,0,0,280,34).kind=K.Fill;
                bar.inverted=Label(Rect(fill,"Value",0,0,270,34),amount+"/"+max,23,true);
            }
            bar.SetValue(amount,max);return bar;
        }
        [MenuItem("Tools/PCM/Add HUD to PCM Scene")]
        public static void Build()
        {
            var scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            if(scene.path!=Folder+"Scene/PCM Scene.unity" || EditorApplication.isPlayingOrWillChangePlaymode)
                throw new System.Exception("Open PCM Scene in Edit Mode");
            if(Object.FindAnyObjectByType<RuntimeUI>())throw new System.Exception("HUD already present");
            var cam=Camera.main;
            if(!cam)cam=Object.FindAnyObjectByType<Camera>();
            cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=Color.black;
            var root=Rect(null,"PCM HUD",0,0,1920,1080);
            var go=root.gameObject;
            go.AddComponent<Canvas>().renderMode=RenderMode.ScreenSpaceOverlay;
            var sc=go.AddComponent<CanvasScaler>();sc.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            sc.referenceResolution=new Vector2(1920,1080);sc.matchWidthOrHeight=.5f;
            go.AddComponent<GraphicRaycaster>();
            var ui=go.AddComponent<RuntimeUI>();
            var stats=Rect(root,"Player Status",257,-74,450,100,0,1);
            Ink(stats,K.Face,-172,0,100,100);Ink(stats,K.Heart,-76,23,32,32);Ink(stats,K.Bolt,-76,-23,32,32);
            ui.health=Bar(Rect(stats,"Health",89,23,280,34),85,100);
            ui.stamina=Bar(Rect(stats,"Stamina",89,-23,280,34),60,100);
            ui.timer=Label(Rect(root,"Timer",0,-48,230,72,.5f,1),"00:00",54);
            var top=Rect(root,"Navigation",-110,-130,190,240,1,1);
            ui.pauseIcon=Ink(top,K.Pause,65,84,60,60);ui.pauseIcon.raycastTarget=true;
            ui.pauseIcon.gameObject.AddComponent<PauseControl>();
            ui.radar=Ink(top,K.Radar,8,-32,148,148,true);
            ui.radar.contacts=new Vector2[]{new(.08f,.72f),new(-.4f,-.55f),new(.6f,-.2f),new(-.6f,.3f)};
            var voice=Rect(root,"Voice",0,150,760,116,.5f,0);
            ui.voice=voice.gameObject.AddComponent<VoiceUIContainer>();
            Ink(voice,K.Capsule,0,0,760,116);
            ui.voice.icon=Ink(voice,K.Weapon,-301,0,86,86,true);
            Ink(voice,K.Divider,-235,0,2,80,true);
            Ink(voice,K.Mic,-191,0,54,70,true);
            ui.voice.wave=Ink(voice,K.Wave,96,0,470,95,true);
            var xp=Rect(root,"Experience",0,8,0,16,0,0);xp.anchorMax=Vector2.right;
            ui.experience=Bar(xp,59,100,true);
            ui.level=Label(Rect(root,"Level",81,43,130,48,0,0),"레벨 12",34);
            Canvas.ForceUpdateCanvases();
            var prefab=PrefabUtility.SaveAsPrefabAssetAndConnect(go,Folder+"Prefab/PCM HUD.prefab",InteractionMode.AutomatedAction);
            if(!prefab)throw new System.Exception("Prefab failed");
            ui.source=Object.FindAnyObjectByType<VoiceWeapon>();
            PrefabUtility.RecordPrefabInstancePropertyModifications(ui);
            if(!EventSystem.current && !Object.FindAnyObjectByType<EventSystem>())
                new GameObject("EventSystem",typeof(EventSystem),typeof(StandaloneInputModule));
            if(!EditorSceneManager.SaveScene(scene))throw new System.Exception("Save failed");
            Verify();
        }
        public static void Verify()
        {
            Canvas.ForceUpdateCanvases();
            var hud=Object.FindAnyObjectByType<RuntimeUI>();
            if(!hud.source || !hud.voice.wave || !hud.health.mask || !hud.stamina.content || !hud.radar || !hud.experience.mask || !hud.timer.font)throw new System.Exception("Bindings missing");
            Debug.Log("PCM HUD verified");
        }
    }
}
