Shader "Haunter/TactileSurfacePatch"
{
    Properties
    {
        _PatchCenter ("World contact and radius", Vector) = (0, 0, 0, 1)
        _PatchStrength ("Contact visibility", Float) = 0
        [HideInInspector] _PatchBlend ("Destination blend", Float) = 0
        [HideInInspector] _PatchDepthWrite ("Depth write", Float) = 1
        [HideInInspector] _PatchDepthOffset ("Depth offset", Float) = 0
    }
    SubShader
    {
        // Draw only the touched patch. The transparent tag excludes the rest of the
        // mesh from the depth-normal pass, where it could outline through floor echoes.
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Blend One [_PatchBlend]
            ZWrite [_PatchDepthWrite]
            Offset [_PatchDepthOffset], [_PatchDepthOffset]
            Cull Back
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; };
            float4 _PatchCenter;
            float _PatchStrength;

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.world = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.normal = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float radial = distance(i.world, _PatchCenter.xyz) / _PatchCenter.w;
                clip(1 - radial);
                float softness = 1 - smoothstep(.55, 1, radial);
                float rim = smoothstep(.46, .74, radial) * (1 - smoothstep(.76, 1, radial));
                float3 planes = abs(normalize(i.normal));
                float3 gridLines = 1 - smoothstep(.028, .099, abs(frac(i.world * 7) - .5));
                float hatch = dot(planes, float3(max(gridLines.y, gridLines.z), max(gridLines.x, gridLines.z),
                    max(gridLines.x, gridLines.y))) / max(.001, planes.x + planes.y + planes.z);
                float touch = _PatchStrength * (softness * (.085 + hatch * .25) + rim * .32);
                // The echo composite already presents the green channel as directly visible ink.
                return float4(0, touch, 0, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
