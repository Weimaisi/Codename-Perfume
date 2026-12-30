Shader "Hidden/Perfume/UIBlur"
{
    Properties
    {
        _MainTex ("Source", 2D) = "white" {}
        _Offset ("Offset", Float) = 0.5
    }

    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float _Offset;

            half4 frag(v2f_img input) : SV_Target
            {
                float2 d = _MainTex_TexelSize.xy * _Offset;
                half3 sum = tex2D(_MainTex, input.uv + d).rgb
                          + tex2D(_MainTex, input.uv - d).rgb
                          + tex2D(_MainTex, input.uv + float2(d.x, -d.y)).rgb
                          + tex2D(_MainTex, input.uv + float2(-d.x, d.y)).rgb;
                return half4(sum * 0.25h, 1);
            }
            ENDHLSL
        }
    }
}
