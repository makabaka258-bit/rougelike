Shader "Ember/Ink"
{
    Properties { _MainTex("Ink", 2D) = "white" {} }
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            struct Stroke {float4 p:SV_POSITION; float2 uv:TEXCOORD0; fixed4 c:COLOR;};
            sampler2D _MainTex;
            float _Glyph;
            Stroke vert(float4 p:POSITION, float2 uv:TEXCOORD0, fixed4 c:COLOR)
            {
                Stroke o;
                o.p=UnityObjectToClipPos(p);o.uv=uv;o.c=c;
                return o;
            }
            fixed4 frag(Stroke i):SV_Target
            {
                fixed4 fill=tex2D(_MainTex,i.uv);
                return fixed4(lerp(fill.rgb,1,_Glyph),fill.a)*i.c;
            }
            ENDCG
        }
    }
}
