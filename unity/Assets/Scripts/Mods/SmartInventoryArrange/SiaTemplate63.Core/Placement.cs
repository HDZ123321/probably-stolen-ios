namespace SiaTemplate63.Core;

public sealed record Placement(string StableId, int X, int Y, int GameOrientation, ShapeMask Mask, string Category, bool Rotated);
