Shader "Kite/Guide"
{
    SubShader {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            float4 _KiteFeet, _Guide;
            float _KiteClock;
            struct output {float4 pos:SV_POSITION;float3 data:TEXCOORD0;float3 delta:TEXCOORD1;};
            output vert(float4 vertex:POSITION,float3 route:TEXCOORD0) {
                output o;
                o.pos=UnityObjectToClipPos(vertex);
                o.data=route;
                o.delta=vertex.xyz-_KiteFeet.xyz;
                return o;
            }
            float4 frag(output i):SV_Target {
                float r=length(i.delta);
                float fade=smoothstep(1.45,3,r)*(1-smoothstep(10,16,r))*(1-smoothstep(1.5,3.2,abs(i.delta.y)));
                fade*=.78+.22*sin(i.data.x*1.32-_KiteClock*3.1);
                float3 c=lerp(float3(.22,.96,.88),float3(1,.76,.27),saturate(2-_Guide.x));
                if(_Guide.x==5)c=float3(.83,.66,1);
                if(_Guide.x==4)c=float3(1,.75,.21);
                if(_Guide.x==3)c=float3(1,.97,.84);
                if(i.data.y<0)c=float3(.035,.13,.16);
                return float4(c,fade*_Guide.y);
            }
            ENDCG
        }
    }
}
