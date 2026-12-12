using System.Text;
using VersionControlService.Models;

namespace VersionControlService.Services;

internal static class UpdateArtifact
{
    // This checks Tauri's filename metadata. The client verifies the downloaded bytes.
    public static string? GetSignedFileName(string signature)
    {
        try
        {
            var text = Encoding.UTF8.GetString(Convert.FromBase64String(signature));
            using var reader = new StringReader(text);
            if (reader.ReadLine()?.StartsWith("untrusted comment: ", StringComparison.Ordinal) != true
                || Convert.FromBase64String(reader.ReadLine() ?? "").Length != 74)
            {
                return null;
            }

            var comment = reader.ReadLine();
            if (comment == null || !comment.StartsWith("trusted comment: ", StringComparison.Ordinal)
                || Convert.FromBase64String(reader.ReadLine() ?? "").Length != 64)
            {
                return null;
            }

            var field = comment.Split('\t').FirstOrDefault(part => part.StartsWith("file:", StringComparison.Ordinal));
            return field?.Length > 5 ? field[5..] : null;
        }
        catch (FormatException)
        {
            return null;
        }
    }

    public static string GetUpdateUrl(ReleaseArtifactEntity artifact)
    {
        // Older GitHub releases linked the manual installer alongside the signed NSIS zip.
        if (!Uri.TryCreate(artifact.Url, UriKind.Absolute, out var uri)
            || uri.Host != "github.com" || !uri.AbsolutePath.Contains("/releases/download/")
            || !uri.AbsolutePath.EndsWith("-setup.exe", StringComparison.OrdinalIgnoreCase))
        {
            return artifact.Url;
        }

        var zipName = Uri.UnescapeDataString(uri.Segments[^1])[..^4] + ".nsis.zip";
        if (GetSignedFileName(artifact.Signature) != zipName) return artifact.Url;

        return new UriBuilder(uri) { Path = uri.AbsolutePath[..^4] + ".nsis.zip" }.Uri.AbsoluteUri;
    }
}
