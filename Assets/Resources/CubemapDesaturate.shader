// Same as Unity's Skybox/Cubemap, plus a Saturation control (grey -> full colour)
// and an optional sun disc with a soft glow that SkyRestorer fades in.
Shader "Custom/Skybox/Cubemap Desaturate"
{
    Properties
    {
        _Tint ("Tint Color", Color) = (.5, .5, .5, .5)
        [Gamma] _Exposure ("Exposure", Range(0, 8)) = 1.0
        _Saturation ("Saturation", Range(0, 2)) = 1.0
        _Rotation ("Rotation", Range(0, 360)) = 0
        [NoScaleOffset] _Tex ("Cubemap (HDR)", Cube) = "grey" {}

        _SunDirection ("Sun Direction (towards the sun)", Vector) = (0, 1, 0, 0)
        _SunColor ("Sun Color", Color) = (1, 0.96, 0.8, 1)
        _SunSize ("Sun Size (degrees)", Range(0.5, 12)) = 3
        _SunGlow ("Sun Glow", Range(0, 2)) = 0.8
        _SunAmount ("Sun Visibility", Range(0, 1)) = 0
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 2.0
            #include "UnityCG.cginc"

            samplerCUBE _Tex;
            half4 _Tex_HDR;
            half4 _Tint;
            half _Exposure;
            half _Saturation;
            float _Rotation;

            float4 _SunDirection;
            float4 _SunColor;
            float _SunSize;
            float _SunGlow;
            float _SunAmount;

            float3 RotateAroundYInDegrees(float3 vertex, float degrees)
            {
                float alpha = degrees * UNITY_PI / 180.0;
                float sina, cosa;
                sincos(alpha, sina, cosa);
                float2x2 m = float2x2(cosa, -sina, sina, cosa);
                return float3(mul(m, vertex.xz), vertex.y).xzy;
            }

            struct appdata_t
            {
                float4 vertex : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 vertex : SV_POSITION;
                float3 texcoord : TEXCOORD0;
                float3 dir : TEXCOORD1;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            v2f vert(appdata_t v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_OUTPUT(v2f, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 rotated = RotateAroundYInDegrees(v.vertex.xyz, _Rotation);
                o.vertex = UnityObjectToClipPos(rotated);
                o.texcoord = v.vertex.xyz;
                o.dir = rotated; // the direction this pixel looks in the world
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                half4 tex = texCUBE(_Tex, i.texcoord);
                half3 c = DecodeHDR(tex, _Tex_HDR);
                half lum = dot(c, half3(0.299, 0.587, 0.114));
                c = max(lerp(lum.xxx, c, _Saturation), 0);
                c = c * _Tint.rgb * unity_ColorSpaceDouble.rgb;
                c *= _Exposure;

                if (_SunAmount > 0.001)
                {
                    float3 dir = normalize(i.dir);
                    float3 sunDir = normalize(_SunDirection.xyz);
                    float ang = acos(clamp(dot(dir, sunDir), -1.0, 1.0));
                    float r = radians(_SunSize * 0.5);
                    float disc = 1.0 - smoothstep(r * 0.85, r, ang);
                    float glow = exp(-pow(ang / (r * 6.0), 2.0));
                    c += _SunColor.rgb * _SunAmount * (disc * 4.0 + glow * _SunGlow);
                }

                return half4(c, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
