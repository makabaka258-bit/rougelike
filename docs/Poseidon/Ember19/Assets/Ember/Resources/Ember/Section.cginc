// World space cut. A slope rather than a binary renderer switch separates
// the player's plane from a roof, even when both belong to one mesh.
float4 _KiteFeet, _KiteView, _KiteRival[3];
float _KiteClock, _Deck;
float4 _KiteLamp[6];

float Section(float3 p, float4 actor, float width)
{
    float3 d = p - actor.xyz;
    float front = dot(d.xz, _KiteView.xy);
    float side = abs(dot(d.xz, float2(-_KiteView.y, _KiteView.x)));
    float screenHeight = d.y * _KiteView.z - front * _KiteView.w;
    // Retain waist-high barriers. Lower the cut only in the approach to a
    // character's feet. A wall BEHIND the character can remain at full height.
    float beside = smoothstep(.76*width,2.7*width,side);
    float height = lerp(4.65,.26+1.74*beside,smoothstep(-.12,.72,front));
    height+=max(0,-front)*.85;
    float lateral = max(0,side-1.92*width);
    height+=lateral*lateral*.95;
    float nearCut=max(height-d.y,abs(screenHeight-.95)-3.08*width);
    // Open the overhead storey around the whole room. Shrinks continuously
    // as the player climbs. Keep the full upper deck when walking on it.
    float openRoom=(1-smoothstep(.95,3.2,actor.y))*smoothstep(1.86,3.23,d.y);
    float roof=max(side,abs(screenHeight-1)*1.45)+.1-26*width*openRoom;
    return _Deck>.5 ? min(nearCut,roof) : nearCut;
}
float CutField(float3 p)
{
    if(_KiteFeet.w<=0 || p.y<_KiteFeet.y-1.2) return 10;
    float a = Section(p,_KiteFeet,1);
    [unroll] for(int j=0; j<3; j++)
        if(_KiteRival[j].w>0)
            a = min(a, Section(p,_KiteRival[j],.52)+(1-_KiteRival[j].w)*18);
    return a + (1-_KiteFeet.w)*34;
}
