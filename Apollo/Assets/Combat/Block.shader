Shader "Apollo/Stone" {
 Properties { _Color ("Tint", Color) = (1,1,1,1) }
 SubShader {
  Pass {
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #include "UnityCG.cginc"
   float4 _Color;
   struct Data { float4 pos : SV_POSITION; float3 tint : TEXCOORD0; };
   Data vert(appdata_base v) {
    Data o;
    o.pos = UnityObjectToClipPos(v.vertex);
    float3 n = UnityObjectToWorldNormal(v.normal);
    float key = saturate(dot(n, normalize(float3(-.6,1,-.35))));
    o.tint = _Color.rgb * (float3(.43,.48,.63) + .67 * key + .25 * max(0,n.z));
    return o;
   }
   float4 frag(Data i) : SV_Target {return float4(i.tint,1);}
   ENDCG
  }
 }
}
