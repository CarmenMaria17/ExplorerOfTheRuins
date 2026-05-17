using UnityEngine;
using UnityEngine.SceneManagement;

namespace ExplorersOfTheRuins.Core
{
    // Singleton instance
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("Game State")]
        [SerializeField] private int currentLevel = 1;
        [SerializeField] private bool isPaused = false;

        [Header("Procedural Generation")]
        [Tooltip("Seed-ul folosit pentru generare procedurală. -1 = random la fiecare run.")]
        [SerializeField] private int worldSeed = -1;

        public int CurrentLevel => currentLevel;
        public bool IsPaused => isPaused;
        public int WorldSeed => worldSeed;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            InitializeSeed();
        }

        private void InitializeSeed()
        {
            if (worldSeed == -1)
            {
                worldSeed = Random.Range(0, int.MaxValue);
            }
            Debug.Log($"[GameManager] World Seed: {worldSeed}");
        }

        public void TogglePause()
        {
            isPaused = !isPaused;
            Time.timeScale = isPaused ? 0f : 1f;
            Cursor.lockState = isPaused ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = isPaused;

            // Aici vom trimite un event pentru UI-ul de pauză
            Debug.Log($"[GameManager] Paused: {isPaused}");
        }

   
        public void LoadLevel(int levelNumber)
        {
            currentLevel = levelNumber;
            Time.timeScale = 1f;
            isPaused = false;

            string sceneName = levelNumber switch
            {
                0 => "MainMenu",
                1 => "Level1_Desert",
                2 => "Level2_Corridors",
                3 => "Level3_Defense",
                4 => "Level4_Sanctuary",
                5 => "Level5_Escape",
                _ => "MainMenu"
            };

            SceneManager.LoadScene(sceneName);
        }

        public void RestartLevel()
        {
            LoadLevel(currentLevel);
        }

        public void QuitGame()
        {
            Debug.Log("[GameManager] Quitting...");
            #if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
            #else
            Application.Quit();
            #endif
        }
    }
}
