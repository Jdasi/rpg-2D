Texture2D ps_srv_0;
SamplerState ps_smp_0;

Texture2D ps_srv_1;
SamplerState ps_smp_1;

Texture2D ps_srv_2;
SamplerState ps_smp_2;

Texture2D ps_srv_3;
SamplerState ps_smp_3;

struct PixelInputType
{
    float4 Position : SV_POSITION;
    float2 Texcoord : TEXCOORD;
    float4 Color : COLOR;
};

cbuffer ps_cb_0
{
    float total_time;
    float damage_percent;
    
    float UNUSED_0;
    float UNUSED_1;
};

float4 main(PixelInputType input) : SV_Target
{
    float4 texColor0 = ps_srv_0.Sample(ps_smp_0, input.Texcoord);
    float4 texColor1 = ps_srv_1.Sample(ps_smp_1, input.Texcoord);
    float4 texColor2 = ps_srv_2.Sample(ps_smp_2, input.Texcoord);

    // Determine weights based on damage_percent
    float weight0 = saturate((damage_percent - 0.1) / 0.3);
    float weight1 = saturate((damage_percent - 0.25) / 0.3);
    float weight2 = saturate((damage_percent - 0.5) / 0.3);

    // Find the maximum value for each channel across the three textures
    float4 blendedColor;
    blendedColor.r = max(texColor0.r * weight0, max(texColor1.r * weight1, texColor2.r * weight2));
    blendedColor.g = max(texColor0.g * weight0, max(texColor1.g * weight1, texColor2.g * weight2));
    blendedColor.b = max(texColor0.b * weight0, max(texColor1.b * weight1, texColor2.b * weight2));
    blendedColor.a = max(texColor0.a * weight0, max(texColor1.a * weight1, texColor2.a * weight2));

    return blendedColor;
}