using System;
using System.Linq;
using UnityEngine;

// Assembly-safe facade used by both predefined Assembly-CSharp and named asmdefs.
// The full-content runtime registers mounted-bundle providers before gameplay starts.
public static class DownloadedResources
{
    private static Func<string, Type, UnityEngine.Object> loadProvider;
    private static Func<string, Type, UnityEngine.Object[]> loadAllProvider;

    public static void SetProviders(
        Func<string, Type, UnityEngine.Object> load,
        Func<string, Type, UnityEngine.Object[]> loadAll)
    {
        loadProvider = load;
        loadAllProvider = loadAll;
    }

    public static T Load<T>(string path) where T : UnityEngine.Object => Load(path, typeof(T)) as T;
    public static UnityEngine.Object Load(string path) => Load(path, typeof(UnityEngine.Object));

    public static UnityEngine.Object Load(string path, Type type)
    {
        path = Normalize(path);
        Func<string, Type, UnityEngine.Object> provider = loadProvider;
        return provider != null ? provider(path, type) : Resources.Load(path, type);
    }

    public static T[] LoadAll<T>(string path) where T : UnityEngine.Object =>
        LoadAll(path, typeof(T)).OfType<T>().ToArray();

    public static UnityEngine.Object[] LoadAll(string path) => LoadAll(path, typeof(UnityEngine.Object));

    public static UnityEngine.Object[] LoadAll(string path, Type type)
    {
        path = Normalize(path);
        Func<string, Type, UnityEngine.Object[]> provider = loadAllProvider;
        return provider != null ? provider(path, type) : Resources.LoadAll(path, type);
    }

    private static string Normalize(string path) => (path ?? string.Empty).Replace('\\', '/').Trim('/');
}
