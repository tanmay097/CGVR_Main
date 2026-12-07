using System.Collections.Generic;
using UnityEngine;

namespace AlgoXR.Core
{
    /// <summary>Ordered list of all algorithms shown in the menus.</summary>
    [CreateAssetMenu(menuName = "AlgoXR/Algorithm Catalog", fileName = "AlgorithmCatalog")]
    public sealed class AlgorithmCatalog : ScriptableObject
    {
        public List<AlgorithmInfo> algorithms = new List<AlgorithmInfo>();

        public AlgorithmInfo Find(string id)
        {
            foreach (AlgorithmInfo info in algorithms)
            {
                if (info != null && info.algorithmId == id)
                {
                    return info;
                }
            }
            return null;
        }

        public int IndexOf(string id)
        {
            for (int i = 0; i < algorithms.Count; i++)
            {
                if (algorithms[i] != null && algorithms[i].algorithmId == id)
                {
                    return i;
                }
            }
            return -1;
        }
    }
}
