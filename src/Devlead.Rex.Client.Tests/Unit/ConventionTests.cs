using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Devlead.Rex.Client.Tests.Unit;

public class ConventionTests
{
    [Test]
    public async Task Every_Source_File_Declares_One_Type_Named_After_It()
    {
        // Given
        var source = Path.GetFullPath(Path.Combine(AttributeReader.GetProjectDirectory(), ".."));
        var files = Directory
            .EnumerateFiles(source, "*.cs", SearchOption.AllDirectories)
            .Where(path => !path.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar).Any(part => part is "bin" or "obj"))
            .ToList();

        // When
        var violations = files
            .SelectMany(path => Check(source, path))
            .Order(StringComparer.Ordinal)
            .ToList();

        // Then
        await Verify(new { ScannedProjects = files.Count > 50, Violations = violations });
    }

    /// <summary>
    /// A file declares at most one top-level type, named as the file up to its first dot, so partial files
    /// such as RexApiClient.Messaging.cs belong to RexApiClient.
    /// </summary>
    private static IEnumerable<string> Check(string source, string path)
    {
        var root = CSharpSyntaxTree.ParseText(File.ReadAllText(path)).GetCompilationUnitRoot();
        var names = root
            .DescendantNodes(node => node is CompilationUnitSyntax or BaseNamespaceDeclarationSyntax)
            .Select(node => node switch
            {
                BaseTypeDeclarationSyntax type => type.Identifier.Text,
                DelegateDeclarationSyntax type => type.Identifier.Text,
                _ => null,
            })
            .OfType<string>()
            .ToList();

        var file = Path.GetRelativePath(source, path).Replace('\\', '/');
        var expected = Path.GetFileName(path).Split('.')[0];

        if (names.Count > 1)
        {
            yield return $"{file} declares {string.Join(", ", names)}";
        }
        else if (names is [var name] && name != expected)
        {
            yield return $"{file} declares {name}";
        }
    }
}
