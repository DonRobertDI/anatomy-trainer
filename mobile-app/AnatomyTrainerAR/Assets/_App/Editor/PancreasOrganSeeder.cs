#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class PancreasOrganSeeder
{
    [MenuItem("Tools/Anatomy Trainer/Seed Pancreas Organ Data (Select OrganDataSO First)")]
    public static void SeedSelectedPancreasAsset()
    {
        var asset = Selection.activeObject as OrganDataSO;
        if (asset == null)
        {
            Debug.LogError("Select your OrganDataSO asset first (example: Organ_Pancreas).");
            return;
        }

        Undo.RecordObject(asset, "Seed Pancreas Organ Data");

        var so = new SerializedObject(asset);

        SetString(so, "_organId", "pancreas");
        SetString(so, "_displayName", "Pancreas");
        SetString(so, "_shortDescription", "Produces digestive enzymes and hormones that help regulate blood sugar.");
        SetString(so, "_overviewDescription",
            "The pancreas is a mixed gland located behind the stomach that performs both digestive and endocrine functions. " +
            "It produces digestive enzymes that help break down carbohydrates, proteins, and fats in the small intestine. " +
            "It also secretes hormones such as insulin and glucagon, which help regulate blood glucose levels. " +
            "Because of these functions, the pancreas plays an important role in both digestion and metabolic balance.");

        SetStringList(so, "_learningObjectives", new List<string>
        {
            "At the end of this lesson, the learner will be able to identify the anatomical location of the pancreas and describe its relationship to nearby digestive organs with at least 80% accuracy in a short quiz.",
            "At the end of this lesson, the learner will be able to distinguish the exocrine and endocrine functions of the pancreas and give at least one example of each.",
            "At the end of this lesson, the learner will be able to explain the roles of insulin and glucagon in blood glucose regulation with at least 80% accuracy.",
            "At the end of this lesson, the learner will be able to recognize at least two common pancreatic disorders and summarize their basic clinical significance.",
            "At the end of this lesson, the learner will be able to identify nursing considerations related to pancreatic dysfunction in a guided learning activity."
        });

        SetStringList(so, "_keyFunctions", new List<string>
        {
            "Produces digestive enzymes that help break down fats, proteins, and carbohydrates.",
            "Secretes bicarbonate-rich fluid that helps neutralize acidic chyme in the duodenum.",
            "Produces insulin to help lower blood glucose levels.",
            "Produces glucagon to help raise blood glucose levels.",
            "Supports both digestive function and metabolic regulation."
        });

        SetString(so, "_anatomyInfo",
            "The pancreas is an elongated gland located posterior to the stomach. " +
            "It is divided into the head, neck, body, and tail. " +
            "The head lies near the duodenum, while the tail extends toward the spleen.");

        SetString(so, "_nursingNotes",
            "Monitor signs of abnormal blood glucose, observe for abdominal pain, and watch for symptoms associated with inflammation or impaired digestion.");

        var dataProp = so.FindProperty("_data");
        if (dataProp == null)
        {
            Debug.LogError("Could not find _data on OrganDataSO. Check your OrganDataSO script.");
            return;
        }

        // Anatomy blocks
        SetStudyBlocks(dataProp, "anatomyBlocks", new List<(string heading, string body)>
        {
            (
                "Location and Structure",
                "The pancreas is located behind the stomach in the upper abdomen. It extends from the curve of the duodenum toward the spleen and is divided into the head, neck, body, and tail."
            ),
            (
                "Associated Ducts",
                "The main pancreatic duct carries pancreatic secretions toward the duodenum. In many individuals, it joins the common bile duct before entering the small intestine."
            ),
            (
                "Microscopic Anatomy",
                "The pancreas contains acinar cells that produce digestive enzymes and clusters of endocrine cells called the islets of Langerhans, which release hormones into the bloodstream."
            )
        });

        // Physiology blocks
        SetStudyBlocks(dataProp, "physiologyBlocks", new List<(string heading, string body)>
        {
            (
                "Exocrine Function",
                "The exocrine pancreas produces digestive enzymes such as amylase, lipase, and proteases. These enzymes are released into the duodenum to help digest food."
            ),
            (
                "Endocrine Function",
                "The endocrine pancreas releases hormones directly into the bloodstream. Insulin lowers blood glucose, while glucagon raises blood glucose."
            ),
            (
                "Role in Homeostasis",
                "The pancreas contributes to digestive efficiency and blood glucose balance. Its dual function makes it essential for both nutrient breakdown and metabolic control."
            )
        });

        // Common disorders blocks
        SetStudyBlocks(dataProp, "commonDisordersBlocks", new List<(string heading, string body)>
        {
            (
                "Pancreatitis",
                "Pancreatitis is inflammation of the pancreas. It may be acute or chronic and can interfere with normal digestive enzyme release, causing pain and digestive problems."
            ),
            (
                "Diabetes Mellitus",
                "Diabetes mellitus is associated with impaired insulin production or insulin use. Because the pancreas produces insulin, pancreatic endocrine dysfunction is closely related to this condition."
            ),
            (
                "Pancreatic Cancer",
                "Pancreatic cancer is a serious disorder that may remain unnoticed in its early stages. It can affect both digestive and endocrine pancreatic function."
            )
        });

        // Nursing lists
        SetStringListRelative(dataProp, "nursingAssessment", new List<string>
        {
            "Assess for abdominal pain, nausea, vomiting, and changes in appetite.",
            "Monitor blood glucose levels and watch for signs of hypo- or hyperglycemia.",
            "Observe for weight loss, steatorrhea, or other signs of malabsorption.",
            "Review history of alcohol use, gallbladder disease, or diabetes."
        });

        SetStringListRelative(dataProp, "nursingInterventions", new List<string>
        {
            "Monitor vital signs and pain status as indicated.",
            "Support dietary management and blood glucose monitoring when ordered.",
            "Encourage adherence to medications, insulin, or enzyme replacement if prescribed.",
            "Provide patient education on lifestyle changes and symptom monitoring."
        });

        SetStringListRelative(dataProp, "nursingNotes", new List<string>
        {
            "Pancreatic dysfunction may affect both digestion and glucose control.",
            "Patient education should include diet, symptom recognition, and medication compliance."
        });

        SetStringListRelative(dataProp, "nursingRedFlags", new List<string>
        {
            "Severe abdominal pain radiating to the back",
            "Persistent vomiting",
            "Signs of uncontrolled blood glucose",
            "Jaundice or unexplained weight loss"
        });

        // Glossary
        SetGlossary(dataProp, "glossary", new List<(string term, string definition)>
        {
            ("Insulin", "A hormone produced by the pancreas that helps lower blood glucose levels."),
            ("Glucagon", "A hormone produced by the pancreas that helps raise blood glucose levels."),
            ("Islets of Langerhans", "Clusters of endocrine cells in the pancreas that secrete hormones."),
            ("Amylase", "A digestive enzyme that helps break down carbohydrates."),
            ("Lipase", "A digestive enzyme that helps break down fats."),
            ("Pancreatitis", "Inflammation of the pancreas.")
        });

        // References
        SetStringListRelative(dataProp, "referencesApa", new List<string>
        {
            "Tortora, G. J., & Derrickson, B. (2017). Principles of anatomy and physiology. Wiley.",
            "Marieb, E. N., & Hoehn, K. (2019). Human anatomy & physiology. Pearson.",
            "Lewis, S. L., Bucher, L., Heitkemper, M. M., Harding, M., Kwong, J., & Roberts, D. (2020). Medical-surgical nursing. Elsevier."
        });

        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(asset);
        AssetDatabase.SaveAssets();

        Debug.Log("✅ Pancreas OrganDataSO seeded successfully.");
        Debug.Log("Reminder: assign pancreas icon, OrganPrefab, and DissectedPrefab manually in the Inspector.");
    }

    private static void SetString(SerializedObject so, string propertyName, string value)
    {
        var prop = so.FindProperty(propertyName);
        if (prop != null)
            prop.stringValue = value;
        else
            Debug.LogWarning($"Property not found: {propertyName}");
    }

    private static void SetStringList(SerializedObject so, string propertyName, List<string> values)
    {
        var prop = so.FindProperty(propertyName);
        if (prop == null)
        {
            Debug.LogWarning($"List property not found: {propertyName}");
            return;
        }

        prop.ClearArray();
        for (int i = 0; i < values.Count; i++)
        {
            prop.InsertArrayElementAtIndex(i);
            prop.GetArrayElementAtIndex(i).stringValue = values[i];
        }
    }

    private static void SetStringListRelative(SerializedProperty parent, string relativeName, List<string> values)
    {
        var prop = parent.FindPropertyRelative(relativeName);
        if (prop == null)
        {
            Debug.LogWarning($"Relative list property not found: {relativeName}");
            return;
        }

        prop.ClearArray();
        for (int i = 0; i < values.Count; i++)
        {
            prop.InsertArrayElementAtIndex(i);
            prop.GetArrayElementAtIndex(i).stringValue = values[i];
        }
    }

    private static void SetStudyBlocks(SerializedProperty parent, string relativeName, List<(string heading, string body)> blocks)
    {
        var prop = parent.FindPropertyRelative(relativeName);
        if (prop == null)
        {
            Debug.LogWarning($"Study block list not found: {relativeName}");
            return;
        }

        prop.ClearArray();

        for (int i = 0; i < blocks.Count; i++)
        {
            prop.InsertArrayElementAtIndex(i);
            var element = prop.GetArrayElementAtIndex(i);

            var headingProp = element.FindPropertyRelative("heading");
            var bodyProp = element.FindPropertyRelative("body");

            if (headingProp != null) headingProp.stringValue = blocks[i].heading;
            if (bodyProp != null) bodyProp.stringValue = blocks[i].body;
        }
    }

    private static void SetGlossary(SerializedProperty parent, string relativeName, List<(string term, string definition)> glossary)
    {
        var prop = parent.FindPropertyRelative(relativeName);
        if (prop == null)
        {
            Debug.LogWarning($"Glossary list not found: {relativeName}");
            return;
        }

        prop.ClearArray();

        for (int i = 0; i < glossary.Count; i++)
        {
            prop.InsertArrayElementAtIndex(i);
            var element = prop.GetArrayElementAtIndex(i);

            var termProp = element.FindPropertyRelative("term");
            var defProp = element.FindPropertyRelative("definition");

            if (termProp != null) termProp.stringValue = glossary[i].term;
            if (defProp != null) defProp.stringValue = glossary[i].definition;
        }
    }
}
#endif