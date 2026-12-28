using Triad.Core;
using UnityEngine;

namespace Triad.Game
{
    /// <summary>Inspector-editable balance sheet. Lives at Resources/TriadGameConfig.</summary>
    [CreateAssetMenu(menuName = "TRIAD/Game Config", fileName = "TriadGameConfig")]
    public sealed class GameConfigAsset : ScriptableObject
    {
        public const string ResourceName = "TriadGameConfig";

        [SerializeField] private GameConfig values = new GameConfig();

        public GameConfig Values
        {
            get { return values; }
        }

        public static GameConfig Load()
        {
            GameConfigAsset asset = Resources.Load<GameConfigAsset>(ResourceName);
            return asset != null ? asset.Values : new GameConfig();
        }
    }
}
