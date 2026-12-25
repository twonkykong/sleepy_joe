using UnityEngine;
using UnityEngine.Rendering.PostProcessing;

[System.Serializable, PostProcess(typeof(DreamMistRenderer), PostProcessEvent.AfterStack, "Sleepy Joe/Dream Mist")]
public sealed class DreamMist : PostProcessEffectSettings
{
    [Range(0,1)] public FloatParameter strength = new FloatParameter { value=.86f };
    public ColorParameter mist = new ColorParameter { value=new Color(.27f,.41f,.59f) };
    public ColorParameter shadows = new ColorParameter { value=new Color(.035f,.055f,.14f) };
    [Range(0,15)] public FloatParameter start = new FloatParameter { value=3 };
    [Range(4,60)] public FloatParameter distance = new FloatParameter { value=19 };
    public override bool IsEnabledAndSupported(PostProcessRenderContext context) => enabled.value && strength.value>0;
}

public sealed class DreamMistRenderer : PostProcessEffectRenderer<DreamMist>
{
    Shader shader;
    public override void Init() => shader=Resources.Load<Shader>("DreamMist");
    public override DepthTextureMode GetCameraFlags() => DepthTextureMode.Depth;
    public override void Render(PostProcessRenderContext context)
    {
        var sheet=context.propertySheets.Get(shader);
        sheet.properties.SetVector("_Mist",settings.mist.value);
        sheet.properties.SetVector("_ShadowTone",settings.shadows.value);
        sheet.properties.SetVector("_Range",new Vector4(settings.start,settings.distance,settings.strength,0));
        context.command.BlitFullscreenTriangle(context.source,context.destination,sheet,0);
    }
}
