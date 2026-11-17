using UnityEngine;

namespace BrickbreakerBase
{
    /// <summary>ISaveData backed by PlayerPrefs. Missing keys return the default, so a fresh install needs no setup.</summary>
    public class PlayerPrefsSaveData : ISaveData
    {
        /// <inheritdoc />
        public int GetInt(string key, int defaultValue) => PlayerPrefs.GetInt(key, defaultValue);

        /// <inheritdoc />
        public void SetInt(string key, int value) => PlayerPrefs.SetInt(key, value);

        /// <inheritdoc />
        public void Save() => PlayerPrefs.Save();
    }
}
