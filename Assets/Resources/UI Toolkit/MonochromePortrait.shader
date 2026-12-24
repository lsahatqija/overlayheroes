Shader "Hidden/OverlayHeroes/MonochromePortrait"
{
    Properties
    {
        _MainTex ("Portrait", 2D) = "white" {}
    }

    SubShader
    {
        Pass
        {
            Cull Off ZWrite Off ZTest Always

            CGPROGRAM
            #pragma vertex vert_img
            #pragma fragment frag
            #include "UnityCG.cginc"

            sampler2D _MainTex;
            float4 _PortraitUV;

            fixed4 frag(v2f_img input) : SV_Target
            {
                fixed4 portrait = tex2D(_MainTex, lerp(_PortraitUV.xy, _PortraitUV.zw, input.uv));
                fixed luminance = dot(portrait.rgb, fixed3(0.2126, 0.7152, 0.0722));
                return fixed4(luminance, luminance, luminance, portrait.a);
            }
            ENDCG
        }
    }
}
