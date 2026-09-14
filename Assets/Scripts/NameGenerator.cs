using UnityEngine;
using System.Linq;
using System.Collections.Generic;

public class NameGenerator : MonoBehaviour
{
    [Header("Name Data Pools")]
    [SerializeField] private PrefixData[] prefixDataList;
    [SerializeField] private SuffixData[] suffixDataList;
    private Dictionary<string, string[]> _prefixLookup;
    private Dictionary<string, string[]> _suffixLookup;

    void Awake()
    {
        _prefixLookup = prefixDataList.ToDictionary(data => data.prefixFactorId, data => data.prefixes);
        _suffixLookup = suffixDataList.ToDictionary(data => data.suffixFactorId, data => data.suffixes);
    }

    // Start() is intirely for testing purposes, when we have enemmies and other things that need names, we can remove lines 21-37.
    // Just to show you it works :)
    void Start()
    {
        if (prefixDataList == null || suffixDataList == null ||
            prefixDataList.Length == 0 || suffixDataList.Length == 0)
        {
            Debug.LogWarning("[NameGenerator] Missing prefix or suffix data.");
            return;
        }

        string generatedName = GenerateName(prefixDataList[0].prefixFactorId, suffixDataList[0].suffixFactorId);

        if (!string.IsNullOrEmpty(generatedName))
        {
            Debug.Log($"[NameGenerator] Startup generated name: {generatedName}");
        }
    }

    // Update is called once per frame
    public string GenerateName(string prefixFactorId, string suffixFactorId)
    {
        if (!_prefixLookup.TryGetValue(prefixFactorId, out string[] prefixes) || 
            !_suffixLookup.TryGetValue(suffixFactorId, out string[] suffixes))
        {
            Debug.LogWarning($"Factor ID '{prefixFactorId}' or '{suffixFactorId}' not found.");
            return null;
        }

        string prefix = prefixes[Random.Range(0, prefixes.Length)];
        string suffix = suffixes[Random.Range(0, suffixes.Length)];

        return prefix + suffix;
    }
}
