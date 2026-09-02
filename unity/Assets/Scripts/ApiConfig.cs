using UnityEngine;

namespace Inspection.AR
{
    public static class ApiConfig
    {
        private const string PlayerPrefsKey = "inspection.apiBaseUrl";
        private const string DefaultUrl = "http://192.168.1.100:8080";

        public static string BaseUrl
        {
            get => PlayerPrefs.GetString(PlayerPrefsKey, DefaultUrl).TrimEnd('/');
            set
            {
                string normalized = string.IsNullOrWhiteSpace(value) ? DefaultUrl : value.Trim().TrimEnd('/');
                PlayerPrefs.SetString(PlayerPrefsKey, normalized);
                PlayerPrefs.Save();
            }
        }
    }
}
