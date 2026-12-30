#ifndef VEIL_AIR_INCLUDED
#define VEIL_AIR_INCLUDED
// Rain, listening, wind time (slows down in Q), dryness after the storm.
float4 _VeilWeather;
float4 _EchoWave;
float VeilTime() { return _VeilWeather.z; }
float VeilPast(float3 p) {
    return _VeilWeather.y * smoothstep(-.4,2.4,_EchoWave.w - distance(p,_EchoWave.xyz));
}
// Give trunks and needles the same large movement before the smaller flutter.
float2 VeilBend(float3 p, float height) {
    float a=dot(p.xz,float2(.16,.075)) - VeilTime()*.78;
    float gust=sin(a)*.56 + .44*sin(1.63*a+.85);
    float amount=smoothstep(.85,10.5,height);
    return float2(.122,.046)*gust*amount*(1-.64*_VeilWeather.w);
}
// Общий слой низкой дымки для травы, земли и построек. Вблизи камеры прозрачен.
half VeilMist(float3 world)
{
    float range = distance(world, _WorldSpaceCameraPos);
    float bank = sin(dot(world.xz, float2(.19,.084)) - .084*VeilTime());
    float low = 1-smoothstep(.35,5.6,world.y-bank*.74);
    return smoothstep(7.,38.,range)*(.11+.29*low)*(1-.32*_VeilWeather.w);
}
#endif
