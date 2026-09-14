using UnityEngine;

[CreateAssetMenu(fileName = "PrefixData", menuName = "Name Generator/PrefixData")]
public class PrefixData : ScriptableObject
{
    [Header("Prefixes")]
    [Tooltip("Factor ID key for the prefix list.")]
    public string prefixFactorId;
    public  string[] prefixes;
}
