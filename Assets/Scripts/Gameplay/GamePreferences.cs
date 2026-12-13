using System;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.InputSystem;

namespace ToduStudios.WaterPolo
{
    public enum MatchGraphicsQuality { Low, Medium, High }
    /// <summary>Local user preferences; applies presentation controls without changing authored tuning or match rules.</summary>
    [DisallowMultipleComponent]
    public sealed class GamePreferences : MonoBehaviour
    {
        public const string StorageKey="ToduStudios.WaterPolo.UI.v1";
        [Serializable] public sealed class Values
        {
            public int version=1;
            public bool automaticGoalReplays=true;
            public float cameraHeight=1f;
            public float master=1f,sfx=1f,crowd=1f,zoom=1f,smoothing=1f;
            public MatchGraphicsQuality graphics=MatchGraphicsQuality.High;
            public int controlSize=1;
            public float controlOpacity=0.88f;
            public MatchCameraView cameraView=MatchCameraView.Lengthwise;
        }
        [SerializeField] private GameplayCamera gameplayCamera;
        [SerializeField] private MatchAtmosphere atmosphere;
        [SerializeField] private WaterInteractionEffects effects;
        [SerializeField] private UniversalAdditionalCameraData cameraData;
        [SerializeField] private bool sceneCameraShortcut = true;
        private Values values=new Values();
        private bool dirty,originalShadows,originalPost;
        private InputAction toggleCamera;
        public Values Current=>JsonUtility.FromJson<Values>(JsonUtility.ToJson(values));
        public bool SupportsCrowd=>atmosphere!=null && atmosphere.SupportsCrowdAudio;
        internal MatchGraphicsQuality Graphics => values.graphics;
        public bool AutomaticGoalReplays => values.automaticGoalReplays;
        public void ToggleGoalReplays(){values.automaticGoalReplays=!values.automaticGoalReplays;Commit();}
        public event Action Changed;
        private void Awake()
        {
            toggleCamera=new InputAction("CameraView",InputActionType.Button,"<Keyboard>/f6");
            if(cameraData!=null){originalShadows=cameraData.renderShadows;originalPost=cameraData.renderPostProcessing;}
            Reload();
        }
        private void OnEnable()=>toggleCamera?.Enable();
        private void Update(){if(sceneCameraShortcut&&toggleCamera!=null&&toggleCamera.WasPressedThisFrame()&&(gameplayCamera==null||!gameplayCamera.CinematicOverride))SetCameraView(values.cameraView==MatchCameraView.Lengthwise?1:0);}
        private void OnDestroy()=>toggleCamera?.Dispose();
        private static float Valid(float value,float fallback,float min,float max)=>float.IsNaN(value) || float.IsInfinity(value)?fallback:Mathf.Clamp(value,min,max);
        public void Reload()
        {
            values=new Values();
            try
            {
                string json=PlayerPrefs.GetString(StorageKey,"");
                if(!string.IsNullOrEmpty(json)){var loaded=new Values();JsonUtility.FromJsonOverwrite(json,loaded);if(loaded.version==1)values=loaded;}
            }
            catch(ArgumentException){values=new Values();}
            Normalize();dirty=false;Apply();Changed?.Invoke();
        }
        private void Normalize()
        {
            values.master=Valid(values.master,1f,0f,1f);values.sfx=Valid(values.sfx,1f,0f,1f);values.crowd=Valid(values.crowd,1f,0f,1f);
            values.cameraHeight=Valid(values.cameraHeight<=0f?1f:values.cameraHeight,1f,.8f,1.25f);
            values.zoom=Valid(values.zoom,1f,0.85f,1.25f);values.smoothing=Valid(values.smoothing,1f,0.65f,1.8f);
            if(!Enum.IsDefined(typeof(MatchGraphicsQuality),values.graphics))values.graphics=MatchGraphicsQuality.High;
            if(!Enum.IsDefined(typeof(MatchCameraView),values.cameraView))values.cameraView=MatchCameraView.Lengthwise;
            values.controlSize=Mathf.Clamp(values.controlSize,0,2);
            values.controlOpacity=Valid(values.controlOpacity,0.88f,0.4f,1f);
        }
        public void SetMaster(float v){values.master=v;Commit();}
        public void SetSfx(float v){values.sfx=v;Commit();}
        public void SetCrowd(float v){values.crowd=v;Commit();}
        public void SetHeight(float v){values.cameraHeight=v;Commit();}
        public void SetZoom(float v){values.zoom=v;Commit();}
        public void SetSmoothing(float v){values.smoothing=v;Commit();}
        public void SetGraphics(int v){values.graphics=(MatchGraphicsQuality)v;Commit();}
        public void SetControlSize(int v){values.controlSize=v;Commit();}
        public void SetControlOpacity(float v){values.controlOpacity=v;Commit();}
        public void SetCameraView(int v){values.cameraView=v==1?MatchCameraView.SidelineBroadcast:MatchCameraView.Lengthwise;Commit();}
        private void Commit(){Normalize();dirty=true;Apply();Changed?.Invoke();}
        private void Apply()
        {
            AudioListener.volume=values.master;
            if(atmosphere!=null)atmosphere.SetVolumes(values.sfx,values.crowd);
            if(gameplayCamera!=null){gameplayCamera.SidelineElevation=values.cameraHeight;gameplayCamera.SetView(values.cameraView);gameplayCamera.SetUserPreferences(values.zoom,values.smoothing);}
            if(effects!=null)
                effects.Quality=effects.UsesContactSampling
                    ? values.graphics==MatchGraphicsQuality.Low?WaterEffectsQuality.Low:
                        values.graphics==MatchGraphicsQuality.Medium?WaterEffectsQuality.Standard:WaterEffectsQuality.High
                    : values.graphics==MatchGraphicsQuality.Low?WaterEffectsQuality.Off:
                        values.graphics==MatchGraphicsQuality.Medium?WaterEffectsQuality.Low:WaterEffectsQuality.Standard;
            if(cameraData!=null)
            {cameraData.renderShadows=values.graphics==MatchGraphicsQuality.High && originalShadows;cameraData.renderPostProcessing=values.graphics==MatchGraphicsQuality.High && originalPost;}
        }
        public void Save(){if(!dirty)return;PlayerPrefs.SetString(StorageKey,JsonUtility.ToJson(values));PlayerPrefs.Save();dirty=false;}
        private void OnApplicationPause(bool paused){if(paused)Save();}
        private void OnDisable(){toggleCamera?.Disable();Save();}
    }
}
