// Voxel Glow in code: the same shader as VoxelGlowGraph.shadergraph, for reading and diffing.
// Same property names, so a material can switch between the two.
//
// The look is three layers added together:
//   1. Inner glow  - bright in the middle of the shape, fading to the rim colour,
//                    pushed "into" the shape along the view direction so it reads
//                    as light inside a see-through body.
//   2. Voxel edges - a thin bright outline on every cube face.
//   3. Shimmer     - every cube pulses on its own timing, with the odd sparkle.
//
// Per-voxel data comes from the mesh (see VoxelMesher.cs):
//   uv0    face UV, 0..1 across each cube face (used for the edge outline)
//   uv1    two random numbers per voxel (pulse phase and speed)
//   uv2    the voxel's centre in object space (glow snapping and assembling)
//   color  tint; alpha below 1 washes the tint out towards white (tusks, etc.)
Shader "Voxel Glow/Voxel Glow HLSL"
{
    Properties
    {
        [Header(Colours)]
        [HDR] _CenterColor ("Centre Colour", Color) = (1, 0.84, 0, 1)
        [HDR] _RimColor ("Rim Colour", Color) = (1, 0.43, 0, 1)
        [HDR] _LineColor ("Voxel Edge Colour", Color) = (1, 1, 1, 1)
        _BaseStrength ("Base Strength", Range(0, 2)) = 0.35

        [Header(Inner Glow)]
        _GlowOrigin ("Glow Origin (object space)", Vector) = (0, 0, 0, 0)
        _GlowSpread ("Glow Spread", Float) = 3.5
        _GlowStrength ("Glow Strength", Float) = 0.25
        _Refraction ("Refraction", Range(0, 2)) = 0.6
        _VoxelSnap ("Snap Glow To Voxels", Range(0, 1)) = 0.5

        [Header(Voxel Edges)]
        _EdgeSharpness ("Edge Sharpness", Range(1, 40)) = 10
        _EdgeCut ("Edge Cut", Range(0, 1)) = 0.2
        _EdgePulse ("Edge Pulse (min, max)", Vector) = (0.2, 1, 0, 0)
        _EdgePulseSpeed ("Edge Pulse Speed", Float) = 4

        [Header(Shimmer)]
        _Shimmer ("Shimmer (min, max)", Vector) = (0.2, 1, 0, 0)
        _ShimmerSpeed ("Shimmer Speed", Float) = 12
        _ShimmerJitter ("Shimmer Speed Jitter", Range(0, 1)) = 0.3
        _SparkleRate ("Sparkle Rate", Range(0, 1)) = 0.04
        _SparkleStrength ("Sparkle Strength", Float) = 2

        [Header(Assemble)]
        _Assemble ("Assemble", Range(0, 1)) = 1
        _AssembleSpread ("Assemble Spread", Range(0, 0.95)) = 0.6
        _AssembleRise ("Assemble Rise", Float) = 0.6
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _CenterColor;
            half4 _RimColor;
            half4 _LineColor;
            half _BaseStrength;
            float4 _GlowOrigin;
            float _GlowSpread;
            float _GlowStrength;
            float _Refraction;
            float _VoxelSnap;
            float _EdgeSharpness;
            float _EdgeCut;
            float4 _EdgePulse;
            float _EdgePulseSpeed;
            float4 _Shimmer;
            float _ShimmerSpeed;
            float _ShimmerJitter;
            float _SparkleRate;
            float _SparkleStrength;
            float _Assemble;
            float _AssembleSpread;
            float _AssembleRise;
        CBUFFER_END

        // Set by DemoCapture.cs so recorded frames use an exact time instead of _Time.
        float _VoxelGlowTime;
        float _VoxelGlowTimeSet;

        float VoxelTime()
        {
            return _VoxelGlowTimeSet > 0.5 ? _VoxelGlowTime : _Time.y;
        }

        // Sine wave remapped from -1..1 into a (min, max) range.
        float Pulse(float time, float speed, float phase, float2 range)
        {
            return lerp(range.x, range.y, sin(time * speed + phase) * 0.5 + 0.5);
        }

        // Same formula as Shader Graph's Random Range node.
        float Random(float2 seed)
        {
            return frac(sin(dot(seed, float2(12.9898, 78.233))) * 43758.5453);
        }

        // Shrinks each voxel towards its own centre while _Assemble < 1, and lifts it
        // slightly, so the creature builds itself out of cubes in a random order.
        float3 AssemblePosition(float3 positionOS, float3 centerOS, float random)
        {
            float start = random * _AssembleSpread;
            float grow = smoothstep(start, start + 1.0 - _AssembleSpread, _Assemble);
            float3 p = centerOS + (positionOS - centerOS) * grow;
            p.y += (1.0 - grow) * _AssembleRise;
            return p;
        }
        ENDHLSL

        Pass
        {
            Name "VoxelGlow"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 faceUV     : TEXCOORD0;
                float2 random     : TEXCOORD1;
                float3 centerOS   : TEXCOORD2;
                half4 color       : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 faceUV     : TEXCOORD0;
                float2 random     : TEXCOORD1;
                float3 positionOS : TEXCOORD2;
                float3 centerOS   : TEXCOORD3;
                half4 color       : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);

                float3 positionOS = AssemblePosition(input.positionOS.xyz, input.centerOS, input.random.x);
                output.positionCS = TransformObjectToHClip(positionOS);
                output.faceUV = input.faceUV;
                output.random = input.random;
                output.positionOS = input.positionOS.xyz;
                output.centerOS = input.centerOS;
                output.color = input.color;
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                float time = VoxelTime();
                float phase = input.random.x * TWO_PI;

                // 1. Inner glow. Distance from a point inside the creature, measured from a
                // point pushed away from the camera (fake refraction) and optionally snapped
                // towards the voxel centre so the gradient steps in cubes.
                float3 cameraOS = TransformWorldToObject(GetCameraPositionWS());
                float3 viewOS = normalize(cameraOS - input.positionOS);
                float3 samplePos = lerp(input.positionOS, input.centerOS, _VoxelSnap);
                samplePos -= viewOS * _Refraction;
                float glow = saturate((_GlowSpread - distance(samplePos, _GlowOrigin.xyz)) * _GlowStrength);
                glow *= glow;

                float shimmerSpeed = _ShimmerSpeed * (1.0 + (input.random.y - 0.5) * 2.0 * _ShimmerJitter);
                float shimmer = Pulse(time, shimmerSpeed, phase, _Shimmer.xy);
                half3 inner = (_CenterColor.rgb * glow + _RimColor.rgb) * shimmer;

                // 2. Voxel edges. |uv - 0.5| * 2 is 1 at a face's border and 0 in its middle;
                // raising it to a power and cutting a little off leaves a thin outline.
                float2 border = abs(input.faceUV - 0.5) * 2.0;
                float2 lines = saturate(pow(border, _EdgeSharpness) - _EdgeCut);
                float edge = (lines.x + lines.y) * 0.5;
                edge *= Pulse(time, _EdgePulseSpeed, phase, _EdgePulse.xy);
                half3 outline = _LineColor.rgb * edge;

                // 3. Sparkle. Every 1/8 s each voxel rolls a dice; a few flash brightly.
                float roll = Random(float2(input.random.y, floor(time * 8.0 + input.random.x)));
                float sparkle = saturate((roll - (1.0 - _SparkleRate)) / max(_SparkleRate, 1e-4));
                half3 flash = _LineColor.rgb * sparkle * _SparkleStrength;

                half3 color = _RimColor.rgb * _BaseStrength + inner + outline + flash;

                // Vertex colour tints the voxel (eyes are nearly black); alpha below 1 washes
                // the colour out to a hot white for parts like tusks.
                color *= input.color.rgb;
                half brightness = max(color.r, max(color.g, color.b));
                color = lerp(brightness.xxx, color, input.color.a);

                return half4(color, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing

            struct DepthAttributes
            {
                float4 positionOS : POSITION;
                float2 random     : TEXCOORD1;
                float3 centerOS   : TEXCOORD2;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            float4 DepthVert(DepthAttributes input) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(input);
                float3 positionOS = AssemblePosition(input.positionOS.xyz, input.centerOS, input.random.x);
                return TransformObjectToHClip(positionOS);
            }

            half DepthFrag() : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }

    FallBack Off
}
