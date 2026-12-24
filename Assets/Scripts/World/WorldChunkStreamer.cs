using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MetroPolice.World
{
    /// <summary>
    /// Additively streams authored district scenes around the player.
    /// Each district scene must be added to Build Settings / Build Profiles.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WorldChunkStreamer : MonoBehaviour
    {
        [System.Serializable]
        public sealed class Chunk
        {
            public string sceneName;
            public Vector2 worldCenter;
        }

        [Header("References")]
        [SerializeField] private Transform player;
        [SerializeField] private List<Chunk> chunks = new List<Chunk>();

        [Header("Streaming")]
        [SerializeField, Min(1)] private int loadRadius = 1;
        [SerializeField, Min(0.25f)] private float refreshInterval = 1f;
        [SerializeField] private bool keepOneRingLoaded = true;

        private readonly HashSet<string> loaded = new HashSet<string>();
        private readonly HashSet<string> loading = new HashSet<string>();
        private readonly HashSet<string> unloading = new HashSet<string>();
        private float nextRefresh;

        private void Update()
        {
            if (player == null || Time.unscaledTime < nextRefresh) return;
            nextRefresh = Time.unscaledTime + refreshInterval;
            RefreshChunks();
        }

        public void RefreshChunks()
        {
            if (player == null) return;
            Vector2 playerPosition = new Vector2(player.position.x, player.position.z);
            HashSet<string> wanted = new HashSet<string>();

            foreach (Chunk chunk in chunks)
            {
                if (chunk == null || string.IsNullOrWhiteSpace(chunk.sceneName)) continue;
                Vector2 delta = chunk.worldCenter - playerPosition;
                float chunkDistance = Mathf.Max(Mathf.Abs(delta.x) / 320f,
                    Mathf.Abs(delta.y) / 260f);
                if (chunkDistance <= loadRadius + (keepOneRingLoaded ? 0.5f : 0f))
                    wanted.Add(chunk.sceneName);
            }

            foreach (string sceneName in wanted)
            {
                if (!loaded.Contains(sceneName) && !loading.Contains(sceneName))
                    StartCoroutine(LoadChunk(sceneName));
            }

            List<string> remove = new List<string>();
            foreach (string sceneName in loaded)
                if (!wanted.Contains(sceneName)) remove.Add(sceneName);
            foreach (string sceneName in remove)
                if (!unloading.Contains(sceneName)) StartCoroutine(UnloadChunk(sceneName));
        }

        private IEnumerator LoadChunk(string sceneName)
        {
            loading.Add(sceneName);
            Scene existing = SceneManager.GetSceneByName(sceneName);
            if (!existing.IsValid() || !existing.isLoaded)
            {
                AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
                if (operation == null)
                {
                    Debug.LogError("WorldChunkStreamer: Could not load scene '" + sceneName +
                        "'. Check the scene name and Build Settings.");
                    loading.Remove(sceneName);
                    yield break;
                }
                yield return operation;
            }
            loaded.Add(sceneName);
            loading.Remove(sceneName);
        }

        private IEnumerator UnloadChunk(string sceneName)
        {
            unloading.Add(sceneName);
            Scene scene = SceneManager.GetSceneByName(sceneName);
            if (scene.IsValid() && scene.isLoaded)
            {
                AsyncOperation operation = SceneManager.UnloadSceneAsync(scene);
                if (operation != null) yield return operation;
            }
            loaded.Remove(sceneName);
            unloading.Remove(sceneName);
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            loading.Clear();
            unloading.Clear();
        }
    }
}