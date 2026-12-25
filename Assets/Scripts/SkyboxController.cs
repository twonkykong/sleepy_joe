using UnityEngine;
using UnityEngine.Rendering;
using Mirror;
using UnityEngine.Rendering.PostProcessing;
using DG.Tweening;

public class SkyboxController : NetworkBehaviour
{
    [SerializeField] private Light directionalLight;

    [SerializeField] private Material daySkyboxMaterial;
    [SerializeField] private Material nightSkyboxMaterial;

    [SerializeField] private float transitionDuration = 3f;

    [System.Serializable]
    public class LightingState
    {
        public Color sky, horizon, ground, sun;
        public float strength, exposure;
    }
    public LightingState day = new LightingState {
        sky=new Color(.65f,.73f,.9f), horizon=new Color(.55f,.52f,.51f),
        ground=new Color(.29f,.255f,.31f), sun=new Color(1,.875f,.72f), strength=.82f, exposure=.78f
    };
    public LightingState night = new LightingState {
        sky=new Color(.17f,.245f,.43f), horizon=new Color(.087f,.118f,.21f),
        ground=new Color(.032f,.037f,.072f), sun=new Color(.47f,.61f,1), strength=.095f, exposure=.45f
    };
    public PostProcessVolume nightLook;
    public PostProcessVolume[] looks;

    void Start()
    {
        if (!Application.isMobilePlatform && QualitySettings.GetQualityLevel()>1) return;
        foreach(var volume in looks)
        {
            if(!volume) continue;
            var profile=volume.profile;
            if(profile.TryGetSettings(out AmbientOcclusion ao)) ao.active=false;
            if(profile.TryGetSettings(out Bloom bloom)) bloom.active=false;
        }
    }

    void Transition(LightingState state, float weight)
    {
        if(nightLook) DOTween.To(()=>nightLook.weight,v=>nightLook.weight=v,weight,transitionDuration).SetTarget(this);
        if(directionalLight) directionalLight.DOColor(state.sun,transitionDuration).SetTarget(this);
    }

    [ClientRpc]
    public void SetSkyToDay()
    {
        DOTween.Kill(this);

        // Мгновенно меняем скайбокс и обновляем окружение
        RenderSettings.skybox = daySkyboxMaterial;
        DynamicGI.UpdateEnvironment();

        RenderSettings.fog = false;
        Transition(day,0);
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        if (directionalLight != null)
        {
            directionalLight.DOIntensity(day.strength, transitionDuration)
                .SetTarget(this);
        }

        DOTween.To(() => RenderSettings.ambientSkyColor,
            x => RenderSettings.ambientSkyColor = x,
            day.sky,
            transitionDuration).SetTarget(this);

        DOTween.To(() => RenderSettings.ambientEquatorColor,
            x => RenderSettings.ambientEquatorColor = x,
            day.horizon,
            transitionDuration).SetTarget(this);

        DOTween.To(() => RenderSettings.ambientGroundColor,
            x => RenderSettings.ambientGroundColor = x,
            day.ground,
            transitionDuration).SetTarget(this);

        daySkyboxMaterial.SetFloat("_Exposure", day.exposure);

        // Финальное обновление после завершения всех твинов
        DOVirtual.DelayedCall(transitionDuration, () =>
        {
            DynamicGI.UpdateEnvironment();
        }).SetTarget(this);
    }

    [ClientRpc]
    public void SetSkyToNight()
    {
        DOTween.Kill(this);

        RenderSettings.skybox = nightSkyboxMaterial;
        DynamicGI.UpdateEnvironment();

        RenderSettings.fog = true;
        Transition(night,1);
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        if (directionalLight != null)
        {
            directionalLight.DOIntensity(night.strength, transitionDuration)
                .SetTarget(this);
        }

        DOTween.To(() => RenderSettings.ambientSkyColor,
            x => RenderSettings.ambientSkyColor = x,
            night.sky,
            transitionDuration).SetTarget(this);

        DOTween.To(() => RenderSettings.ambientEquatorColor,
            x => RenderSettings.ambientEquatorColor = x,
            night.horizon,
            transitionDuration).SetTarget(this);

        DOTween.To(() => RenderSettings.ambientGroundColor,
            x => RenderSettings.ambientGroundColor = x,
            night.ground,
            transitionDuration).SetTarget(this);

        nightSkyboxMaterial.SetFloat("_Exposure", night.exposure);

        DOVirtual.DelayedCall(transitionDuration, () =>
        {
            DynamicGI.UpdateEnvironment();
        }).SetTarget(this);
    }

    private void OnDestroy()
    {
        DOTween.Kill(this);
    }
}