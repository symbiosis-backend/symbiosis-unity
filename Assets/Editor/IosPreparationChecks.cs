#if UNITY_EDITOR
using UnityEngine;

// Runs existing integration checks in an authored, isolated validation snapshot.
// It does not configure iOS, migrate assets, build a player, or contact production.
public static class IosPreparationChecks
{
    public static void ValidateLocalAuthoring()
    {
        LocalContentEditorCheck.Validate();
        FirstCameraLessonCheck.Validate();
        Debug.Log("[IosPreparationChecks] LOCAL_AUTHORING_CHECKS_PASS; iOS native/device checks still required.");
    }
}
#endif
