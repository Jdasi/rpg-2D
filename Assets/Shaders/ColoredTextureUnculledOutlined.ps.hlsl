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
    float outline_width;
    
    float UNUSED_0;
    float UNUSED_1;
};

// Function to compute luminance of a color
float ComputeLuminance(float4 color)
{
    return dot(color.rgb, float3(0.299, 0.587, 0.114));
}

float4 main(PixelInputType input) : SV_Target
{
    // Calculate the texel size based on the texture dimensions
    int2 texDims;
    ps_srv_0.GetDimensions(texDims.x, texDims.y);
    float2 texelSize = outline_width / float2(texDims);

    // Sample the current pixel and its neighbors
    float4 currentColor = ps_srv_0.Sample(ps_smp_0, input.Texcoord);

    float lumCurrent = ComputeLuminance(currentColor);

    float lumTL = ComputeLuminance(ps_srv_0.Sample(ps_smp_0, input.Texcoord + texelSize * float2(-1.0, -1.0)));
    float lumT = ComputeLuminance(ps_srv_0.Sample(ps_smp_0, input.Texcoord + texelSize * float2(0.0, -1.0)));
    float lumTR = ComputeLuminance(ps_srv_0.Sample(ps_smp_0, input.Texcoord + texelSize * float2(1.0, -1.0)));
    float lumL = ComputeLuminance(ps_srv_0.Sample(ps_smp_0, input.Texcoord + texelSize * float2(-1.0, 0.0)));
    float lumR = ComputeLuminance(ps_srv_0.Sample(ps_smp_0, input.Texcoord + texelSize * float2(1.0, 0.0)));
    float lumBL = ComputeLuminance(ps_srv_0.Sample(ps_smp_0, input.Texcoord + texelSize * float2(-1.0, 1.0)));
    float lumB = ComputeLuminance(ps_srv_0.Sample(ps_smp_0, input.Texcoord + texelSize * float2(0.0, 1.0)));
    float lumBR = ComputeLuminance(ps_srv_0.Sample(ps_smp_0, input.Texcoord + texelSize * float2(1.0, 1.0)));

    // Apply Sobel filter
    float edgeH = lumTL + 2.0 * lumT + lumTR - lumBL - 2.0 * lumB - lumBR;
    float edgeV = lumTL + 2.0 * lumL + lumBL - lumTR - 2.0 * lumR - lumBR;
    float edge = sqrt(edgeH * edgeH + edgeV * edgeV);

    // Define the edge threshold
    float edgeThreshold = 0.3; // Adjust this value to control the sensitivity of edge detection

    // Compute the edge factor
    float edgeFactor = saturate(edge - edgeThreshold);

    // Outline color (red)
    float4 outlineColor = float4(1, 0, 0, 1);

    // Blend between the outline color and the original color
    return lerp(currentColor, outlineColor, edgeFactor);
}