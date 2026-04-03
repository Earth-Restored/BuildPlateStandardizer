using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using static BlockPaletteReader.BuildplateModel1;

namespace BlockPaletteReader;

internal sealed record BuildplateModel1(string? Name, int Cost, [property: JsonPropertyName("required_level")] int RequiredLevel, [property: JsonPropertyName("format_version")] int FormatVersion, double3 Offset, Entity[] Entities, [property: JsonPropertyName("sub_chunks")] SubChunk[] SubChunks, int? Time, BlockEntity[] BlockEntities)
{
    public record BlockEntity(int3 Position, Dictionary<string, BlockEntityData> Data);

    public record struct BlockEntityData(string Type, JsonNode Value);

    public record Entity(string Name, double3 Position, float2 Rotation);

    public record SubChunk([property: JsonPropertyName("block_palette")] List<PaletteEntry> BlockPalette, int[] Blocks, int3 Position);

    public record struct PaletteEntry(int Id);
}
