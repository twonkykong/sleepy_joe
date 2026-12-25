Shader "Hidden/SleepyJoe/DreamMist" {
HLSLINCLUDE
#include "Packages/com.unity.postprocessing/PostProcessing/Shaders/StdLib.hlsl"
TEXTURE2D_SAMPLER2D(_MainTex,sampler_MainTex);
TEXTURE2D_SAMPLER2D(_CameraDepthTexture,sampler_CameraDepthTexture);
float4 _Range, _ShadowTone, _Mist;
float4 Frag(VaryingsDefault i):SV_Target {
 float2 uv=i.texcoordStereo;
 float4 src=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv);
 float z=LinearEyeDepth(SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture,sampler_CameraDepthTexture,uv));
 float3 c=src.rgb;
 #ifndef UNITY_COLORSPACE_GAMMA
 c=sqrt(max(c,0));
 #endif
 float l=dot(c,float3(.26,.64,.10));
 float haze=saturate((z-_Range.x)/_Range.y);
 haze=haze*(2-haze);
 float3 moon=lerp(c,l*_Mist.rgb*2.35,.61);
 float3 tone=moon+_ShadowTone.rgb*(1-smoothstep(.02,.38,l))*.6;
 tone=lerp(tone,c,smoothstep(.22,.76,l));
 tone=lerp(tone,_Mist.rgb,.78*haze);
 float2 p=i.texcoord*2-1;
 tone*=1-.36*smoothstep(.34,1.7,dot(p,p));
 c=lerp(c,tone,_Range.z);
 #ifndef UNITY_COLORSPACE_GAMMA
 c*=c;
 #endif
 return float4(c,src.a);
}
ENDHLSL
SubShader { Cull Off ZWrite Off ZTest Always
 Pass {
 HLSLPROGRAM
 #pragma vertex VertDefault
 #pragma fragment Frag
 ENDHLSL
 }
}
}
