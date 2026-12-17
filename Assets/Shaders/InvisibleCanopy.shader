Shader "Custom/InvisibleCanopy"
{
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            ColorMask 0
            ZWrite Off
            Cull Off
        }
    }
}
