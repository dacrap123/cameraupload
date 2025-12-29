using PhotoCardImporter.Models;
using System;

namespace PhotoCardImporter.Utilities;

public static class EnumValues
{
    public static InsertAction[] InsertActions { get; } = Enum.GetValues<InsertAction>();
    public static DuplicateHandling[] DuplicateHandlings { get; } = Enum.GetValues<DuplicateHandling>();
    public static VerificationMode[] VerificationModes { get; } = Enum.GetValues<VerificationMode>();
}
