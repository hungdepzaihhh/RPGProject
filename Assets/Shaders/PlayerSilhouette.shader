Shader "Custom/PlayerSilhouette"
{
    Properties
    {
        _Color ("Silhouette Color", Color) = (0.35, 0.95, 1.0, 0.80)
        _RimPower ("Rim Power", Range(0.5, 4.0)) = 1.2
    }
    SubShader
    {
        Tags { "Queue"="Overlay" "RenderType"="Transparent" "IgnoreProjector"="True" }
        LOD 100

        Pass
        {
            ZTest Greater
            ZWrite Off
            Cull Back
            Blend SrcAlpha OneMinusSrcAlpha

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldNormal : TEXCOORD0;
                float3 viewDir : TEXCOORD1;
            };

            fixed4 _Color;
            half _RimPower;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                float3 worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.viewDir = normalize(_WorldSpaceCameraPos - worldPos);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float ndotv = saturate(dot(normalize(i.worldNormal), normalize(i.viewDir)));
                float rim = pow(1.0 - ndotv, _RimPower);
                fixed4 col = _Color;
                col.rgb = lerp(_Color.rgb * 0.78, _Color.rgb * 1.45, rim);
                col.a = _Color.a * lerp(0.68, 1.0, rim);
                return col;
            }
            ENDCG
        }
    }
    FallBack Off
}
