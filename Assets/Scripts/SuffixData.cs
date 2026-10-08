using UnityEngine;

[CreateAssetMenu(fileName = "SuffixData", menuName = "Name Generator/SuffixData")]
public class SuffixData : ScriptableObject
{
    [Header("Suffixes")]
    [Tooltip("Factor ID key for the suffix list.")]
    public string suffixFactorId;
    public  string[] suffixes;
}
