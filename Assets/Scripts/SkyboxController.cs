using UnityEngine;
using UnityEngine.Rendering;
using Mirror;
using DG.Tweening;

public class SkyboxController : NetworkBehaviour
{
    [SerializeField] private Light directionalLight;

    [SerializeField] private Material daySkyboxMaterial;
    [SerializeField] private Material nightSkyboxMaterial;

    [SerializeField] private float transitionDuration = 3f;

    [ClientRpc]
    public void SetSkyToDay()
    {
        DOTween.Kill(this);

        // Мгновенно меняем скайбокс и обновляем окружение
        RenderSettings.skybox = daySkyboxMaterial;
        DynamicGI.UpdateEnvironment();

        RenderSettings.fog = false;
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        if (directionalLight != null)
        {
            directionalLight.DOIntensity(1f, transitionDuration)
                .SetTarget(this);
        }

        DOTween.To(() => RenderSettings.ambientSkyColor,
            x => RenderSettings.ambientSkyColor = x,
            new Color(1f, 0.43f, 0.23f),
            transitionDuration).SetTarget(this);

        DOTween.To(() => RenderSettings.ambientEquatorColor,
            x => RenderSettings.ambientEquatorColor = x,
            new Color(1f, 0.72f, 0.63f),
            transitionDuration).SetTarget(this);

        DOTween.To(() => RenderSettings.ambientGroundColor,
            x => RenderSettings.ambientGroundColor = x,
            new Color(0.71f, 0.27f, 0.20f),
            transitionDuration).SetTarget(this);

        daySkyboxMaterial.SetFloat("_Exposure", 1.3f);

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
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
        if (directionalLight != null)
        {
            directionalLight.DOIntensity(0.1f, transitionDuration)
                .SetTarget(this);
        }

        DOTween.To(() => RenderSettings.ambientSkyColor,
            x => RenderSettings.ambientSkyColor = x,
            new Color(0.0024f, 0.1725f, 0.4313f),
            transitionDuration).SetTarget(this);

        DOTween.To(() => RenderSettings.ambientEquatorColor,
            x => RenderSettings.ambientEquatorColor = x,
            new Color(0.0408f, 0.0999f, 0.1698f),
            transitionDuration).SetTarget(this);

        DOTween.To(() => RenderSettings.ambientGroundColor,
            x => RenderSettings.ambientGroundColor = x,
            Color.black,
            transitionDuration).SetTarget(this);

        nightSkyboxMaterial.SetFloat("_Exposure", 0.7f);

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