Shader "LostPassenger/ComicToon"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (1,1,1,1)
        _MainTex ("Main Texture", 2D) = "white" {}
        _ShadowTint ("Shadow Tint", Color) = (0.28, 0.28, 0.44, 1)
        _RimColor ("Rim Color", Color) = (1, 0.94, 0.72, 1)
        _RimPower ("Rim Power", Range(0.5, 8)) = 2.8
        _RimIntensity ("Rim Intensity", Range(0, 1.5)) = 0.42
        _SpecStrength ("Specular Strength", Range(0, 1)) = 0.26
        _EmissionColor ("Emission Color", Color) = (0,0,0,0)
        _OutlineColor ("Outline Color", Color) = (0.09, 0.11, 0.17, 1)
        _OutlineWidth ("Outline Width", Range(0, 0.08)) = 0.022
        _UseOutline ("Use Outline (1=on)", Float) = 1
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        LOD 200

        Pass
        {
            Name "ToonForward"
            Tags { "LightMode"="UniversalForward" }
            Cull Back
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float4 _MainTex_ST;
                half4 _ShadowTint;
                half4 _RimColor;
                half _RimPower;
                half _RimIntensity;
                half _SpecStrength;
                half4 _EmissionColor;
                half4 _OutlineColor;
                half _OutlineWidth;
                half _UseOutline;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float fogCoord : TEXCOORD2;
                float2 uv : TEXCOORD3;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs posInputs = GetVertexPositionInputs(v.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(v.normalOS);
                o.positionCS = posInputs.positionCS;
                o.positionWS = posInputs.positionWS;
                o.normalWS = normInputs.normalWS;
                o.fogCoord = ComputeFogFactor(posInputs.positionCS.z);
                o.uv = TRANSFORM_TEX(v.uv, _MainTex);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 N = normalize(i.normalWS);
                float3 V = normalize(GetWorldSpaceViewDir(i.positionWS));
                half3 albedo = _BaseColor.rgb * SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv).rgb;

                // Main directional light with crisp cel-shaded 3-band ramp + soft transition
                float4 shadowCoord = TransformWorldToShadowCoord(i.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                float NdotL = dot(N, mainLight.direction) * mainLight.shadowAttenuation;
                half band = smoothstep(-0.08, 0.04, NdotL) * 0.42 + smoothstep(0.38, 0.48, NdotL) * 0.24 + 0.38;

                // Hemisphere sky/ground bounce for much richer indoor & night depth
                half hemi = N.y * 0.5 + 0.5;
                half3 ambientBounce = lerp(_ShadowTint.rgb * 0.55, mainLight.color * 0.28 + half3(0.18, 0.22, 0.30), hemi);
                half3 litColor = albedo * (lerp(_ShadowTint.rgb, mainLight.color, band) + ambientBounce * 0.38);

                // Additional point/spot lights (guard flashlights, terminal lamps, neon signs!)
                #ifdef _ADDITIONAL_LIGHTS
                uint lightCount = GetAdditionalLightsCount();
                for (uint li = 0u; li < lightCount; ++li)
                {
                    Light addL = GetAdditionalLight(li, i.positionWS);
                    float aNdotL = saturate(dot(N, addL.direction));
                    float aBand = smoothstep(0.05, 0.32, aNdotL) * 0.72 + aNdotL * 0.28;
                    litColor += albedo * addL.color * (addL.distanceAttenuation * addL.shadowAttenuation * aBand * 0.92);
                }
                #endif

                // Crisp stylized specular glint
                float3 H = normalize(mainLight.direction + V);
                float spec = smoothstep(0.86, 0.94, dot(N, H) * mainLight.shadowAttenuation);
                litColor += mainLight.color * spec * _SpecStrength;

                // Clean Fresnel rim pop
                float fresnel = pow(1.0 - saturate(dot(N, V)), _RimPower);
                float rimMask = smoothstep(0.42, 0.58, fresnel);
                litColor += _RimColor.rgb * rimMask * _RimIntensity;

                // Emission & fog
                litColor += _EmissionColor.rgb;
                litColor = MixFog(litColor, i.fogCoord);
                return half4(litColor, 1.0);
            }
            ENDHLSL
        }

        // Distance-attenuated crisp inked comic outline pass!
        Pass
        {
            Name "ComicOutline"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vertOutline
            #pragma fragment fragOutline
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                float4 _MainTex_ST;
                half4 _ShadowTint;
                half4 _RimColor;
                half _RimPower;
                half _RimIntensity;
                half _SpecStrength;
                half4 _EmissionColor;
                half4 _OutlineColor;
                half _OutlineWidth;
                half _UseOutline;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float fogCoord : TEXCOORD0;
            };

            Varyings vertOutline(Attributes v)
            {
                Varyings o;
                float3 worldPos = TransformObjectToWorld(v.positionOS.xyz);
                float dist = distance(_WorldSpaceCameraPos, worldPos);
                // Fade outline cleanly past 28m so distant halls never turn muddy black
                float distFade = saturate(1.0 - (dist - 16.0) / 28.0);
                float width = _OutlineWidth * _UseOutline * max(0.28, distFade);
                float3 pos = v.positionOS.xyz + normalize(v.normalOS) * width;
                VertexPositionInputs posInputs = GetVertexPositionInputs(pos);
                o.positionCS = posInputs.positionCS;
                o.fogCoord = ComputeFogFactor(posInputs.positionCS.z);
                return o;
            }

            half4 fragOutline(Varyings i) : SV_Target
            {
                clip(_UseOutline - 0.5);
                half3 col = MixFog(_OutlineColor.rgb, i.fogCoord);
                return half4(col, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; };

            Varyings vertShadow(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                return o;
            }

            half4 fragShadow(Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }
    }
    FallBack "Universal Render Pipeline/Lit"
}
