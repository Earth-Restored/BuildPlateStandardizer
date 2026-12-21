using System.Diagnostics;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace BlockPaletteReader;

internal static class Program
{
    const int BlockStateLength = 156;

    private static List<string> paletteWrong = [];

    private static readonly JsonSerializerOptions jsonOptions = new JsonSerializerOptions()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
    };

    private static (string Name, int Data)[][] runtimePalettes = new (string Name, int Data)[11][];
    public static int3[] possitionLookUp;

    public static void Main(string[] args)
    {
        JsonArray paletteJson = JsonSerializer.Deserialize<JsonArray>(File.ReadAllText("blockpalette.json"))!;

        for (int i = 0; i < runtimePalettes.Length; i++)
        {
            runtimePalettes[i] = new (string Name, int Data)[3500];
        }

        for (int i = 0; i < paletteJson.Count; i++)
        {
            var entry = paletteJson[i] as JsonObject;
            Debug.Assert(entry is not null);

            var name = entry["name"]?.GetValue<string>();
            Debug.Assert(name is not null);

            int firstIndex = i;
            while (firstIndex > 0 && paletteJson[firstIndex - 1]?["name"]?.GetValue<string>() == name)
            {
                firstIndex--;
            }

            for (int j = 0; j < runtimePalettes.Length; j++)
            {
                int mappedIndex;
                switch (j + 101)
                {
                    case 101:
                        mappedIndex = i > 2257 ? i - 77
                            : i > 2075 ? i - 57
                            : i > 1436 ? i - 49
                            : i > 47 ? i - 48
                            : i;
                        break;
                    case 102:
                        mappedIndex = i > 2330 ? i - 29
                            : i > 2123 ? i - 9
                            : i > 1384 ? i - 1
                            : i;
                        break;
                    case 103:
                        mappedIndex = i > 2330 ? i - 21
                            : i > 2166 ? i - 9
                            : i > 1447 ? i - 1
                            : i;
                        break;
                    case 104:
                        mappedIndex = (i > 1343 && i < 1368) ? i
                            : i > 2325 ? i - 9
                            //: (i > 2305 /*&& i < 3271*/) ? i - 29 // 2376, 2376
                            : i > 1079 ? i - 1
                            : i;
                        break;
                    case 105:
                        mappedIndex = (i > 1335 && i < 1368) ? i
                            //: (i > 2116 && i < 2141) ? i - 9
                            //: (i > 2305 /*&& i < 3271*/) ? i - 29 // 2376, 2376
                            : i > 1079 ? i - 1
                            : i;
                        break;
                    case 106:
                        mappedIndex = (i > 1343 && i < 1368) ? i
                            : i > 1343 ? i - 1
                            : i;
                        break;
                    case 107:
                        mappedIndex = (i > 1343 && i < 1368) ? i
                            : i > 1343 ? i - 1
                            : i;
                        break;
                    case 108:
                        mappedIndex = //i > 1864 && i < 1881 ? i - 2 // was for lever, but the rendering is probably wrong - up is down and down is up
                            /*:*/ i > 1351 ? i - 1
                            : i;
                        break;
                    case 109:
                        mappedIndex = i > 1351 ? i - 1
                            : i;
                        break;
                    case 110:
                        mappedIndex = i;
                        break;
                    case 111:
                        mappedIndex = i;
                        break;
                    default:
                        throw new NotImplementedException();
                }

                runtimePalettes[j][mappedIndex] = (name, i - firstIndex);
            }
        }

        {
            possitionLookUp = new int3[16 * 16 * 16];
            int x = 0;
            int y = 0;
            int z = 0;
            int origx;
            int origy;
            int origz;

            for (int currentBlock = 0; currentBlock < possitionLookUp.Length; currentBlock++)
            {
                z++;
                if (z == 16) { z = 0; y += 1; }
                if (y == 16) { y = 0; x += 1; }

                origz = z;
                origy = y;
                origx = x;

                if (z == 0)
                {
                    z = 16;
                    y -= 1;
                }

                if (y == -1)
                    y = 16;

                if (Math.Abs(z) % 16 == 0 && y == 16)
                {
                    y--;
                    x--;
                }

                possitionLookUp[currentBlock] = new int3(x, y, z);

                z = origz;
                y = origy;
                x = origx;
            }
        }

        foreach (string inPath in ((IEnumerable<string>)["buildplates", "crystal_adventures", "share2"]).SelectMany(path => Directory.EnumerateFiles(Path.Combine("data", path)))
            .Where(path => Path.GetExtension(path) == ""))
        {
            string outPath = Path.Combine("out", Path.GetFileName(Path.GetDirectoryName(inPath))!, Path.GetFileName(inPath)) + ".json";

            Directory.CreateDirectory(Path.GetDirectoryName(outPath)!);

            Buildplate outBuildplate;
            if (inPath.Contains("share2", StringComparison.Ordinal))
            {
                var root = JsonSerializer.Deserialize<JsonObject>(File.ReadAllText(inPath), jsonOptions)!;
                var data = root["result"]!["buildplateData"]!;

                outBuildplate = new Buildplate(
                    Guid.Empty,
                    "",
                    DateTime.UtcNow,
                    false,
                    false,
                    0,
                    1,
                    Guid.Empty,
                    Enum.Parse<Buildplate.Gamemode>(data["type"]!.GetValue<string>()),
                    data["model"]!.GetValue<string>(),
                    data["offset"]!.Deserialize<double3>(jsonOptions).ToInt3(),
                    data["dimension"]!.Deserialize<Buildplate.Flat2>(jsonOptions),
                    data["blocksPerMeter"]!.GetValue<double>(),
                    Enum.Parse<Buildplate.Orientation>(data["surfaceOrientation"]!.GetValue<string>()),
                    0
              );
            }
            else
            {
                BuildplateModel1? inModel;
                BuildplateModel2 outModel = null!;
                try
                {
                    inModel = JsonSerializer.Deserialize<BuildplateModel1>(File.ReadAllText(inPath), jsonOptions);

                    if (inModel is null or { FormatVersion: 0 or 1 })
                    {
                        throw new Exception();
                    }
                }
                catch
                {
                    inModel = null;
                    outModel = JsonSerializer.Deserialize<BuildplateModel2>(File.ReadAllText(inPath), jsonOptions) ?? throw new NullReferenceException();
                    if (outModel.Name is null)
                    {
                        outModel = outModel with
                        {
                            Name = Path.GetFileNameWithoutExtension(inPath).Replace('_', ' '),
                        };
                    }

                    if (outModel.FormatVersion is 0)
                    {
                        // does not have a format version in the json - defaults to 0
                        outModel = outModel with { FormatVersion = 1 };
                    }
                }

                if (inModel is not null)
                {
                    var buildplatePalette = runtimePalettes[inModel.FormatVersion - 101];

                    outModel = new BuildplateModel2(
                        inModel.Name ?? Path.GetFileNameWithoutExtension(inPath).Replace('_', ' '),
                        inModel.Cost,
                        inModel.BlockEntities?.Select(blockEntity => new BuildplateModel2.BlockEntity(
                            blockEntity.Data["id"].Value.GetValue<string>() switch
                            {
                                _ => 0, // TODO, MceToJava does not use this, instead it uses id, so unless used with project earth, not needed
                            },
                            blockEntity.Position,
                            new("compound", blockEntity.Data.ToDictionary(item => item.Key, item => new BuildplateModel2.BlockEntityEntry(item.Value.Type, item.Value.Value)))
                        )) ?? [],
                        inModel.Entities?.Select(entity => new BuildplateModel2.Entity(
                            NormalizeEntityName(entity.Name),
                            entity.Position,
                            entity.Rotation,
                            entity.Position,
                            0.8999999761581421f, // TODO
                            0,
                            -1,
                            -1,
                            null, // for some reason, entity does not have any extra data
                            "",
                            entity.Name is "minecraft:persona_mob"
                        )) ?? [],
                        1,
                        inModel.Time is { } time ? (time % 24000) is (>= 13000 and < 23000) : false,
                        inModel.SubChunks.Select(subChunk => new BuildplateModel2.SubChunk(
                            subChunk.BlockPalette.Select(paletteEntry =>
                            {
                                var (name, data) = buildplatePalette[paletteEntry.Id];

                                return new BuildplateModel2.PaletteEntry((ushort)data, name);
                            }).ToArray(),
                            ConvertBlocks(subChunk.Blocks),
                            subChunk.Position
                        )).ToArray()
                    );
                }

                long numberOfBlocks = 0;

                const int BlocksPerSubChunk = 16 * 16 * 16;
                foreach (var subChunk in outModel.SubChunks)
                {
                    var palette = subChunk.BlockPalette.AsSpan();
                    var blocks = subChunk.Blocks.AsSpan();

                    // TODO: account for border/blend/invisible constraint
                    int airIndex = palette.IndexOf(new BuildplateModel2.PaletteEntry(0, "minecraft:air"));

                    if (airIndex == -1)
                    {
                        numberOfBlocks += BlocksPerSubChunk;
                    }
                    else
                    {
                        numberOfBlocks += BlocksPerSubChunk - blocks.Count(airIndex);
                    }
                }

                var modelOffset = inModel?.Offset is { } modelOffsetDouble ? new int3((int)inModel.Offset.X, (int)inModel.Offset.Y, (int)inModel.Offset.Z) : new int3(0, CalcualteOffset(outModel), 0);
                //Debug.Assert(modelOffset is { X: 0, Z: 0 });

                var (dimX, dimZ) = GetBorder(outModel, modelOffset.Y - 1) ?? throw new Exception();// GetBorder(outModel, modelOffset.Y)!.Value;

                Debug.Assert(dimX is 8 or 16 or 32);
                Debug.Assert(dimZ is 8 or 16 or 32);

                int requiredLevel = inModel?.RequiredLevel ?? (Path.GetFileNameWithoutExtension(inPath).Split('_') is [_, var levelString] ? (int.TryParse(levelString, out int rli) ? rli : 1) : 1);

                outBuildplate = new Buildplate(
                    Guid.Empty,
                    "",
                    DateTime.UtcNow,
                    false,
                    false,
                    numberOfBlocks,
                    requiredLevel,
                    Guid.Empty,
                    Buildplate.Gamemode.Survival,
                    Convert.ToBase64String(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(outModel, jsonOptions))),
                    modelOffset,
                    new(dimX, dimZ),
                    1,
                    Buildplate.Orientation.Horizontal,
                    0
                );
            }

            using (var fs = File.Open(outPath, FileMode.Create, FileAccess.Write, FileShare.Read))
            {
                JsonSerializer.Serialize(fs, outBuildplate, jsonOptions);
            }
        }

        Console.WriteLine("Done");
        Console.ReadKey(true);
    }

    private static (int X, int Z)? GetBorder(BuildplateModel2 model, int borderPos)
    {
        int dimXMin = int.MaxValue;
        int dimXMax = int.MinValue;
        int dimZMin = int.MaxValue;
        int dimZMax = int.MinValue;

        int offsetChunk = borderPos / 16;
        int offsetPos = borderPos % 16;

        foreach (var subChunk in model.SubChunks)
        {
            var palette = subChunk.BlockPalette.AsSpan();
            var blocks = subChunk.Blocks.AsSpan();

            if (subChunk.Position.Y != offsetChunk)
            {
                continue;
            }

            int borderId = subChunk.BlockPalette.AsSpan().IndexOf(new BuildplateModel2.PaletteEntry(0, "minecraft:border_constraint"));

            if (borderId == -1)
            {
                continue;
            }

            int lastIndex = 0;
            int index = 0;
            while ((index = blocks[lastIndex..].IndexOf(borderId)) != -1)
            {
                index += lastIndex;

                var pos = possitionLookUp[index];
                if (pos.Y == offsetPos)
                {
                    dimXMin = int.Min(dimXMin, pos.X);
                    dimXMax = int.Max(dimXMax, pos.X);
                    dimZMin = int.Min(dimZMin, pos.Z);
                    dimZMax = int.Max(dimZMax, pos.Z);
                }

                lastIndex = index + 1;
            }
        }

        if (dimXMin == int.MinValue)
        {
            return null;
        }

        return ((dimXMax - dimXMin) + 1, (dimZMax - dimZMin) + 1);
    }

    private static int CalcualteOffset(BuildplateModel2 model)
    {
        int offset = int.MaxValue;

        foreach (var subChunk in model.SubChunks)
        {
            var palette = subChunk.BlockPalette.AsSpan();
            var blocks = subChunk.Blocks.AsSpan();

            int borderId = subChunk.BlockPalette.AsSpan().IndexOf(new BuildplateModel2.PaletteEntry(0, "minecraft:border_constraint"));

            if (borderId == -1)
            {
                continue;
            }

            int lastIndex = 0;
            int index = 0;
            while ((index = blocks[lastIndex..].IndexOf(borderId)) != -1)
            {
                index += lastIndex;

                var pos = possitionLookUp[index];
                offset = int.Min(offset, pos.Y + subChunk.Position.Y * 16);

                lastIndex = index + 1;
            }
        }

        Debug.Assert(offset != int.MaxValue);

        return offset + 1;
    }

    private static int[] ConvertBlocks(IEnumerable<int> inBlocks)
    {
        int[] outBlocks = new int[16 * 16 * 16];

        var enumerator = inBlocks.GetEnumerator();

        for (int i3 = 0; i3 < 16; i3++)
        {
            for (int i1 = 0; i1 < 16; i1++)
            {
                for (int i2 = 0; i2 < 16; i2++)
                {
                    bool moved = enumerator.MoveNext();
                    Debug.Assert(moved);

                    outBlocks[i1 + i2 * 16 + i3 * 16 * 16] = enumerator.Current;
                }
            }
        }

        return outBlocks;
    }

    private static readonly HashSet<string> GenoaEntityNames = new(StringComparer.Ordinal)
    {
        "amber_chicken", "bronzed_chicken", "cluck_shroom", "fancy_chicken", "gold_crested_chicken", "midnight_chicken", "skewbald_chicken", "stormy_chicken", "albino_cow", "ashen_cow", "cookie_cow", "cream_cow", "dairy_cow", "moo_bloom", "moolip", "pinto_cow", "sunset_cow", "umbra_cow", "wooly_cow", "dried_mud_pig", "mottled_pig", "mud_pig", "pale_pig", "piebald_pig", "pink_footed_pig", "sooty_pig", "spotted_pig", "albino_rabbit", "blotched_rabbit", "bold_striped_rabbit", "desert_rabbit", "dusky_rabbit", "freckled_rabbit", "harelequin_rabbit", "jumbo_rabbit", "muddy_foot_rabbit", "sable_rabbit", "salt_and_pepper_rabbit", "vested_rabbit", "violet_rabbit", "flecked_sheep", "fuzzy_sheep", "horned_sheep", "inky_sheep", "long_nosed_sheep", "patched_sheep", "rainbow_sheep", "rocky_sheep", "jolly_llama", "glow_squid", "genoa_slime", "genoa_slime_half", "genoa_slime_quarter", "tropical_slime", "furnace_golem", "melon_golem", "bone_spider", "skeleton_wolf", "bouldering_zombie", "lobber_zombie", "viler_witch", "oobe_skeleton", "neutral_dummy", "hostile_dummy",
    };

    private static string NormalizeEntityName(string name)
    {
        var colonIndex = name.IndexOf(':');
        var shortName = colonIndex >= 0 ? name[(colonIndex + 1)..] : name;

        if (GenoaEntityNames.Contains(shortName))
        {
            return "genoa:" + shortName;
        }

        return colonIndex >= 0 ? name : "minecraft:" + shortName;
    }
}
