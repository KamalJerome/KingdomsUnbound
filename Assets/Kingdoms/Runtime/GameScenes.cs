using UnityEngine.SceneManagement;

namespace Kingdoms
{
    static class GameScenes
    {
        public const string Kingdom = "StarterKingdom";
        public const string World = "WorldMap";

        public static void Open(string name)
        {
            if (SceneManager.GetActiveScene().name != name) SceneManager.LoadScene(name);
        }
    }
}
