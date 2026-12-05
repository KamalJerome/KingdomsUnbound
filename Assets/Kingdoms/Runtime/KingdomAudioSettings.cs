using UnityEngine;

namespace Kingdoms
{
    [CreateAssetMenu(menuName = "Kingdoms Unbound/Audio Settings")]
    public sealed class KingdomAudioSettings : ScriptableObject
    {
        internal const float DefaultMenuClick = .18f, DefaultPlacement = .37f, DefaultConstructionComplete = .31f,
            DefaultMilestone = .37f, DefaultValleyWind = .21f;

        [Header("Sound Effects")]
        [SerializeField, Range(0f, 1f)] float menuClick = DefaultMenuClick;
        [SerializeField, Range(0f, 1f)] float buildingPlacement = DefaultPlacement;
        [SerializeField, Range(0f, 1f)] float constructionComplete = DefaultConstructionComplete;
        [SerializeField, Range(0f, 1f)] float levelUpAndUnlock = DefaultMilestone;

        [Header("Ambience")]
        [SerializeField, Range(0f, 1f)] float valleyWind = DefaultValleyWind;

        internal float MenuClick => menuClick;
        internal float BuildingPlacement => buildingPlacement;
        internal float ConstructionComplete => constructionComplete;
        internal float LevelUpAndUnlock => levelUpAndUnlock;
        internal float ValleyWind => valleyWind;
    }
}
