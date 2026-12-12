// Снежинка / позёмка (HDRP, прозрачная, без освещения — частицы атмосферы «Горы 01», MountainAtmosphere).
// Яркость — в экранных единицах (буфер HDRP уже с экспозицией): 1 ≈ белый снег под солнцем при EV 9.
// Рядом с камерой хлопья гаснут (_NearFade), чтобы не мешали наводить руку; цвет и прозрачность — из частицы.
Shader "Fortress/SnowFlake"
{
    Properties
    {
        _MainTex ("Flake", 2D) = "white" {}
        _Brightness ("Brightness (screen)", Float) = 0.95
        _Tint ("Tint", Color) = (0.93, 0.96, 1, 1)
        _NearFade ("Near fade start/end (m)", Vector) = (0.5, 1.4, 0, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Name "ForwardOnly"
            Tags { "LightMode" = "ForwardOnly" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 4.5
            #pragma only_renderers d3d11 playstation xboxone xboxseries vulkan metal switch switch2
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float _Brightness;
                float4 _Tint;
                float4 _NearFade;
            CBUFFER_END

            struct A { float3 pos : POSITION; float4 col : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 pos : SV_POSITION; float4 col : COLOR; float2 uv : TEXCOORD0; };

            V Vert(A a)
            {
                V o;
                UNITY_SETUP_INSTANCE_ID(a);
                float3 rws = TransformObjectToWorld(a.pos);          // относительно камеры (HDRP)
                o.pos = TransformWorldToHClip(rws);
                o.col = a.col;
                o.col.a *= saturate((length(rws) - _NearFade.x) / max(_NearFade.y - _NearFade.x, 1e-3));
                o.uv = a.uv * _MainTex_ST.xy + _MainTex_ST.zw;
                return o;
            }

            float4 Frag(V i) : SV_Target
            {
                float4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                float a = t.a * i.col.a;
                clip(a - 0.004);
                return float4(_Tint.rgb * i.col.rgb * t.rgb * _Brightness, a);
            }
            ENDHLSL
        }
    }
}
