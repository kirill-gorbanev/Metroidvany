// Клуб облака ниже вершины (HDRP, прозрачный, без освещения — слой 8 MountainAtmosphere).
// Свет «нарисован»: верх клуба — солнечный тёплый, низ — синяя тень; яркость в экранных единицах (буфер уже с экспозицией).
// Мягкий край у склона (по глубине сцены) и у камеры: внутри облака — дымка, а не стена.
Shader "Fortress/CloudPuff"
{
    Properties
    {
        _MainTex ("Puff", 2D) = "white" {}
        _Lit ("Lit top (screen)", Color) = (0.98, 0.95, 0.90, 1)
        _Shade ("Shade bottom (screen)", Color) = (0.50, 0.58, 0.72, 1)
        _NearFade ("Near fade start/end (m)", Vector) = (2, 10, 0, 0)
        _SoftDepth ("Soft edge at scene (m)", Float) = 4
        _FadeHeights ("Fade by camera height: start, end (m; end <= start — off)", Vector) = (0, 0, 0, 0)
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

            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.high-definition/Runtime/ShaderLibrary/ShaderVariables.hlsl"

            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                float4 _Lit, _Shade;
                float4 _NearFade;
                float _SoftDepth;
                float4 _FadeHeights;
            CBUFFER_END

            struct A { float3 pos : POSITION; float4 col : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 pos : SV_POSITION; float4 col : COLOR; float2 uv : TEXCOORD0; float eye : TEXCOORD1; };

            V Vert(A a)
            {
                V o;
                float3 rws = TransformObjectToWorld(a.pos);              // относительно камеры (HDRP)
                o.pos = TransformWorldToHClip(rws);
                o.col = a.col;
                float d = length(rws);
                o.col.a *= saturate((d - _NearFade.x) / max(_NearFade.y - _NearFade.x, 1e-3));
                o.uv = a.uv * _MainTex_ST.xy + _MainTex_ST.zw;
                o.eye = -TransformWorldToView(rws).z;
                return o;
            }

            float4 Frag(V i) : SV_Target
            {
                float4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                float a = t.a * i.col.a;
                if (_FadeHeights.y > _FadeHeights.x) a *= 1 - smoothstep(_FadeHeights.x, _FadeHeights.y, _WorldSpaceCameraPos.y);
                // мягкий край там, где клуб входит в склон
                float scene = LinearEyeDepth(LoadCameraDepth(uint2(i.pos.xy)), _ZBufferParams);
                a *= saturate((scene - i.eye) / max(_SoftDepth, 1e-3));
                clip(a - 0.003);
                // светотень запечена в текстуре (g): шапки к солнцу светлые, складки и низ в синей тени
                float lit = t.g;
                float3 c = lerp(_Shade.rgb, _Lit.rgb, lit) * i.col.rgb;
                return float4(c, a);
            }
            ENDHLSL
        }
    }
}
