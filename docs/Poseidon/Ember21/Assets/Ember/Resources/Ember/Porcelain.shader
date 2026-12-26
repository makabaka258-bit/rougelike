Shader "Hidden/Kite/Porcelain"
{
    Properties { _MainTex ("Scene", 2D)="white"{} }
    SubShader {
        Cull Off ZWrite Off ZTest Always
        CGINCLUDE
        #include "UnityCG.cginc"
        sampler2D _MainTex, _Halo;
        float4 _MainTex_TexelSize;
        float _Meters, _Range;
        UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
        float sampleZ(float2 uv) {
            float z=SAMPLE_DEPTH_TEXTURE(_CameraDepthTexture,uv);
            #if defined(UNITY_REVERSED_Z)
            z=1-z;
            #endif
            return z*_Range;
        }
        float3 blur(float2 p,float2 offset){
            float3 c=tex2D(_MainTex,p).rgb*.24;
            c+=(tex2D(_MainTex,p+offset*1.39).rgb+tex2D(_MainTex,p-offset*1.39).rgb)*.305;
            return c+(tex2D(_MainTex,p+offset*3.22).rgb+tex2D(_MainTex,p-offset*3.22).rgb)*.075;
        }
        float4 bright(v2f_img i):SV_Target {
            float3 c=tex2D(_MainTex,i.uv).rgb;
            return float4(max(c-.77,0),1);
        }
        float4 horizontal(v2f_img i):SV_Target {return float4(blur(i.uv,float2(_MainTex_TexelSize.x,0)),1);}
        float4 vertical(v2f_img i):SV_Target {return float4(blur(i.uv,float2(0,_MainTex_TexelSize.y)),1);}
        float contribution(float difference,float radius){
            return saturate(difference/(radius+.01)) * saturate(1-abs(difference)*1.45);
        }
        float4 finish(v2f_img i):SV_Target {
            float2 p=i.uv;
            float2 uv=p;
            #if UNITY_UV_STARTS_AT_TOP
            if(_MainTex_TexelSize.y<0) uv.y=1-uv.y;
            #endif
            float3 c=tex2D(_MainTex,p).rgb;
            float z=sampleZ(uv);
            float2 pixel=abs(_MainTex_TexelSize.xy);
            float occ=0;
            // Opposite samples cancel on a ramp. Wide differences are silhouettes.
            [unroll] for(int n=0;n<10;n++){
                float r=(n+1)*.033;
                float2 dp=float2(cos(n*2.4),sin(n*2.4))*pixel*(r/_Meters);
                float a=z-sampleZ(uv+dp), b=z-sampleZ(uv-dp);
                occ+=contribution(a,r)*saturate(1+b/(r+.01))
                    +contribution(b,r)*saturate(1+a/(r+.01));
            }
            c*=1-min(.38,occ*.074);
            c+=tex2D(_Halo,p).rgb*float3(.65,.51,.37);
            float l=dot(c,float3(.26,.63,.11));
            c=lerp(l.xxx,c,1.13);
            c=lerp(float3(.019,.047,.081),c,smoothstep(-.15,.28,l)*.48+.52);
            c=(c-.36)*1.075+.36;
            c-=max(0,c-.83)*.33;
            float2 v=2*p-1;
            c*=1-.125*smoothstep(.53,1.88,dot(v,v));
            return float4(c,1);
        }
        ENDCG
        Pass {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment bright
            ENDCG
        }
        Pass {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment horizontal
            ENDCG
        }
        Pass {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment vertical
            ENDCG
        }
        Pass {
            CGPROGRAM
            #pragma target 4.0
            #pragma vertex vert_img
            #pragma fragment finish
            ENDCG
        }
    }
}
