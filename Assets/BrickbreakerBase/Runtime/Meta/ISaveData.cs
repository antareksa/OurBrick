namespace BrickbreakerBase
{
    /// <summary>
    /// Minimal key/value save storage for meta-progression (Story 005). PlayerPrefs today;
    /// a file-based save can replace it later without touching the callers.
    /// </summary>
    public interface ISaveData
    {
        /// <summary>The saved int for the key, or defaultValue when nothing was saved yet.</summary>
        int GetInt(string key, int defaultValue);

        /// <summary>Stores an int; call Save to make it durable.</summary>
        void SetInt(string key, int value);

        /// <summary>Flushes pending writes to disk.</summary>
        void Save();
    }
}
