#ifndef VEIL_WEATHER_INCLUDED
#define VEIL_WEATHER_INCLUDED
// One impact per cell. Its complete lifetime fits inside that cell so the rings
// never get sliced by a grid edge. Broad current remains visible at grazing angles.
float2 VeilRipples(float2 p, float dist) {
    float2 q = p*1.52;
    float2 cell = floor(q);
    float3 seed = frac(float3(cell.xyx)*float3(.1031,.11369,.13787));
    seed += dot(seed,seed.yzx+19.19);
    seed = frac((seed.xxy+seed.yzz)*seed.zyx);
    float time = VeilTime()*(.56+.51*seed.x)+seed.y;
    float t = frac(time);
    float2 off = frac(q)-.5-(frac(seed.yz+floor(time)*float2(.37,.72))-.5)*.49;
    float r = length(off);
    float w = .015 + .002*dist;
    float d = (r - .248*t)/w;
    float ring = d*exp2(-2*d*d) * (1-smoothstep(.35,1,t)) * smoothstep(.015,.14,t);
    return off * (ring/max(.03,r))*_VeilWeather.x*(1-smoothstep(5,15,dist));
}

// Four west windows, 3 m on centre. Project each pane and its mullions on
// the existing desks and boards, fading to cool skylight between the shafts.
half VeilSchoolLight(float3 p) {
    float depth = p.x - 57;
    float2 uv = float2(p.z - .28*depth - 46, p.y + depth*.335 - 6.61);
    uv.x = abs(frac(uv.x/3+.5)-.5)*3;
    uv.y = abs(uv.y);
    half blur = .06+.026*depth;
    half pane = (1-smoothstep(1.05-blur,1.1+blur,max(uv.x,uv.y)));
    pane *= .33+.67*smoothstep(.016,.047+blur,min(uv.x,uv.y));
    return pane*(1-smoothstep(5,10,depth));
}
#endif
