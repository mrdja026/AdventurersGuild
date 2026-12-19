using System.IO;
using UnityEngine;

static class GuildArt
{
    // The web launcher mounts the same player kits in the virtual filesystem.
#if UNITY_WEBGL && !UNITY_EDITOR
    internal const string Root = "/";
#else
    internal static string Root => Path.GetFullPath(Path.Combine(Application.dataPath, ".."));
#endif
}
