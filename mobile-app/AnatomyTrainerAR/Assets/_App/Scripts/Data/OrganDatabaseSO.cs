using System;
using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(menuName = "AnatomyTrainer/Organ Database", fileName = "DB_Organs")]
public class OrganDatabaseSO : ScriptableObject
{
    public List<OrganDataSO> organs = new List<OrganDataSO>();

    public IReadOnlyList<OrganDataSO> AllOrgans => organs;

    public OrganDataSO FindById(string organId)
    {
        if (string.IsNullOrWhiteSpace(organId))
            return null;

        for (int i = 0; i < organs.Count; i++)
        {
            var o = organs[i];
            if (o == null)
                continue;

            if (string.Equals(o.OrganId, organId, StringComparison.OrdinalIgnoreCase))
                return o;
        }

        return null;
    }
}