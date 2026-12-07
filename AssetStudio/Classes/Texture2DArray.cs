namespace AssetStudio
{
    public sealed class Texture2DArray : Texture
    {
        public int m_Width;
        public int m_Height;
        public int m_Depth;
        public GraphicsFormat m_Format;
        public int m_MipCount;
        public uint m_DataSize;
        public GLTextureSettings m_TextureSettings;
        public int m_ColorSpace;
        public ResourceReader image_data;
        public StreamingInfo m_StreamData;

        public Texture2DArray(ObjectReader reader) : base(reader)
        {
            if (version[0] >= 2019)
            {
                m_ColorSpace = reader.ReadInt32();
                m_Format = (GraphicsFormat)reader.ReadInt32();
            }
            m_Width = reader.ReadInt32();
            m_Height = reader.ReadInt32();
            m_Depth = reader.ReadInt32();
            if (version[0] < 2019)
                m_Format = (GraphicsFormat)reader.ReadInt32();
            m_MipCount = reader.ReadInt32();
            if (version[0] > 2023 || (version[0] == 2023 && version[1] >= 2))
                reader.ReadInt32();
            m_DataSize = reader.ReadUInt32();
            m_TextureSettings = new GLTextureSettings(reader);
            if (version[0] < 2019)
                m_ColorSpace = reader.ReadInt32();
            if (version[0] > 2020 || (version[0] == 2020 && version[1] >= 2))
                reader.ReadInt32();
            reader.ReadBoolean();
            if (version[0] > 2023 || (version[0] == 2023 && version[1] > 2))
            {
                reader.ReadBoolean();
                reader.AlignStream();
                reader.ReadAlignedString();
            }
            else
            {
                reader.AlignStream();
            }

            var imageDataSize = reader.ReadInt32();
            if (imageDataSize == 0 && (version[0] > 5 || (version[0] == 5 && version[1] >= 6)))
                m_StreamData = new StreamingInfo(reader);

            image_data = !string.IsNullOrEmpty(m_StreamData?.path)
                ? new ResourceReader(m_StreamData.path, assetsFile, m_StreamData.offset, m_StreamData.size)
                : new ResourceReader(reader, reader.BaseStream.Position, imageDataSize);
        }
    }

    public enum GraphicsFormat
    {
        R8_SRGB = 1,
        R8G8_SRGB = 2,
        R8G8B8_SRGB = 3,
        R8G8B8A8_SRGB = 4,
        R8_UNorm = 5,
        R8G8_UNorm = 6,
        R8G8B8_UNorm = 7,
        R8G8B8A8_UNorm = 8,
        R16_UNorm = 21,
        R16G16_UNorm = 22,
        R16G16B16_UNorm = 23,
        R16G16B16A16_UNorm = 24,
        R16_SFloat = 45,
        R16G16_SFloat = 46,
        R16G16B16A16_SFloat = 48,
        R32_SFloat = 49,
        R32G32_SFloat = 50,
        R32G32B32A32_SFloat = 52,
        B8G8R8A8_SRGB = 57,
        B8G8R8A8_UNorm = 60,
        R4G4B4A4_UNormPack16 = 64,
        R5G6B5_UNormPack16 = 66,
        RGBA_DXT1_SRGB = 96,
        RGBA_DXT1_UNorm = 97,
        RGBA_DXT3_SRGB = 98,
        RGBA_DXT3_UNorm = 99,
        RGBA_DXT5_SRGB = 100,
        RGBA_DXT5_UNorm = 101,
        R_BC4_UNorm = 102,
        RG_BC5_UNorm = 104,
        RGB_BC6H_UFloat = 106,
        RGBA_BC7_SRGB = 108,
        RGBA_BC7_UNorm = 109,
        RGB_PVRTC_2Bpp_SRGB = 110,
        RGB_PVRTC_2Bpp_UNorm = 111,
        RGBA_PVRTC_2Bpp_SRGB = 112,
        RGBA_PVRTC_2Bpp_UNorm = 113,
        RGB_PVRTC_4Bpp_SRGB = 114,
        RGB_PVRTC_4Bpp_UNorm = 115,
        RGBA_PVRTC_4Bpp_SRGB = 116,
        RGBA_PVRTC_4Bpp_UNorm = 117,
        RGB_ETC_UNorm = 118,
        RGB_ETC2_SRGB = 119,
        RGB_ETC2_UNorm = 120,
        RGB_A1_ETC2_SRGB = 121,
        RGB_A1_ETC2_UNorm = 122,
        RGBA_ETC2_SRGB = 123,
        RGBA_ETC2_UNorm = 124,
        R_EAC_UNorm = 125,
        R_EAC_SNorm = 126,
        RG_EAC_UNorm = 127,
        RG_EAC_SNorm = 128,
        RGBA_ASTC4X4_SRGB = 129,
        RGBA_ASTC4X4_UNorm = 130,
        RGBA_ASTC5X5_SRGB = 131,
        RGBA_ASTC5X5_UNorm = 132,
        RGBA_ASTC6X6_SRGB = 133,
        RGBA_ASTC6X6_UNorm = 134,
        RGBA_ASTC8X8_SRGB = 135,
        RGBA_ASTC8X8_UNorm = 136,
        RGBA_ASTC10X10_SRGB = 137,
        RGBA_ASTC10X10_UNorm = 138,
        RGBA_ASTC12X12_SRGB = 139,
        RGBA_ASTC12X12_UNorm = 140,
        YUV2 = 141
    }

    public static class GraphicsFormatExtensions
    {
        public static TextureFormat ToTextureFormat(this GraphicsFormat format)
        {
            switch (format)
            {
                case GraphicsFormat.R8_SRGB:
                case GraphicsFormat.R8_UNorm: return TextureFormat.R8;
                case GraphicsFormat.R8G8_SRGB:
                case GraphicsFormat.R8G8_UNorm: return TextureFormat.RG16;
                case GraphicsFormat.R8G8B8_SRGB:
                case GraphicsFormat.R8G8B8_UNorm: return TextureFormat.RGB24;
                case GraphicsFormat.R8G8B8A8_SRGB:
                case GraphicsFormat.R8G8B8A8_UNorm: return TextureFormat.RGBA32;
                case GraphicsFormat.R16_UNorm: return TextureFormat.R16;
                case GraphicsFormat.R16G16_UNorm: return TextureFormat.RG32;
                case GraphicsFormat.R16G16B16_UNorm: return TextureFormat.RGB48;
                case GraphicsFormat.R16G16B16A16_UNorm: return TextureFormat.RGBA64;
                case GraphicsFormat.R16_SFloat: return TextureFormat.RHalf;
                case GraphicsFormat.R16G16_SFloat: return TextureFormat.RGHalf;
                case GraphicsFormat.R16G16B16A16_SFloat: return TextureFormat.RGBAHalf;
                case GraphicsFormat.R32_SFloat: return TextureFormat.RFloat;
                case GraphicsFormat.R32G32_SFloat: return TextureFormat.RGFloat;
                case GraphicsFormat.R32G32B32A32_SFloat: return TextureFormat.RGBAFloat;
                case GraphicsFormat.B8G8R8A8_SRGB:
                case GraphicsFormat.B8G8R8A8_UNorm: return TextureFormat.BGRA32;
                case GraphicsFormat.R4G4B4A4_UNormPack16: return TextureFormat.RGBA4444;
                case GraphicsFormat.R5G6B5_UNormPack16: return TextureFormat.RGB565;
                case GraphicsFormat.RGBA_DXT1_SRGB:
                case GraphicsFormat.RGBA_DXT1_UNorm: return TextureFormat.DXT1;
                case GraphicsFormat.RGBA_DXT3_SRGB:
                case GraphicsFormat.RGBA_DXT3_UNorm: return TextureFormat.DXT3;
                case GraphicsFormat.RGBA_DXT5_SRGB:
                case GraphicsFormat.RGBA_DXT5_UNorm: return TextureFormat.DXT5;
                case GraphicsFormat.R_BC4_UNorm: return TextureFormat.BC4;
                case GraphicsFormat.RG_BC5_UNorm: return TextureFormat.BC5;
                case GraphicsFormat.RGB_BC6H_UFloat: return TextureFormat.BC6H;
                case GraphicsFormat.RGBA_BC7_SRGB:
                case GraphicsFormat.RGBA_BC7_UNorm: return TextureFormat.BC7;
                case GraphicsFormat.RGB_PVRTC_2Bpp_SRGB:
                case GraphicsFormat.RGB_PVRTC_2Bpp_UNorm:
                case GraphicsFormat.RGBA_PVRTC_2Bpp_SRGB:
                case GraphicsFormat.RGBA_PVRTC_2Bpp_UNorm: return TextureFormat.PVRTC_RGBA2;
                case GraphicsFormat.RGB_PVRTC_4Bpp_SRGB:
                case GraphicsFormat.RGB_PVRTC_4Bpp_UNorm:
                case GraphicsFormat.RGBA_PVRTC_4Bpp_SRGB:
                case GraphicsFormat.RGBA_PVRTC_4Bpp_UNorm: return TextureFormat.PVRTC_RGBA4;
                case GraphicsFormat.RGB_ETC_UNorm: return TextureFormat.ETC_RGB4;
                case GraphicsFormat.RGB_ETC2_SRGB:
                case GraphicsFormat.RGB_ETC2_UNorm: return TextureFormat.ETC2_RGB;
                case GraphicsFormat.RGB_A1_ETC2_SRGB:
                case GraphicsFormat.RGB_A1_ETC2_UNorm: return TextureFormat.ETC2_RGBA1;
                case GraphicsFormat.RGBA_ETC2_SRGB:
                case GraphicsFormat.RGBA_ETC2_UNorm: return TextureFormat.ETC2_RGBA8;
                case GraphicsFormat.R_EAC_UNorm: return TextureFormat.EAC_R;
                case GraphicsFormat.R_EAC_SNorm: return TextureFormat.EAC_R_SIGNED;
                case GraphicsFormat.RG_EAC_UNorm: return TextureFormat.EAC_RG;
                case GraphicsFormat.RG_EAC_SNorm: return TextureFormat.EAC_RG_SIGNED;
                case GraphicsFormat.RGBA_ASTC4X4_SRGB:
                case GraphicsFormat.RGBA_ASTC4X4_UNorm: return TextureFormat.ASTC_RGBA_4x4;
                case GraphicsFormat.RGBA_ASTC5X5_SRGB:
                case GraphicsFormat.RGBA_ASTC5X5_UNorm: return TextureFormat.ASTC_RGBA_5x5;
                case GraphicsFormat.RGBA_ASTC6X6_SRGB:
                case GraphicsFormat.RGBA_ASTC6X6_UNorm: return TextureFormat.ASTC_RGBA_6x6;
                case GraphicsFormat.RGBA_ASTC8X8_SRGB:
                case GraphicsFormat.RGBA_ASTC8X8_UNorm: return TextureFormat.ASTC_RGBA_8x8;
                case GraphicsFormat.RGBA_ASTC10X10_SRGB:
                case GraphicsFormat.RGBA_ASTC10X10_UNorm: return TextureFormat.ASTC_RGBA_10x10;
                case GraphicsFormat.RGBA_ASTC12X12_SRGB:
                case GraphicsFormat.RGBA_ASTC12X12_UNorm: return TextureFormat.ASTC_RGBA_12x12;
                case GraphicsFormat.YUV2: return TextureFormat.YUY2;
                default: return 0;
            }
        }
    }
}
