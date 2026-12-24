using System;
using System.IO;
using Microsoft.Build.Framework;

namespace LinqLite.Build;

// Patches the compiled assembly in place; a chain it leaves is a low message, or an error under the strict mode.
public sealed class QueryRewriteTask : ITask
{
    public const string LeftId = "LQL0101";

    private const string Sender = "LinqLite";

    private const string Suffix = ".linqlite.tmp";

    public IBuildEngine BuildEngine { get; set; } = null!;

    public ITaskHost HostObject { get; set; } = null!;

    [Required]
    public string Assembly { get; set; } = string.Empty;

    public string Symbols { get; set; } = string.Empty;

    // The key of a fully signed assembly; empty when the compiler wrote no signature a change would break.
    public string KeyFile { get; set; } = string.Empty;

    public bool Strict { get; set; }

    public bool Execute()
    {
        try
        {
            return Rewritten();
        }
        catch (Exception e) when (e is IOException or BadImageFormatException or UnauthorizedAccessException
            or System.Security.Cryptography.CryptographicException)
        {
            Report("The queries of " + Assembly + " stay on System.Linq: " + e.Message);
            return !Strict;
        }
    }

    private bool Rewritten()
    {
        var symbols = Symbols.Length > 0 && File.Exists(Symbols) ? File.ReadAllBytes(Symbols) : null;
        var image = File.ReadAllBytes(Assembly);
        var result = CallPatcher.Patch(image, symbols);
        var left = false;
        foreach (var chain in result.Chains)
        {
            if (!chain.Applied)
            {
                left = true;
                Report("The query chain " + chain.Chain + " stays on System.Linq: " + chain.Reason);
            }
        }

        if (result.Changed && !Written(image, result.Image))
        {
            left = true;
            Report("The queries of " + Assembly + " stay on System.Linq: it is signed and no private key can be read");
        }

        return !(Strict && left);
    }

    // A signature is computed again over the patched image; without the key the signed image stays as it was.
    private bool Written(byte[] image, byte[] patched)
    {
        if (StrongName.IsSigned(image))
        {
            var key = KeyFile.Length > 0 && File.Exists(KeyFile) ? SnkKey.Read(File.ReadAllBytes(KeyFile)) : null;
            if (key is not { } found)
            {
                return false;
            }

            StrongName.Sign(patched, found);
        }

        File.WriteAllBytes(Assembly + Suffix, patched);
        File.Replace(Assembly + Suffix, Assembly, null);
        return true;
    }

    private void Report(string message)
    {
        if (Strict)
        {
            BuildEngine.LogErrorEvent(
                new BuildErrorEventArgs(Sender, LeftId, Assembly, 0, 0, 0, 0, message, null, Sender));
        }
        else
        {
            BuildEngine.LogMessageEvent(new BuildMessageEventArgs(message, null, Sender, MessageImportance.Low));
        }
    }
}
