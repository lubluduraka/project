#ifndef VEIL_AIR_INCLUDED
#define VEIL_AIR_INCLUDED
// Общий слой низкой дымки для травы, земли и построек. Вблизи камеры прозрачен.
half VeilMist(float3 world)
{
    float range = distance(world, _WorldSpaceCameraPos);
    float bank = sin(dot(world.xz, float2(.19,.084)) - .084*_Time.y);
    float low = 1-smoothstep(.35,5.6,world.y-bank*.74);
    return smoothstep(7.,38.,range)*(.13+.32*low);
}
#endif
