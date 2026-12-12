// Иней по краям кадра (HDRP, полноэкранный Custom Pass после пост-обработки) — слой 9 MountainAtmosphere.
// Текстуры инея и нормалей — из ассета автора «Frost Effect» (Assets/Frost/Ice*.tga); формула смешивания повторяет его
// ImageBlendEffect (порог по альфе текстуры, «двойной overlay», искажение по нормалям), но собрана для HDRP.
// Центр кадра (робот и рука) всегда чистый: маска-эллипс поверх альфы текстуры.
Shader "Fortress/FrostScreen"
{
    Properties
    {
        _BlendTex ("Frost (RGBA)", 2D) = "white" {}
        _BumpMap ("Frost normals", 2D) = "bump" {}
    }
    HLSLINCLUDE
    #pragma vertex Vert
    #pragma target 4.5
    #pragma only_renderers d3d11 playstation xboxone xboxseries vulkan metal switch switch2
    #include "Packages/com.unity.render-pipelines.high-definition/Runtime/RenderPipeline/RenderPass/CustomPass/CustomPassCommon.hlsl"

    TEXTURE2D(_BlendTex); SAMPLER(sampler_BlendTex);
    TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
    float _FrostAmount;      // 0–1: сколько инея (от высоты и ветра)
    float _EdgeSharpness;    // ≥ 1
    float _SeeThrough;       // 0 — иней кроет, 1 — «overlay» поверх картинки
    float _Distortion;       // искажение сквозь иней (0 — без чтения цвета со сдвигом)
    float4 _ClearCenter;     // xy — полуоси чистого эллипса (доли экрана), z — ширина перехода

    float4 FullScreenPass(Varyings varyings) : SV_Target
    {
        UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(varyings);
        float2 uv = varyings.positionCS.xy * _ScreenSize.zw;
        float4 f = SAMPLE_TEXTURE2D_LOD(_BlendTex, sampler_BlendTex, uv, 0);
        float a = f.a + (_FrostAmount * 2 - 1);
        a = saturate(a * _EdgeSharpness - (_EdgeSharpness - 1) * 0.5);
        // чистый центр: эллипс по пропорциям экрана
        float2 d = (uv - 0.5) / max(_ClearCenter.xy, 1e-3);
        a *= smoothstep(1.0, 1.0 + _ClearCenter.z, length(d));
        float2 bump = UnpackNormal(SAMPLE_TEXTURE2D_LOD(_BumpMap, sampler_BumpMap, uv, 0)).rg;
        float3 main = CustomPassSampleCameraColor(uv + bump * a * _Distortion, 0).rgb;
        float3 over = main * (f.rgb + 0.5) * (f.rgb + 0.5);
        float3 frost = lerp(f.rgb, over, _SeeThrough);
        return float4(lerp(main, frost, a), 1);
    }
    ENDHLSL

    SubShader
    {
        Tags { "RenderPipeline" = "HDRenderPipeline" }
        Pass
        {
            Name "Frost"
            ZWrite Off ZTest Always Blend Off Cull Off
            HLSLPROGRAM
            #pragma fragment FullScreenPass
            ENDHLSL
        }
    }
    Fallback Off
}
