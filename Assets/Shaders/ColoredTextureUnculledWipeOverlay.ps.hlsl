Texture2D ps_srv_0;
SamplerState ps_smp_0;

struct PixelInputType
{
    float4 Position : SV_POSITION;
    float2 Texcoord : TEXCOORD;
    float4 Color : COLOR;
};

cbuffer ps_cb_0
{
    float total_time;
    float fill_height;
    
    float UNUSED_0;
    float UNUSED_1;
};

float4 main(PixelInputType input) : SV_Target
{
    float4 texColor = ps_srv_0.Sample(ps_smp_0, input.Texcoord);
    float4 redOverlay = float4(0.7, 0, 0, 1);
    
    //float blendFactor = step(1 - input.Texcoord.y, saturate(fill_height));
    float blendFactor = smoothstep(1 - fill_height - 0.1, 1 - fill_height, input.Texcoord.y);
    float4 filledColor = lerp(texColor, redOverlay, blendFactor);
    
    return lerp(texColor, filledColor, texColor.a);
}