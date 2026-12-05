using UnityEngine;
using static Kingdoms.SceneMenuUI;

namespace Kingdoms
{
    public sealed class WorldMap : MonoBehaviour
    {
        [SerializeField] KingdomCatalog catalog;
        public void Configure(KingdomCatalog data) => catalog = data;

        void Start()
        {
            var root = (RectTransform)transform;
            var background = Rect(root, "World Backdrop", new(.5f, .5f), Vector2.zero, Vector2.zero);
            background.anchorMin = Vector2.zero;
            background.anchorMax = Vector2.one;
            background.offsetMin = background.offsetMax = Vector2.zero;
            Surface(background, Dark);
            var button = Rect(root, "Kingdom", new(1, 0), new(-51, 49), new(54, 54));
            Button(button, () => GameScenes.Open(GameScenes.Kingdom), Wine);
            Art(Rect(button, "Crown", new(.5f, .5f), Vector2.zero, new(38, 38)), catalog.crownEmblem, Gold);
            Surface(Rect(button, "Gold Rule", new(.5f, 0), new(0, .5f), new(52, 1)), Gold);
        }
    }
}
