#if UNITY_EDITOR
using System;
using System.Reflection;
using MahjongGame;
using UnityEditor;
using UnityEngine;

// EditMode regression check for the server-projected Quiet Drain state. It does not start the runtime coroutine.
public static class DLWQuietDrainStateCheck
{
    [MenuItem("Tools/Dynasty Legacy/Checks/Quiet Drain State")]
    public static void Run()
    {
        const string Ren = "thieves-water-hauler-ren-tar";
        const string Lina = "thieves-water-operator-lina-voss";
        Type runtime = Type.GetType("MahjongGame.Cosmic.DLWThievesWaterRuntime, Assembly-CSharp", true);
        Type stateType = runtime.GetNestedType("State", BindingFlags.NonPublic);
        MethodInfo isPresent = runtime.GetMethod("IsStaffPresent", BindingFlags.Static | BindingFlags.NonPublic);
        MethodInfo canTalk = runtime.GetMethod("CanTalkTo", BindingFlags.Static | BindingFlags.NonPublic);
        MethodInfo productionStatus = runtime.GetMethod("ProductionStatusText", BindingFlags.Static | BindingFlags.NonPublic);
        PropertyInfo dataStatus = runtime.GetProperty("DataStatusText", BindingFlags.Static | BindingFlags.NonPublic);
        FieldInfo state = Field(runtime, "state"), session = Field(runtime, "session"), expires = Field(runtime, "expires");
        FieldInfo observedAt = Field(runtime, "observedAt"), lastRequestSession = Field(runtime, "lastRequestSession");
        FieldInfo requestInFlight = Field(runtime, "requestInFlight"), lastRequestFailed = Field(runtime, "lastRequestFailed");
        FieldInfo refreshRequested = Field(runtime, "refreshRequested");
        FieldInfo[] caches = { state, session, expires, observedAt, lastRequestSession, requestInFlight, lastRequestFailed, refreshRequested };
        object[] saved = new object[caches.Length];
        for (int i = 0; i < caches.Length; i++) saved[i] = caches[i].GetValue(null);

        ProfileService originalProfile = ProfileService.I;
        string originalRuntimeToken = originalProfile == null ? null : (string)Field(typeof(ProfileService), "runtimeSessionToken").GetValue(originalProfile);
        GameObject temporaryProfile = null;
        string token = null;
        int count = 0;
        try
        {
            ProfileService profile = originalProfile;
            if (profile == null)
            {
                temporaryProfile = new GameObject("DLWQuietDrainStateCheck.ProfileService");
                temporaryProfile.SetActive(false); // Do not run ProfileService.Awake or touch profile storage.
                profile = temporaryProfile.AddComponent<ProfileService>();
                typeof(ProfileService).GetField("<I>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, profile);
            }
            Field(typeof(ProfileService), "runtimeSessionToken").SetValue(profile, "editor-quiet-drain-check");
            token = ProfileService.GetCurrentSessionToken();
            if (string.IsNullOrEmpty(token)) throw new InvalidOperationException("Could not establish an in-memory session token.");

            object docked = Snapshot(stateType, "34", "ThievesGuildStation", true, false, "idle", "", 0f);
            SetCurrent(docked, token, Time.unscaledTime + 10f);
            Array staff = (Array)stateType.GetField("staff").GetValue(docked);
            if (staff == null || staff.Length != 2 || Value(staff.GetValue(0), "id") != Ren ||
                Value(staff.GetValue(0), "name") != "Рен Тар" || Value(staff.GetValue(0), "role") != "water_hauler" ||
                Value(staff.GetValue(1), "id") != Lina || Value(staff.GetValue(1), "role") != "station_operator")
                throw new InvalidOperationException("Server staff DTO was not parsed.");
            Assert(Call(isPresent, Ren) && Call(canTalk, Ren), "Docked Ren must be present and talkable."); count++;

            object away = Snapshot(stateType, "33", null, false, false, "idle", "", 0f);
            SetCurrent(away, token, Time.unscaledTime + 10f);
            Assert(!Call(isPresent, Ren) && !Call(canTalk, Ren), "Ren must be absent and untalkable away from home."); count++;
            Assert(Call(isPresent, Lina) && !Call(canTalk, Lina), "Busy Lina must remain present but untalkable."); count++;

            SetCurrent(docked, token, Time.unscaledTime - .01f);
            Assert(!Call(isPresent, Ren) && !Call(canTalk, Ren), "Expired snapshots must block staff access."); count++;
            lastRequestSession.SetValue(null, token);
            requestInFlight.SetValue(null, false);
            lastRequestFailed.SetValue(null, false);
            Assert((string)dataStatus.GetValue(null) == GameLocalization.Text("dlw.quietdrain.stale"), "Expired snapshot must report stale."); count++;

            SetCurrent(docked, "different-session", Time.unscaledTime + 10f);
            Assert(!Call(isPresent, Ren) && !Call(canTalk, Ren), "Mismatched sessions must block staff access."); count++;

            state.SetValue(null, null);
            session.SetValue(null, token);
            lastRequestSession.SetValue(null, token);
            requestInFlight.SetValue(null, true);
            lastRequestFailed.SetValue(null, false);
            Assert((string)dataStatus.GetValue(null) == GameLocalization.Text("dlw.quietdrain.loading"), "In-flight request must report loading."); count++;
            requestInFlight.SetValue(null, false);
            lastRequestFailed.SetValue(null, true);
            Assert((string)dataStatus.GetValue(null) == GameLocalization.Text("dlw.quietdrain.error"), "Failed initial request must report error."); count++;

            object waitingInput = Snapshot(stateType, "34", "ThievesGuildStation", true, true, "idle", "awaiting_water_ice", 0f);
            Assert((string)productionStatus.Invoke(null, new[] { waitingInput }) == GameLocalization.Text("dlw.quietdrain.production_waiting_input"), "Input block text mismatch."); count++;
            object waitingSpace = Snapshot(stateType, "34", "ThievesGuildStation", true, true, "idle", "water_warehouse_full", 0f);
            Assert((string)productionStatus.Invoke(null, new[] { waitingSpace }) == GameLocalization.Text("dlw.quietdrain.production_waiting_space"), "Space block text mismatch."); count++;
            object active = Snapshot(stateType, "34", "ThievesGuildStation", true, false, "processing", "", 42f);
            observedAt.SetValue(null, Time.unscaledTime);
            Assert((string)productionStatus.Invoke(null, new[] { active }) == GameLocalization.Format("dlw.quietdrain.production_active", 42), "Active production text mismatch."); count++;

            Debug.Log("[DLWQuietDrainStateCheck] PASS: " + count + " Quiet Drain state regressions.");
        }
        finally
        {
            for (int i = 0; i < caches.Length; i++) caches[i].SetValue(null, saved[i]);
            if (originalProfile != null) Field(typeof(ProfileService), "runtimeSessionToken").SetValue(originalProfile, originalRuntimeToken);
            if (temporaryProfile != null)
            {
                UnityEngine.Object.DestroyImmediate(temporaryProfile);
                typeof(ProfileService).GetField("<I>k__BackingField", BindingFlags.Static | BindingFlags.NonPublic).SetValue(null, originalProfile);
            }
        }

        void SetCurrent(object snapshot, string snapshotSession, float snapshotExpires)
        {
            state.SetValue(null, snapshot); session.SetValue(null, snapshotSession); expires.SetValue(null, snapshotExpires);
            observedAt.SetValue(null, Time.unscaledTime); lastRequestSession.SetValue(null, token);
            requestInFlight.SetValue(null, false); lastRequestFailed.SetValue(null, false);
        }
    }

    private static object Snapshot(Type stateType, string location, string station, bool renTalkable, bool linaTalkable,
        string productionPhase, string blockedReason, float remaining)
    {
        string json = "{\"success\":true,\"currentLocationId\":\"" + location + "\",\"currentStationId\":" +
            (station == null ? "null" : "\"" + station + "\"") + ",\"staff\":[{\"id\":\"thieves-water-hauler-ren-tar\",\"name\":\"Рен Тар\",\"role\":\"water_hauler\",\"talkable\":" +
            renTalkable.ToString().ToLowerInvariant() + "},{\"id\":\"thieves-water-operator-lina-voss\",\"name\":\"Лина Восс\",\"role\":\"station_operator\",\"talkable\":" +
            linaTalkable.ToString().ToLowerInvariant() + "}],\"production\":{\"phase\":\"" + productionPhase + "\",\"blockedReason\":\"" + blockedReason + "\",\"remainingSeconds\":" + remaining.ToString(System.Globalization.CultureInfo.InvariantCulture) + "},\"ship\":{},\"rawWarehouse\":{}}";
        return JsonUtility.FromJson(json, stateType);
    }

    private static FieldInfo Field(Type type, string name)
    {
        FieldInfo field = type.GetField(name, BindingFlags.Static | BindingFlags.Instance | BindingFlags.NonPublic);
        if (field == null) throw new MissingFieldException(type.FullName, name);
        return field;
    }
    private static bool Call(MethodInfo method, string id) => (bool)method.Invoke(null, new object[] { id });
    private static string Value(object value, string field) => (string)value.GetType().GetField(field).GetValue(value);
    private static void Assert(bool condition, string message) { if (!condition) throw new InvalidOperationException(message); }
}
#endif
