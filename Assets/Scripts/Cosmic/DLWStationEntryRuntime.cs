using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace MahjongGame.Cosmic
{
    // Overlapping windows share the original enabled state and release only their own hold.
    internal sealed class DLWControlSuspension : IDisposable
    {
        private sealed class State { internal Behaviour Target; internal bool Enabled; internal int Owners; }
        private static readonly Dictionary<Behaviour,State> States=new Dictionary<Behaviour,State>();
        private State state;
        private DLWControlSuspension(State value){state=value;}
        internal static DLWControlSuspension Acquire(Behaviour target)
        {
            if(target==null)return null;
            if(!States.TryGetValue(target,out var value))
            {
                value=new State {Target=target,Enabled=target.enabled};States.Add(target,value);
            }
            value.Owners++;target.enabled=false;
            return new DLWControlSuspension(value);
        }
        public void Dispose()
        {
            var value=state;if(value==null)return;state=null;
            if(--value.Owners!=0)return;
            States.Remove(value.Target);
            if(value.Target!=null)value.Target.enabled=value.Enabled;
        }
    }

    // Shared presentation flow; existing station APIs still own all permissions and services.
    internal sealed class DLWStationEntryRuntime : MonoBehaviour
    {
        private static DLWStationEntryRuntime active;
        private DLWPlayerCapsuleController player;
        private RectTransform station, vessel, waypoint, trail;
        private DLWOrbitalZoomController zoom;
        private DLWOrbitalTransitSystem transit;
        private Button map;
        private Action open, dismiss;
        private string characterId;
        private Vector3 originalScale;
        private CanvasGroup vesselVisibility;
        private float originalAlpha;
        private bool mapEnabled, trailVisible;
        private DLWControlSuspension playerSuspension,zoomSuspension,transitSuspension;
        private bool captured, approaching, docked, surfaceDock;
        // Only the exact waypoint owned by the active first-hive docking operation is trusted.
        internal static bool IsFirstHiveTutorialApproach(DLWPlayerCapsuleController capsule, RectTransform target) =>
            active != null && active.approaching && active.player == capsule && active.waypoint == target &&
            active.station != null && active.station.name == "SlumsHive01" &&
            active.station.gameObject.scene.name == "DLW_ShadowsQuarter";

        internal bool Busy => approaching || captured;
        internal bool Docked => docked;
        // World-selection UI must not sit over an interior while the same target remains selected.
        // This remains true during the outbound leg, so its presentation is restored only after
        // the capsule is back in the world.
        internal static bool HasActiveStationPresentation => active != null &&
            (active.approaching || active.captured || active.docked);
        internal bool NorthEntrance { get; set; }
        // Stations with radial docking choose the hull edge facing the arriving capsule.
        // Fixed docks use their authored north/south entrance.
        internal bool OmnidirectionalEntrance { get; set; }
        private bool UsesApproachSide => OmnidirectionalEntrance ||
            (station != null && station.gameObject.scene.name == "DLW_ShadowsQuarter");
        private Vector2 entranceDirectionLocal;
        internal bool IsDockedFor(DLWPlayerCapsuleController capsule) => docked && player == capsule &&
            characterId == DLWOnlineCharacterRosterService.ActiveCharacterId;
        internal void SetWindowMinimized(bool minimized)
        {
            if(!docked)return;
            if(minimized){zoomSuspension?.Dispose();zoomSuspension=null;}
            else if(zoomSuspension==null)zoomSuspension=DLWControlSuspension.Acquire(zoom);
        }

        internal static DLWStationEntryRuntime Get(RectTransform target)
        {
            var value = target.GetComponent<DLWStationEntryRuntime>();
            return value != null ? value : target.gameObject.AddComponent<DLWStationEntryRuntime>();
        }

        internal bool Begin(DLWPlayerCapsuleController capsule, RectTransform target, RectTransform world,
            Button mapButton, Action onEntered, Action onCancelled, bool resumeInside = false, bool onSurface = false)
        {
            if (!DLWMissingChildQuest.CanEnterDuringEscort(target) || DLWSpyContracts.BlocksStationInteraction() || Busy || active != null || capsule == null || !capsule.isActiveAndEnabled ||
                capsule.IsMovementLocked || !DLWOnlineWorldRuntime.CanUseServerWorld) return false;
            active = this;
            surfaceDock = onSurface;
            player = capsule; vessel = capsule.transform as RectTransform; station = target;
            if (UsesApproachSide)
            {
                entranceDirectionLocal = (Vector2)station.InverseTransformPoint(vessel.position) - station.rect.center;
                if (entranceDirectionLocal.sqrMagnitude < 1f) entranceDirectionLocal = Vector2.down;
                entranceDirectionLocal.Normalize();
            }
            zoom = world.GetComponent<DLWOrbitalZoomController>();
            transit = world.GetComponent<DLWOrbitalTransitSystem>();
            var lightTrail = world.GetComponentInChildren<DLWCapsuleLightTrail>(true);
            trail = lightTrail != null ? lightTrail.transform as RectTransform : null;
            map = mapButton; open = onEntered; dismiss = onCancelled;
            characterId = DLWOnlineCharacterRosterService.ActiveCharacterId;
            waypoint = new GameObject("StationEntryApproach", typeof(RectTransform)).GetComponent<RectTransform>();
            waypoint.SetParent(vessel.parent, false);
            waypoint.anchorMin = waypoint.anchorMax = new Vector2(.5f,.5f);
            waypoint.anchoredPosition = Entrance();
            if (DLWGlobalNavigationService.IsActive) DLWGlobalNavigationService.Cancel("Подлёт к станции");
            approaching = true;
            StartCoroutine(Enter(resumeInside));
            return true;
        }

        private Vector2 Center() => (Vector2)vessel.parent.InverseTransformPoint(station.position);
        private Vector2 Entrance()
        {
            if (UsesApproachSide && vessel != null && station != null)
            {
                float halfWidth = Mathf.Max(1f, station.rect.width * .5f);
                float halfHeight = Mathf.Max(1f, station.rect.height * .5f);
                float edgeScale = 1f / Mathf.Max(Mathf.Abs(entranceDirectionLocal.x) / halfWidth,
                    Mathf.Abs(entranceDirectionLocal.y) / halfHeight);
                Vector2 edge = station.rect.center + entranceDirectionLocal * edgeScale;
                Vector2 parentEdge = vessel.parent.InverseTransformPoint(station.TransformPoint(edge));
                Vector2 parentCenter = vessel.parent.InverseTransformPoint(station.TransformPoint(station.rect.center));
                return parentEdge + (parentEdge - parentCenter).normalized * 180f;
            }
            Vector3 fixedEdge = station.TransformPoint(new Vector3(0,
                NorthEntrance ? station.rect.yMax : station.rect.yMin, 0));
            return (Vector2)vessel.parent.InverseTransformPoint(fixedEdge) +
                (NorthEntrance ? Vector2.up : Vector2.down) * 180f;
        }

        private void Update()
        {
            if (!Busy) return;
            if (player == null || station == null || !DLWOnlineWorldRuntime.CanUseServerWorld ||
                characterId != DLWOnlineCharacterRosterService.ActiveCharacterId) Cancel();
        }

        private IEnumerator Enter(bool resumeInside)
        {
            if (!resumeInside)
            {
                // The ordinary autopilot is collision-aware but not a pathfinder. Route around
                // the hull rather than asking it to fly through the station to its entrance.
                Vector2 radial = vessel.anchoredPosition - Center();
                float angle = Mathf.Atan2(radial.y, radial.x) * Mathf.Rad2Deg;
                Vector2 entranceDirection = Entrance() - Center();
                float entranceAngle = Mathf.Atan2(entranceDirection.y, entranceDirection.x) * Mathf.Rad2Deg;
                float turn = Mathf.DeltaAngle(angle, entranceAngle);
                float radius = Mathf.Max(Vector2.Distance(Center(), Entrance()),
                    station.rect.width * Mathf.Abs(station.lossyScale.x / vessel.parent.lossyScale.x) * .5f + 180f);
                if (Mathf.Abs(turn) > 25f)
                {
                    int steps = Mathf.CeilToInt(Mathf.Abs(turn) / 25f);
                    for (int i = 0; i <= steps; i++)
                    {
                        float a = (angle + turn * i / steps) * Mathf.Deg2Rad;
                        yield return Approach(Center() + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * radius);
                        if (!approaching) yield break;
                    }
                }
                yield return Approach(Entrance());
                if (!approaching) yield break;
            }
            approaching = false;
            captured = true;
            mapEnabled = map != null && map.interactable;
            trailVisible = trail != null && trail.gameObject.activeSelf; originalScale = vessel.localScale;
            vesselVisibility = vessel.GetComponent<CanvasGroup>();
            if (vesselVisibility == null) vesselVisibility = vessel.gameObject.AddComponent<CanvasGroup>();
            originalAlpha = vesselVisibility.alpha;
            player.HoldPosition(); player.SetMovementLocked(true);
            playerSuspension=DLWControlSuspension.Acquire(player);
            player.StationEntryTraversal = station;
            zoomSuspension=DLWControlSuspension.Acquire(zoom);
            transitSuspension=DLWControlSuspension.Acquire(transit);
            if (map != null) map.interactable = false;
            if (resumeInside)
            {
                vessel.anchoredPosition = Center();
                vessel.localScale = originalScale * (surfaceDock ? .55f : .18f);
            }
            else
            {
                if(!surfaceDock)DLWWorldAudioRuntime.PlayAirlock();
                yield return Move(Center(), surfaceDock ? .55f : .18f);
            }
            // Keep the root active for online binding and same-scene character transfer.
            vesselVisibility.alpha = 0f;
            if (trail != null) trail.gameObject.SetActive(false);
            docked = true;
            DLWStationInteriorContextRuntime.Enter(station.name,()=>this!=null && docked && characterId==DLWOnlineCharacterRosterService.ActiveCharacterId);
            void OpenDockedInterior()
            {
                // A correction/character switch may cancel docking during eye closure.
                if (!docked || player == null || station == null ||
                    characterId != DLWOnlineCharacterRosterService.ActiveCharacterId) return;
                try { open?.Invoke(); }
                catch (Exception error) { Debug.LogException(error); Cancel(); }
            }
            if (resumeInside) OpenDockedInterior();
            else
            {
                while (DLWRoomBlinkTransition.IsPlaying)
                {
                    if (!docked) yield break;
                    yield return null;
                }
                var canvas = station.GetComponentInParent<Canvas>()?.rootCanvas;
                var screen = canvas != null ? canvas.transform as RectTransform : null;
                DLWRoomBlinkTransition.Play(screen, OpenDockedInterior);
            }
        }

        private IEnumerator Approach(Vector2 destination)
        {
            waypoint.anchoredPosition = destination;
            if (!player.NavigateTo(waypoint, "Вход в станцию", 90f)) { Cancel(); yield break; }
            float deadline = Time.unscaledTime + 25f;
            while (Vector2.Distance(vessel.anchoredPosition, destination) > 110f)
            {
                if (!player.IsAutoNavigating || player.IsMovementLocked || !player.enabled || Time.unscaledTime > deadline)
                { Cancel(); yield break; }
                yield return null;
            }
        }

        internal bool Exit(Action departed = null, float minimumDuration = 1.2f)
        {
            if (!docked) return false;
            DLWStationInteriorContextRuntime.Leave(station==null?null:station.name);
            docked = false;
            StartCoroutine(Leave(departed, minimumDuration));
            return true;
        }

        private IEnumerator Leave(Action departed, float minimumDuration)
        {
            if(!surfaceDock)DLWWorldAudioRuntime.PlayAirlock();
            vesselVisibility.alpha = originalAlpha;
            if (trail != null) trail.gameObject.SetActive(trailVisible);
            yield return Move(Entrance(), 1f, minimumDuration);
            Restore();
            departed?.Invoke();
        }

        private IEnumerator Move(Vector2 destination, float scale, float minimumDuration = 1.2f)
        {
            Vector2 start = vessel.anchoredPosition;
            Vector3 startScale = vessel.localScale;
            float duration = Mathf.Max(minimumDuration, Vector2.Distance(start, destination) / Mathf.Clamp(player.AudioMaximumSpeed, 80f, 550f));
            float elapsed = 0;
            Vector2 direction = destination - start;
            player.SetVisualHeading(Mathf.Atan2(-direction.x, direction.y) * Mathf.Rad2Deg);
            while (elapsed < duration)
            {
                elapsed += Mathf.Min(Time.unscaledDeltaTime, .05f);
                float t = Mathf.Clamp01(elapsed / duration);
                vessel.anchoredPosition = Vector2.Lerp(start, destination, t);
                vessel.localScale = Vector3.Lerp(startScale, originalScale * scale, t);
                yield return null;
            }
            vessel.anchoredPosition = destination;
        }

        internal static void CancelForCorrection(DLWPlayerCapsuleController capsule)
        {
            if (active != null && active.player == capsule) active.Cancel(true);
        }

        internal void Cancel(bool preservePosition = false)
        {
            if (!Busy) return;
            StopAllCoroutines();
            if (!preservePosition && captured && vessel != null && station != null &&
                characterId == DLWOnlineCharacterRosterService.ActiveCharacterId) vessel.anchoredPosition = Entrance();
            try { dismiss?.Invoke(); }
            finally { Restore(); }
        }

        private void Restore()
        {
            DLWStationInteriorContextRuntime.Leave(station==null?null:station.name);
            if (captured)
            {
                if (vessel != null) vessel.localScale = originalScale;
                if (vesselVisibility != null) vesselVisibility.alpha = originalAlpha;
                if (trail != null) trail.gameObject.SetActive(trailVisible);
                if (player != null)
                {
                    player.StationEntryTraversal = null;
                    player.SetMovementLocked(false);
                    if (characterId == DLWOnlineCharacterRosterService.ActiveCharacterId)
                        player.HoldPosition();
                }
                playerSuspension?.Dispose();playerSuspension=null;
                zoomSuspension?.Dispose();zoomSuspension=null;
                transitSuspension?.Dispose();transitSuspension=null;
                if (map != null) map.interactable = mapEnabled;
            }
            else if (approaching && player != null && player.NavigationTargetName == "Вход в станцию") player.HoldPosition();
            if (waypoint != null) Destroy(waypoint.gameObject);
            approaching = captured = docked = false;
            if (active == this) active = null;
            open = dismiss = null;
        }

        private void OnDisable() => Cancel();
        private void OnDestroy() => Cancel();
    }
}
