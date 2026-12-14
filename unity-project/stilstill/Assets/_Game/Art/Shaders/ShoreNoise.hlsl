float hash21(float2 p)
{
    float3 q = frac(p.xyx * float3(.1031,.1030,.0973));
    q += dot(q,q.yzx+33.33);
    return frac((q.x+q.y)*q.z);
}
float noise2(float2 p)
{
    float2 i=floor(p), u=frac(p);
    u=u*u*(3.0-2.0*u);
    return lerp(lerp(hash21(i), hash21(i+float2(1,0)), u.x),
                lerp(hash21(i+float2(0,1)), hash21(i+1), u.x),u.y);
}
float fbm(float2 p)
{
    float v=0;
    float w=.52;
    [unroll] for(int i=0;i<5;i++)
    {
        v+=w*noise2(p);
        p=mul(float2x2(1.61,1.24,-1.24,1.61),p)+15.7;
        w*=.5;
    }
    return v;
}