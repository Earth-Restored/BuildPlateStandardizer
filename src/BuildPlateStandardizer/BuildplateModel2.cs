using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using static BlockPaletteReader.BuildplateModel2;

namespace BlockPaletteReader;

internal record BuildplateModel2([property: MaybeNull] string Name, int Cost, IEnumerable<BlockEntity> BlockEntities, IEnumerable<Entity> Entities, [property: JsonPropertyName("format_version")] int FormatVersion, bool IsNight, [property: JsonPropertyName("sub_chunks")] SubChunk[] SubChunks)
{
    public record BlockEntity(int Type, int3 Position, BlockEntityData Data);
    public record BlockEntityData(string Type, Dictionary<string, BlockEntityEntry> Value);
    public record struct BlockEntityEntry(string Type, object Value);

    public record Entity(string Name, double3 Position, float2 Rotation, double3 ShadowPosition, float ShadowSize, int OverlayColor, int ChangeColor, int MultiplicitiveTintChangeColor, Dictionary<string, JsonNode>? ExtraData, string SkinData, bool IsPersonaSkin);

    public record SubChunk([property: JsonPropertyName("block_palette")] PaletteEntry[] BlockPalette, int[] Blocks, int3 Position);

    public record struct PaletteEntry(ushort Data, string Name);
}
