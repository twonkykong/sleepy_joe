Shader "SleepyJoe/MenuNocturne" {
Properties { _MainTex("Scene",2D)="white"{} _Amount("Night",Range(0,1))=1 }
SubShader { Cull Off ZWrite Off ZTest Always
Pass {
CGPROGRAM
#pragma vertex vert_img
#pragma fragment frag
#include "UnityCG.cginc"
sampler2D _MainTex;
half _Amount;
float4 _Lamp;
half4 frag(v2f_img i):SV_Target {
 float3 c=tex2D(_MainTex,i.uv).rgb;
 #if defined(UNITY_COLORSPACE_GAMMA)
 c=GammaToLinearSpace(c);
 #endif
 float l=dot(c,float3(.25,.55,.2));
 float3 blue=max(0,c-float3(.012,.036,.041))*float3(1.1,.68,1.52)+float3(.0025,.004,.015);
 float warm=saturate((c.r-c.g*.43)*10);
 float3 col=lerp(blue,c*float3(1.48,.78,.51),warm);
 col+=float3(.65,.27,.055)*smoothstep(.15,.83,l);
 float2 delta=(i.uv-_Lamp.xy)*float2(_Lamp.z,1);
 float d2=dot(delta,delta);
 col+=_Lamp.w*float3(1,.36,.065)*(.2*exp(-d2*92)+.24*exp(-d2*530));
 col=lerp(c,col,_Amount);
 #if defined(UNITY_COLORSPACE_GAMMA)
 col=LinearToGammaSpace(col);
 #endif
 return float4(col,1);
}
ENDCG
}
}
}
