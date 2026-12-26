// Constant per storey. No actor-shaped mask or alpha blending.
float _EmberDeck, _EmberHeight;
float4 _EmberCeiling;
void ArchitecturalSection(float3 p)
{
    if(_EmberDeck<.5 || _EmberHeight>990)return;
    if(_EmberDeck>1.5)clip(_EmberHeight-p.y);
    else clip(dot(p,_EmberCeiling.xyz)-_EmberCeiling.w);
}
float4 _KiteFeet, _KiteRival[3];
float _KiteClock;
float4 _KiteLamp[6];
