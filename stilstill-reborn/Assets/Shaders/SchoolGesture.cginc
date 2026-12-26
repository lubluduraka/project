// Unset masks are zero. Negative Y selects only the suspended side of the swing pivot.
float4 _IslandPivot, _IslandMask;
void ApplySchoolGesture(inout float4 vertex, inout float3 normal)
{
    UNITY_BRANCH if (_IslandMask.x > 0) {
        float3 delta = mul(unity_ObjectToWorld, vertex).xyz - _IslandPivot.xyz;
        if (all(abs(delta) < abs(_IslandMask.xyz)) && (_IslandMask.y > 0 || delta.y < 0)) {
            float sn, cs;
            sincos(_IslandPivot.w, sn, cs);
            float2x2 turn = float2x2(cs, -sn, sn, cs);
            delta.yz = mul(turn,delta.yz);
            delta.x += _IslandMask.w;
            vertex = mul(unity_WorldToObject,float4(_IslandPivot.xyz+delta,1));
            float3 n = UnityObjectToWorldNormal(normal);
            n.yz = mul(turn,n.yz);
            normal = mul(n,(float3x3)unity_ObjectToWorld);
        }
    }
}
