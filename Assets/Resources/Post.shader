Shader "Hidden/LunarPost" {
Properties { _MainTex("",2D)="black"{} }
SubShader { Cull Off ZWrite Off ZTest Always
CGINCLUDE
#include "UnityCG.cginc"
sampler2D _MainTex,_Bloom; float4 _MainTex_TexelSize;
half3 box(float2 uv,float o){float2 d=_MainTex_TexelSize.xy*o;return (tex2D(_MainTex,uv+d).rgb+tex2D(_MainTex,uv-d).rgb+tex2D(_MainTex,uv+float2(d.x,-d.y)).rgb+tex2D(_MainTex,uv+float2(-d.x,d.y)).rgb)*.25;}
half4 bright(v2f_img i):SV_Target{return half4(max(box(i.uv,1)-.85,0),1);}
half4 blur(v2f_img i):SV_Target{return half4(box(i.uv,1.5),1);}
half4 final(v2f_img i):SV_Target{
 half3 c=tex2D(_MainTex,i.uv).rgb;c=max(c+(c-box(i.uv,1))*.4,0);c+=tex2D(_Bloom,i.uv).rgb*1.1;
 c=(c*(2.51*c+.03))/(c*(2.43*c+.59)+.14);float2 d=i.uv-.5;c*=1-dot(d,d)*.6;return half4(saturate(c),1);}
ENDCG
Pass{CGPROGRAM
#pragma vertex vert_img
#pragma fragment bright
ENDCG}
Pass{CGPROGRAM
#pragma vertex vert_img
#pragma fragment blur
ENDCG}
Pass{CGPROGRAM
#pragma vertex vert_img
#pragma fragment final
ENDCG}
}}
