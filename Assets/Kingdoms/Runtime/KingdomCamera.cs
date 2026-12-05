using UnityEngine;
using UnityEngine.InputSystem;

namespace Kingdoms
{
    public sealed class KingdomCamera : MonoBehaviour
    {
        const float MountainClearance = .8f;
        [SerializeField] Vector2 panRange = new(-5, 25);
        [SerializeField] Vector2 zoomRange = new(15, 48);
        [SerializeField] Vector2 pitchRange = new(23, 80);
        Rect? focusBounds;
        Vector3 focus = new(10, 0, 10), targetFocus = new(10, 0, 10);
        float yaw = 24, targetYaw = 24, pitch = 47, targetPitch = 47, distance = 38, targetDistance = 38;
        float viewDistance;
        public bool ShowsConstructionMarkers => viewDistance < Mathf.Lerp(zoomRange.x, zoomRange.y, .82f);

        public void Focus(Vector3 point) => targetFocus = new Vector3(point.x, 0, point.z);

        public void SetTerritoryBounds(RectInt? bounds)
        {
            focusBounds = bounds.HasValue ? Rect.MinMaxRect(bounds.Value.xMin - 5, WorldGrid.Side - bounds.Value.yMax - 5,
                bounds.Value.xMax + 5, WorldGrid.Side - bounds.Value.yMin + 5) : null;
        }

        void Awake() => Apply();

        public void Drive(bool pointerOverUi)
        {
            var mouse = Mouse.current;
            var keys = Keyboard.current;
            float dt = Time.unscaledDeltaTime;
            var heading = Quaternion.Euler(0, targetYaw, 0);
            if (keys != null)
            {
                Vector3 motion = new(
                    (keys.dKey.isPressed ? 1 : 0) - (keys.aKey.isPressed ? 1 : 0),
                    0, (keys.wKey.isPressed ? 1 : 0) - (keys.sKey.isPressed ? 1 : 0));
                targetFocus += heading * motion.normalized * (targetDistance * .43f * dt);
                targetYaw += ((keys.rightArrowKey.isPressed ? 1 : 0) - (keys.leftArrowKey.isPressed ? 1 : 0)) * 75 * dt;
                targetPitch += ((keys.downArrowKey.isPressed ? 1 : 0) - (keys.upArrowKey.isPressed ? 1 : 0)) * 55 * dt;
                if (keys.zKey.isPressed)
                {
                    bool zoomOut = keys.leftShiftKey.isPressed || keys.rightShiftKey.isPressed;
                    targetDistance *= Mathf.Exp((zoomOut ? 1 : -1) * 1.65f * dt);
                }
            }

            if (mouse != null && !pointerOverUi)
            {
                Vector2 delta = mouse.delta.ReadValue();
                targetDistance *= Mathf.Exp(-mouse.scroll.ReadValue().y * .004f);
                if (mouse.middleButton.isPressed)
                {
                    if (keys != null && (keys.leftShiftKey.isPressed || keys.rightShiftKey.isPressed))
                    {
                        targetYaw += delta.x * .28f;
                        targetPitch -= delta.y * .24f;
                    }
                    else targetFocus -= heading * new Vector3(delta.x, 0, delta.y) * (targetDistance * .00165f);
                }
            }

            targetFocus.x = Mathf.Clamp(targetFocus.x, focusBounds?.xMin ?? panRange.x, focusBounds?.xMax ?? panRange.y);
            targetFocus.z = Mathf.Clamp(targetFocus.z, focusBounds?.yMin ?? panRange.x, focusBounds?.yMax ?? panRange.y);
            targetFocus = KingdomTerrain.ClampFocus(targetFocus);
            targetDistance = Mathf.Clamp(targetDistance, zoomRange.x, zoomRange.y);
            targetPitch = Mathf.Clamp(targetPitch, pitchRange.x, pitchRange.y);
            float blend = 1 - Mathf.Exp(-12 * dt);
            focus = Vector3.Lerp(focus, targetFocus, blend);
            yaw = Mathf.LerpAngle(yaw, targetYaw, blend);
            pitch = Mathf.Lerp(pitch, targetPitch, blend);
            distance = Mathf.Lerp(distance, targetDistance, blend);
            Apply();
        }

        void Apply()
        {
            var rotation = Quaternion.Euler(pitch, yaw, 0);
            var backwards = -(rotation * Vector3.forward);
            var pivot = KingdomTerrain.ClampFocus(focus, backwards * zoomRange.x, MountainClearance);
            // ClampFocus already fits the minimum zoom, even at a corner.
            viewDistance = Mathf.Max(zoomRange.x, KingdomTerrain.ClampZoom(pivot, backwards, distance, MountainClearance));
            transform.SetPositionAndRotation(pivot + backwards * viewDistance, rotation);
        }
    }
}
