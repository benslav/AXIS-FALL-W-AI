// A deadly force field: a see-through sheet of glowing hexagons with slow waves running up it.
// Faint from a distance, so you can still see the stars, and bright as you get close.
// UVs count hexagons.
Shader "GravityPortals/ForceField"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (2.2, 0.28, 0.16, 1)
        _Base ("Sheet strength", Range(0, 1)) = 0.003
        _Line ("Line strength", Range(0, 1)) = 0.05
        _NearDistance ("Brightens within (m)", Float) = 16
    }

    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "IgnoreProjector" = "True" }

        Pass
        {
            Name "ForceField"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite Off
            Blend One One

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Color;
                float _Base;
                float _Line;
                float _NearDistance;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float2 uv : TEXCOORD1;
            };

            Varyings vert (Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = v.uv;
                return o;
            }

            // Distance to the nearest hexagon edge (0 on it, 0.5 at a cell's middle), in cells.
            float HexEdge (float2 p)
            {
                const float2 s = float2(1.0, 1.7320508);
                float2 a = p - s * floor(p / s) - s * 0.5;
                float2 q = p - s * 0.5;
                float2 b = q - s * floor(q / s) - s * 0.5;
                float2 h = abs(dot(a, a) < dot(b, b) ? a : b);
                return 0.5 - max(dot(h, s * 0.5), h.x);
            }

            half4 frag (Varyings i) : SV_Target
            {
                float2 p = i.uv;
                float pixel = max(length(ddx(p)), length(ddy(p)));

                // Lines stay at least a pixel wide, and fade instead of flickering when far off.
                float width = 0.025;
                float shown = max(width, pixel);
                float edge = (1.0 - smoothstep(shown * 0.5, shown * 1.5, HexEdge(p))) * (width / shown);
                float glow = 1.0 - smoothstep(0.0, 0.3, HexEdge(p));
                float detail = 1.0 - smoothstep(0.15, 0.5, pixel);

                float wave = 0.5 + 0.5 * sin(i.uv.y * 0.9 - _Time.y * 1.3 + sin(i.uv.x * 0.28 + _Time.y * 0.4) * 1.5);
                wave *= wave;

                float close = saturate(1.0 - distance(i.positionWS, _WorldSpaceCameraPos) / _NearDistance);
                close *= close;

                float strength = _Base * (0.6 + 0.9 * wave + 20.0 * close)
                    + detail * _Line * (edge * (0.5 + wave + 12.0 * close) + glow * (0.03 + 0.06 * wave + 2.0 * close));
                return half4(_Color.rgb * strength, 0);
            }
            ENDHLSL
        }
    }
}
