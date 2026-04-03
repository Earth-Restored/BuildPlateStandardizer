using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BlockPaletteReader;

internal record struct int3(int X, int Y, int Z);

internal record struct float2(float X, float Y);

internal record struct float3(float X, float Y, float Z);

internal record struct double3(double X, double Y, double Z);

internal static class Extensions
{
    public static int3 ToInt3(this double3 value)
        => new int3((int)value.X, (int)value.Y, (int)value.Z);
}