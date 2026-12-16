// Used by GrassRestorer to make a greener copy of a ground texture. Keeps the alpha (smoothness).
Shader "Hidden/GroundTint"
{
    Properties
    {
        _MainTex ("Texture", 2D) = "white" {}
        _Tint ("Tint", Vector) = (1, 1, 1, 1)
        _Saturation ("Saturation", Float) = 1
    }

    SubShader
    {
        Cull Off ZWrite Off ZTest Always

        Pass
        {
            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _Tint;
            float _Saturation;

            fixed4 frag(v2f_img i) : SV_Target
            {
                fixed4 c = tex2D(_MainTex, i.uv);
                float lum = dot(c.rgb, float3(0.299, 0.587, 0.114));
                c.rgb = saturate(lerp(lum.xxx, c.rgb, _Saturation) * _Tint.rgb);
                return c;
            }
            ENDCG
        }
    }
    Fallback Off
}
