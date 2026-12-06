Shader "Haunter/EchoSurface"
{
    Properties
    {
        _AlwaysVisible ("Persistent held outline", Float) = 0
        _Floor ("Floor ripple rings", Float) = 0
        [HideInInspector] _HaunterCreature ("Creature surface", Float) = 0
        [HideInInspector] _UltraCreature ("Close-range creature echo", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        Pass
        {
            ZWrite On
            Cull Back
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            struct appdata { float4 vertex : POSITION; float3 normal : NORMAL; };
            struct v2f { float4 pos : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; };
            float _AlwaysVisible, _Floor, _EchoTime, _HaunterRedVision, _HaunterCreature, _UltraCreature;
            int _EchoCount;
            float4 _EchoOrigins[32];
            float4 _EchoSettings[32];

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
                float reveal = 0, ring = 0;
                [loop] for (int n = 0; n < _EchoCount; n++)
                {
                    float d = distance(i.world, _EchoOrigins[n].xyz);
                    float age = _EchoTime - _EchoOrigins[n].w;
                    float radius = _EchoSettings[n].x;
                    float speed = _EchoSettings[n].y;
                    float behind = age - d / speed;
                    float endFade = 1 - smoothstep(radius * .78, radius, d);
                    float fade = exp(-max(0, behind) * 3 / _EchoSettings[n].w);
                    float sourceDistance = distance(_WorldSpaceCameraPos, _EchoOrigins[n].xyz);
                    float sourceGain = lerp(1, .55, smoothstep(3, 22, sourceDistance));
                    float strength = _EchoSettings[n].z * sourceGain;
                    float wave = smoothstep(-.025, .018, behind) * fade * endFade * strength;
                    reveal = max(reveal, wave);
                    float front = (d - age * speed) / .14;
                    ring = max(ring, exp(-front * front) * endFade * strength);
                }
                float3 toCamera = _WorldSpaceCameraPos - i.world;
                float surfaceDistance = length(toCamera);
                float surfaceGain = lerp(1, .45, smoothstep(3, 20, surfaceDistance));
                reveal *= surfaceGain;
                ring *= surfaceGain;
                float2 gridUV = i.world.xz / 1.5;
                float2 lines = abs(frac(gridUV - .5) - .5) / max(fwidth(gridUV), .0001);
                float grid = 1 - saturate(min(lines.x, lines.y));

                if (_HaunterRedVision > .5)
                {
                    float3 normal = normalize(i.normal);
                    float facing = saturate(dot(normal, float3(-.36, .84, -.41)));
                    float rim = 1 - abs(dot(normal, toCamera / max(surfaceDistance, .001)));
                    rim *= rim;
                    float fog = lerp(1, .32, smoothstep(6, 38, surfaceDistance));
                    float surface = (.10 + .17 * facing + .075 * rim) * fog;
                    surface *= lerp(1, .58, _Floor);
                    surface = lerp(surface, surface * 1.24 + (.052 + .07 * rim) * fog, _HaunterCreature);
                    surface = max(surface, _AlwaysVisible * .38);
                    float glow = reveal * (.13 + .22 * rim + .045 * _Floor * grid)
                        + ring * (.55 + .17 * _Floor);
                    return float4(saturate(surface * float3(.96, .052, .074) + glow * float3(1, .21, .105)), 1);
                }

                // Blind vision stores masks for the depth-normal outline pass.
                reveal *= 1 - _UltraCreature * smoothstep(4, 8, surfaceDistance);
                float floorLines = _Floor * (ring * .48 + grid * reveal * .10);
                return float4(max(reveal, _AlwaysVisible), floorLines, _AlwaysVisible, 1);
            }
            ENDCG
        }
        UsePass "Legacy Shaders/VertexLit/SHADOWCASTER"
    }
    Fallback Off
}
