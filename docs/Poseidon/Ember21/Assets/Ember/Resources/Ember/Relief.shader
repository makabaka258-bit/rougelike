Shader "Kite/Ember Relief"
{
    Properties {
        _Color ("Tint", Color) = (1,1,1,1)
        [HideInInspector] _EmberDeck ("Storey", Float) = 0
        _Kind ("Surface", Float) = 0
        _Block ("Block edge", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "DisableBatching"="True" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            Cull Off
            CGPROGRAM
            #pragma target 4.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase nolightmap nodirlightmap nodynlightmap novertexlight
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"
            #include "Section.cginc"
            float4 _Color;
            float _Kind, _Block, _Contact;
            sampler2D _KiteGrain;
            struct appdata {
                float4 vertex:POSITION;
                float3 normal:NORMAL;
                float4 color:COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct v2f {
                float4 pos:SV_POSITION;
                float3 world:TEXCOORD0;
                float3 n:TEXCOORD1;
                float4 tint:COLOR;
                float3 edge:TEXCOORD2;
                SHADOW_COORDS(3)
            };
            v2f vert(appdata v) {
                UNITY_SETUP_INSTANCE_ID(v);
                v2f o;
                o.pos=UnityObjectToClipPos(v.vertex);
                o.world=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.n=UnityObjectToWorldNormal(v.normal);
                o.tint=v.color*_Color;
                // Signed local distances to the nearest lateral edges via the vertex normal.
                o.edge=float3((v.vertex.x+.5),(v.vertex.y+.5),(v.vertex.z+.5)) + abs(v.normal)*2;
                TRANSFER_SHADOW(o);
                return o;
            }
            float3 Sea(float3 p, float3 tint){
                float2 st=p.xz*float2(.053,.115);
                float2 t=_KiteClock*float2(.017,.029);
                float3 waves=tex2D(_KiteGrain,st*.43+t).rgb;
                float3 swell=tex2D(_KiteGrain,st*.65-t.yx+waves.r*.11).rgb;
                float ridge=abs(swell.r+waves.r-1);
                float3 col=lerp(float3(.017,.17,.25),float3(.06,.59,.62),saturate(.1+waves.r*.63+swell.r*.36));
                col+=float3(.28,.54,.53)*(1-smoothstep(.002,.027+fwidth(ridge),ridge)) * smoothstep(.37,.73,swell.g);
                col+=float3(1,.87,.53)*smoothstep(.72,.87,waves.g*.48+swell.g*.52);
                return col*.82+tint*.21;
            }
            float4 frag(v2f i, fixed face : VFACE):SV_Target {
                if(_Kind==9)return float4(1,0,1,1);
                float3 p=i.world;
                ArchitecturalSection(p);
                float3 n=normalize(i.n)*(face<0?-1:1);
                float3 an=abs(n);
                float2 st = an.y>.61 ? p.xz : (an.x>an.z ? p.zy : p.xy);
                float3 tint=i.tint.rgb;
                float3 grain=tex2D(_KiteGrain,st*.29).rgb;
                float3 coarse=tex2D(_KiteGrain,st*.075).rgb;
                float3 lightDir=_WorldSpaceLightPos0.xyz;
                float shade=SHADOW_ATTENUATION(i);
                float facing=saturate(dot(n,lightDir));
                float3 bounce=lerp(float3(.24,.25,.31),float3(.43,.55,.68),saturate(.5+n.y*.5));
                bounce+=saturate(dot(n,float3(.68,0,.73)))*float3(.14,.094,.055);
                float3 lit=bounce+facing*shade*float3(.78,.61,.40);
                float3 col=tint;
                float grit=(grain.g-.5)*.11+(grain.b-.5)*.073+(coarse.r-.5)*.16;
                float3 view=UNITY_MATRIX_V[2].xyz;
                float spec=pow(saturate(dot(normalize(view+lightDir),n)),18);
                if(_Kind==1){
                    float w=tex2D(_KiteGrain,st*float2(.076,1.05)+coarse.r*.11).g;
                    grit+=(w-.5)*.24;
                    col*=float3(1.06,.94,.86);
                }
                if(_Kind==2){
                    col=col*float3(1.08,.89,.69)+float3(.49,.35,.16)*(.14+spec+pow(1-saturate(dot(n,view)),3));
                    col=lerp(col,float3(.11,.43,.41),smoothstep(.61,.89,coarse.g)*.52);
                }
                if(_Kind==3) col=lerp(dot(col,float3(.3,.6,.1)),col,1.3);
                if(_Kind==4) col=col*float3(.78,1.02,.89)+float3(.09,.07,.01)*saturate(n.y);
                col*=lit * (1+grit);
                float3 edge=min(abs(i.edge),abs(1-i.edge));
                float e=min(min(edge.x,edge.y),edge.z);
                float pixel=max(.001,fwidth(e));
                float bevel=(1-smoothstep(.001,.015+pixel,e))*saturate(.018/pixel)*_Block;
                col+=bevel*(.07+.075*shade)*float3(1,.86,.65);
                if(_Kind==5) col=Sea(p,tint);
                if(_Kind==6) col=tint*float3(1.85,1.54,1.16);
                if(_Kind==8){
                    col=tint*(lit+.11)*(1+grit*.48);
                    if(tint.r>.99&&tint.g<.54&&tint.b<.19)
                        col=tint*(2.9+.26*sin(p.x*7.1+p.z+_KiteClock*7.2)+.07*cos(_KiteClock*18.4));
                }
                if(_Kind==7){
                    float gloss=saturate((tint.r+tint.g+tint.b-.53)*.6);
                    col=tint*(lit*.84+.39)+gloss*spec*float3(.42,.31,.23);
                    col+=pow(1-saturate(dot(view,n)),4)*.105*float3(.94,.86,.74);
                    return float4(col+_Contact*float3(1.34,.63,.27),1);
                }
                [unroll] for(int k=0;k<6;k++){
                    float3 d=_KiteLamp[k].xyz-p;
                    float dd=dot(d,d);
                    float falloff=pow(saturate(1-dd*.066),2)/(1+.6*dd);
                    col+=float3(1,.49,.135)*(.27+tint)*falloff*(.45+.85*saturate(dot(n,d)*rsqrt(.001+dd)));
                }
                // Local contact shadows only. No player outline.
                float h=abs(p.y-_KiteFeet.y);
                float r=length(p.xz-_KiteFeet.xz);
                float foot=saturate(1-h*2.9)*saturate(n.y)*_KiteFeet.w;
                col*=1-.37*foot*(1-smoothstep(.12,.65,r));
                [unroll] for(int j=0;j<3;j++){
                    float3 delta=p-_KiteRival[j].xyz;
                    col*=1-.47*_KiteRival[j].w*(1-smoothstep(.04,.68,dot(delta,delta)));
                }
                float height=_KiteFeet.y-p.y;
                float haze=smoothstep(1.0,13.0,height)*.62;
                col=lerp(col,float3(.21,.39,.47),saturate(haze)*_KiteFeet.w);
                return float4(face<0?col*.63:col,1);
            }
            ENDCG
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "Section.cginc"
            struct v2f { V2F_SHADOW_CASTER; float3 site:TEXCOORD1; };
            v2f vert(appdata_base v){
                UNITY_SETUP_INSTANCE_ID(v);
                v2f o;
                o.site=mul(unity_ObjectToWorld,v.vertex).xyz;
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }
            float4 frag(v2f i):SV_Target {
                ArchitecturalSection(i.site);
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }
}
