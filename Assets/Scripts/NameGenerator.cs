using UnityEngine;
using System.Linq;
using System.Collections.Generic;

[DefaultExecutionOrder(-100)]
public class NameGenerator : MonoBehaviour
{
    public static NameGenerator Instance { get; private set; }

    [Header("Name Data Pools")]
    [SerializeField] private PrefixData[] prefixDataList;
    [SerializeField] private SuffixData[] suffixDataList;
    private Dictionary<string, string[]> _prefixLookup;
    private Dictionary<string, string[]> _suffixLookup;

    void Awake()
    {
        Instance = this;
        _prefixLookup = prefixDataList == null
            ? new Dictionary<string, string[]>()
            : prefixDataList.Where(data => data != null).ToDictionary(data => data.prefixFactorId, data => data.prefixes);
        _suffixLookup = suffixDataList == null
            ? new Dictionary<string, string[]>()
            : suffixDataList.Where(data => data != null).ToDictionary(data => data.suffixFactorId, data => data.suffixes);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public string GenerateName(string prefixFactorId, string suffixFactorId)
    {
        if (_prefixLookup == null || _suffixLookup == null ||
            !_prefixLookup.TryGetValue(prefixFactorId, out string[] prefixes) ||
            !_suffixLookup.TryGetValue(suffixFactorId, out string[] suffixes) ||
            prefixes == null || prefixes.Length == 0 || suffixes == null || suffixes.Length == 0)
        {
            Debug.LogWarning($"Factor ID '{prefixFactorId}' or '{suffixFactorId}' not found.");
            return null;
        }

        string prefix = prefixes[Random.Range(0, prefixes.Length)];
        string suffix = suffixes[Random.Range(0, suffixes.Length)];

        return prefix + suffix;
    }

    public string GenerateEnemyName()
    {
        if (prefixDataList != null && prefixDataList.Length > 0 &&
            suffixDataList != null && suffixDataList.Length > 0 &&
            prefixDataList[0] != null && suffixDataList[0] != null)
        {
            string generated = GenerateName(prefixDataList[0].prefixFactorId, suffixDataList[0].suffixFactorId);
            if (!string.IsNullOrWhiteSpace(generated))
                return generated.Trim();
        }

        string[] prefixes = { "Ash", "Bog", "Cinder", "Dread", "Gloom", "Moss", "Rumble", "Shadow" };
        string[] suffixes = { "fang", "maw", "scale", "spore", "stalker", "thorn", "whisker", "wing" };
        return prefixes[Random.Range(0, prefixes.Length)] + suffixes[Random.Range(0, suffixes.Length)];
    }
}
