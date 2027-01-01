using System;
using System.IO;

namespace X4_ComplexCalculator.Tests.Fixtures;

/// <summary>
/// リポジトリの中の場所
/// </summary>
internal static class RepositoryPaths
{
    /// <summary>
    /// <c>X4_ComplexCalculator.sln</c> のあるフォルダ
    /// </summary>
    public static string Root { get; } = FindRoot();


    private static string FindRoot()
    {
        for (var directory = new DirectoryInfo(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "X4_ComplexCalculator.sln")))
            {
                return directory.FullName;
            }
        }

        throw new InvalidOperationException("X4_ComplexCalculator.sln が見つかりません．");
    }
}
