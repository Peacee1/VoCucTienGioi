using UnityEditor;
using UnityEditor.PackageManager;

[InitializeOnLoad]
public static class MobileAddressablesPackageSetup
{
    static MobileAddressablesPackageSetup()
    {
        EditorApplication.delayCall += Resolve;
    }
    static void Resolve()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) { EditorApplication.delayCall += Resolve; return; }
        const string key="VoCuc.Addressables.Resolve.20261123";
        if (SessionState.GetBool(key,false)) return;
        SessionState.SetBool(key,true);
        Client.Resolve();
    }
}
