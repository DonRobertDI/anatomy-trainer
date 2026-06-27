#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class OrganFullStudySeeder
{
    [MenuItem("Tools/Anatomy Trainer/Seed Full Study Content (Selected OrganDataSO Assets)")]
    public static void SeedSelectedOrgans()
    {
        var selected = Selection.objects;
        if (selected == null || selected.Length == 0)
        {
            Debug.LogError("Select one or more OrganDataSO assets first.");
            return;
        }

        int seeded = 0;

        foreach (var obj in selected)
        {
            if (obj is not ScriptableObject asset || asset.GetType().Name != "OrganDataSO")
                continue;

            string organId = GetString(new SerializedObject(asset), "_organId");
            if (string.IsNullOrWhiteSpace(organId))
            {
                Debug.LogWarning($"Skipped {asset.name}: organId is empty.");
                continue;
            }

            OrganSeedData data = BuildSeedData(organId.Trim().ToLowerInvariant());
            if (data == null)
            {
                Debug.LogWarning($"No seed data found for organId '{organId}' in asset '{asset.name}'.");
                continue;
            }

            ApplySeed(asset, data);
            seeded++;
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log($"✅ Seeded full study content for {seeded} OrganDataSO asset(s).");
    }

    private static void ApplySeed(ScriptableObject asset, OrganSeedData data)
    {
        var so = new SerializedObject(asset);

        SetString(so, "_displayName", data.displayName);
        SetString(so, "_shortDescription", data.shortDescription);
        SetString(so, "_overviewDescription", data.overviewDescription);

        SetStringList(so, "_learningObjectives", data.learningObjectives);
        SetStringList(so, "_keyFunctions", data.keyFunctions);
        SetString(so, "_anatomyInfo", data.anatomyInfo);
        SetString(so, "_nursingNotes", data.nursingNotes);

        SerializedProperty dataProp = so.FindProperty("_data");
        if (dataProp == null)
        {
            Debug.LogError($"Could not find _data on {asset.name}");
            return;
        }

        SetStudyBlockList(dataProp, "anatomyBlocks", data.anatomyBlocks);
        SetStudyBlockList(dataProp, "physiologyBlocks", data.physiologyBlocks);
        SetStudyBlockList(dataProp, "anatomyInfo", data.anatomyBlocks);

        SetStringList(dataProp, "nursingAssessment", data.nursingAssessment);
        SetStringList(dataProp, "nursingInterventions", data.nursingInterventions);
        SetStringList(dataProp, "nursingNotes", data.nursingNotesList);
        SetStringList(dataProp, "nursingRedFlags", data.nursingRedFlags);
        SetStringList(dataProp, "referencesApa", data.referencesApa);

        SetStudyBlockList(dataProp, "commonDisordersBlocks", data.commonDisordersBlocks);
        SetGlossaryList(dataProp, "glossary", data.glossary);

        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(asset);

        Debug.Log($"Seeded {asset.name} ({data.organId})");
    }

    private static string GetString(SerializedObject so, string propName)
    {
        SerializedProperty p = so.FindProperty(propName);
        return p != null ? p.stringValue : "";
    }

    private static void SetString(SerializedObject so, string propName, string value)
    {
        SerializedProperty p = so.FindProperty(propName);
        if (p != null) p.stringValue = value ?? "";
    }

    private static void SetString(SerializedProperty parent, string propName, string value)
    {
        SerializedProperty p = parent.FindPropertyRelative(propName);
        if (p != null) p.stringValue = value ?? "";
    }

    private static void SetStringList(SerializedObject so, string propName, List<string> values)
    {
        SerializedProperty arr = so.FindProperty(propName);
        SetStringArrayInternal(arr, values);
    }

    private static void SetStringList(SerializedProperty parent, string propName, List<string> values)
    {
        SerializedProperty arr = parent.FindPropertyRelative(propName);
        SetStringArrayInternal(arr, values);
    }

    private static void SetStringArrayInternal(SerializedProperty arr, List<string> values)
    {
        if (arr == null || !arr.isArray) return;

        arr.ClearArray();
        if (values == null) return;

        for (int i = 0; i < values.Count; i++)
        {
            arr.InsertArrayElementAtIndex(i);
            arr.GetArrayElementAtIndex(i).stringValue = values[i] ?? "";
        }
    }

    private static void SetStudyBlockList(SerializedProperty parent, string propName, List<BlockSeed> blocks)
    {
        SerializedProperty arr = parent.FindPropertyRelative(propName);
        if (arr == null || !arr.isArray) return;

        arr.ClearArray();
        if (blocks == null) return;

        for (int i = 0; i < blocks.Count; i++)
        {
            arr.InsertArrayElementAtIndex(i);
            SerializedProperty el = arr.GetArrayElementAtIndex(i);

            SetString(el, "heading", blocks[i].heading);
            SetString(el, "body", blocks[i].body);

            SerializedProperty tagsProp = el.FindPropertyRelative("tags");
            SetStringArrayInternal(tagsProp, blocks[i].tags);
        }
    }

    private static void SetGlossaryList(SerializedProperty parent, string propName, List<GlossarySeed> glossary)
    {
        SerializedProperty arr = parent.FindPropertyRelative(propName);
        if (arr == null || !arr.isArray) return;

        arr.ClearArray();
        if (glossary == null) return;

        for (int i = 0; i < glossary.Count; i++)
        {
            arr.InsertArrayElementAtIndex(i);
            SerializedProperty el = arr.GetArrayElementAtIndex(i);

            SetString(el, "term", glossary[i].term);
            SetString(el, "definition", glossary[i].definition);
        }
    }

    private static OrganSeedData BuildSeedData(string organId)
    {
        return organId switch
        {
            "heart" => Heart(),
            "lungs" => Lungs(),
            "kidney" => Kidney(),
            "liver" => Liver(),
            "stomach" => Stomach(),
            "intestine" => Intestine(),
            "pancreas" => Pancreas(),
            _ => null
        };
    }

    private static OrganSeedData Heart()
    {
        return new OrganSeedData
        {
            organId = "heart",
            displayName = "Heart",
            shortDescription = "A muscular organ that pumps blood throughout the body.",
            overviewDescription = "The heart is a hollow muscular organ located in the thoracic cavity between the lungs. Its main function is to pump blood throughout the body. It supports pulmonary circulation, which carries blood to the lungs for oxygenation, and systemic circulation, which delivers oxygen-rich blood to body tissues.",
            learningObjectives = new List<string>
            {
                "At the end of this lesson, the learner will be able to identify the four chambers of the heart and state their basic functions with at least 80% accuracy in a short quiz.",
                "At the end of this lesson, the learner will be able to distinguish the flow of oxygenated and deoxygenated blood through the heart and major blood vessels with at least 80% accuracy in a post-lesson activity.",
                "At the end of this lesson, the learner will be able to describe the role of the major heart valves in maintaining one-way blood flow using correct anatomical terms.",
                "At the end of this lesson, the learner will be able to explain the importance of the heart in systemic and pulmonary circulation and relate this to basic nursing assessment findings."
            },
            keyFunctions = new List<string>
            {
                "Pumps deoxygenated blood to the lungs for oxygenation",
                "Pumps oxygenated blood to the body through systemic circulation",
                "Maintains blood pressure and continuous blood flow",
                "Supports oxygen and nutrient delivery to tissues"
            },
            anatomyInfo = "The heart has four chambers: right atrium, right ventricle, left atrium, and left ventricle. It contains valves that maintain one-way blood flow and is connected to major blood vessels such as the vena cavae, pulmonary artery, pulmonary veins, and aorta.",
            nursingNotes = "Assess heart rate, rhythm, blood pressure, chest pain, dyspnea, and peripheral perfusion.",

            anatomyBlocks = new List<BlockSeed>
            {
                B("Chambers of the Heart", "The heart has four chambers: the right atrium, right ventricle, left atrium, and left ventricle. The atria receive blood, while the ventricles pump blood out of the heart."),
                B("Major Valves", "The tricuspid valve lies between the right atrium and right ventricle, while the mitral valve lies between the left atrium and left ventricle. The pulmonary and aortic valves regulate blood flow out of the ventricles."),
                B("Major Blood Vessels", "The superior and inferior vena cava return deoxygenated blood from the body to the right atrium. The pulmonary artery carries blood to the lungs, the pulmonary veins return oxygenated blood to the left atrium, and the aorta distributes oxygenated blood to the body.")
            },
            physiologyBlocks = new List<BlockSeed>
            {
                B("Blood Flow Through the Heart", "Deoxygenated blood enters the right atrium, flows into the right ventricle, and is pumped to the lungs through the pulmonary artery. Oxygenated blood returns from the lungs to the left atrium, moves into the left ventricle, and is pumped to the body through the aorta."),
                B("Cardiac Cycle", "The cardiac cycle includes contraction and relaxation phases that allow the heart to fill with blood and then pump it out efficiently."),
                B("One-Way Blood Flow", "Heart valves open and close in response to pressure changes. Their function is to prevent the backflow of blood and maintain efficient circulation.")
            },
            nursingAssessment = new List<string>
            {
                "Assess heart rate and rhythm",
                "Monitor blood pressure and peripheral pulses",
                "Observe for chest pain, dyspnea, and fatigue",
                "Assess skin color, capillary refill, and signs of poor perfusion"
            },
            nursingInterventions = new List<string>
            {
                "Promote rest and reduce factors that increase cardiac workload",
                "Monitor vital signs regularly",
                "Administer prescribed medications as ordered",
                "Educate the patient on heart-healthy lifestyle practices"
            },
            nursingNotesList = new List<string>
            {
                "Document abnormal heart sounds or rhythm changes",
                "Report worsening chest pain or shortness of breath promptly"
            },
            nursingRedFlags = new List<string>
            {
                "Chest pain",
                "Shortness of breath",
                "Irregular pulse",
                "Cyanosis or poor perfusion",
                "Sudden drop in blood pressure"
            },
            commonDisordersBlocks = new List<BlockSeed>
            {
                B("Hypertension", "Hypertension is a condition in which blood pressure remains consistently elevated. Over time, it increases the workload of the heart and may contribute to heart failure, stroke, and kidney damage."),
                B("Coronary Artery Disease", "Coronary artery disease occurs when the coronary arteries narrow due to plaque buildup. This reduces blood flow to the myocardium and may lead to chest pain or myocardial infarction."),
                B("Heart Failure", "Heart failure happens when the heart cannot pump enough blood to meet the body's needs. Common signs include fatigue, shortness of breath, and fluid retention.")
            },
            glossary = new List<GlossarySeed>
            {
                G("Myocardium", "The muscular middle layer of the heart responsible for contraction."),
                G("Cardiac Output", "The amount of blood pumped by the heart in one minute."),
                G("Coronary Arteries", "Blood vessels that supply oxygenated blood to the heart muscle."),
                G("Systole", "The phase of the cardiac cycle when the ventricles contract."),
                G("Diastole", "The phase of the cardiac cycle when the heart chambers relax and fill with blood.")
            },
            referencesApa = DefaultReferences()
        };
    }

    private static OrganSeedData Lungs()
    {
        return new OrganSeedData
        {
            organId = "lungs",
            displayName = "Lungs",
            shortDescription = "Pair of respiratory organs responsible for gas exchange.",
            overviewDescription = "The lungs are paired organs in the thoracic cavity responsible for gas exchange. They bring oxygen into the body and remove carbon dioxide through ventilation and diffusion in the alveoli.",
            learningObjectives = new List<string>
            {
                "At the end of this lesson, the learner will be able to identify the major structures of the lungs and airways with at least 80% accuracy in a short quiz.",
                "At the end of this lesson, the learner will be able to explain the basic process of ventilation and gas exchange using correct anatomical terms.",
                "At the end of this lesson, the learner will be able to distinguish inhalation from exhalation and relate these processes to normal respiratory function.",
                "At the end of this lesson, the learner will be able to recognize common respiratory assessment findings associated with altered lung function."
            },
            keyFunctions = new List<string>
            {
                "Facilitates oxygen intake",
                "Removes carbon dioxide from the body",
                "Supports acid-base balance through respiration",
                "Works with the diaphragm and chest wall during breathing"
            },
            anatomyInfo = "The lungs are divided into lobes and connected to the trachea through the bronchi. The smaller bronchioles end in alveoli, where gas exchange occurs.",
            nursingNotes = "Assess respiratory rate, depth, breath sounds, oxygen saturation, and signs of respiratory distress.",

            anatomyBlocks = new List<BlockSeed>
            {
                B("Major Structures", "The respiratory tract includes the trachea, bronchi, bronchioles, and alveoli. The right lung has three lobes, while the left lung has two lobes."),
                B("Alveoli", "Alveoli are tiny air sacs where oxygen diffuses into the blood and carbon dioxide diffuses out."),
                B("Pleura", "The lungs are surrounded by a double-layered membrane called the pleura, which reduces friction during breathing.")
            },
            physiologyBlocks = new List<BlockSeed>
            {
                B("Ventilation", "Ventilation is the movement of air into and out of the lungs during inhalation and exhalation."),
                B("Gas Exchange", "Gas exchange occurs in the alveoli where oxygen enters the capillaries and carbon dioxide leaves the blood."),
                B("Role of the Diaphragm", "The diaphragm contracts during inhalation, increasing thoracic volume and helping air move into the lungs.")
            },
            nursingAssessment = new List<string>
            {
                "Assess respiratory rate and pattern",
                "Observe chest expansion and work of breathing",
                "Monitor oxygen saturation",
                "Auscultate breath sounds"
            },
            nursingInterventions = new List<string>
            {
                "Position the patient to ease breathing",
                "Encourage deep breathing and coughing exercises",
                "Administer oxygen as prescribed",
                "Monitor for worsening respiratory distress"
            },
            nursingNotesList = new List<string>
            {
                "Note abnormal breath sounds such as wheezes or crackles",
                "Watch for cyanosis and reduced oxygen saturation"
            },
            nursingRedFlags = new List<string>
            {
                "Severe shortness of breath",
                "Cyanosis",
                "Low oxygen saturation",
                "Use of accessory muscles",
                "Absent or diminished breath sounds"
            },
            commonDisordersBlocks = new List<BlockSeed>
            {
                B("Asthma", "Asthma is a chronic inflammatory disorder of the airways characterized by bronchoconstriction, wheezing, coughing, and shortness of breath."),
                B("Pneumonia", "Pneumonia is an infection of the lung tissue that causes inflammation of the alveoli, which may fill with fluid or pus and impair gas exchange."),
                B("Chronic Obstructive Pulmonary Disease", "COPD is a progressive respiratory disease that limits airflow and commonly includes emphysema and chronic bronchitis.")
            },
            glossary = new List<GlossarySeed>
            {
                G("Alveoli", "Tiny air sacs in the lungs where gas exchange takes place."),
                G("Bronchi", "The two main branches of the trachea that lead into the lungs."),
                G("Pleura", "The double-layered membrane surrounding the lungs."),
                G("Ventilation", "The movement of air into and out of the lungs."),
                G("Respiration", "The process of gas exchange involving oxygen intake and carbon dioxide removal.")
            },
            referencesApa = DefaultReferences()
        };
    }

    private static OrganSeedData Kidney()
    {
        return new OrganSeedData
        {
            organId = "kidney",
            displayName = "Kidney",
            shortDescription = "Bean-shaped organ that filters blood and forms urine.",
            overviewDescription = "The kidneys are paired organs that filter blood, remove waste products, regulate fluid and electrolyte balance, and help maintain blood pressure and acid-base balance.",
            learningObjectives = new List<string>
            {
                "At the end of this lesson, the learner will be able to identify the basic structures of the kidney and nephron with at least 80% accuracy in a short quiz.",
                "At the end of this lesson, the learner will be able to explain the processes of filtration, reabsorption, and urine formation using correct terms.",
                "At the end of this lesson, the learner will be able to relate kidney function to fluid, electrolyte, and waste regulation in the body.",
                "At the end of this lesson, the learner will be able to recognize common assessment findings associated with impaired kidney function."
            },
            keyFunctions = new List<string>
            {
                "Filters blood and removes waste",
                "Forms urine",
                "Regulates fluid and electrolyte balance",
                "Helps maintain blood pressure"
            },
            anatomyInfo = "Each kidney contains an outer cortex and inner medulla. The nephron is the functional unit responsible for filtration and urine formation.",
            nursingNotes = "Assess urine output, edema, blood pressure, and laboratory indicators of renal function.",

            anatomyBlocks = new List<BlockSeed>
            {
                B("Gross Structure", "The kidneys are bean-shaped organs located in the posterior abdominal region. Each kidney contains a cortex, medulla, and renal pelvis."),
                B("Nephron", "The nephron is the functional unit of the kidney and includes the glomerulus, Bowman's capsule, tubules, and collecting duct."),
                B("Urinary Outflow", "Urine formed in the kidneys passes through the ureters to the bladder for storage before elimination.")
            },
            physiologyBlocks = new List<BlockSeed>
            {
                B("Filtration", "Blood enters the glomerulus, where water and small solutes are filtered into the nephron."),
                B("Reabsorption", "Useful substances such as water, glucose, and electrolytes are reabsorbed back into the bloodstream."),
                B("Urine Formation", "After filtration and reabsorption, remaining waste products form urine for elimination.")
            },
            nursingAssessment = new List<string>
            {
                "Monitor urine output and characteristics",
                "Assess edema and fluid balance",
                "Check blood pressure regularly",
                "Observe for signs of electrolyte imbalance"
            },
            nursingInterventions = new List<string>
            {
                "Maintain accurate intake and output records",
                "Encourage prescribed fluid management",
                "Monitor laboratory results",
                "Report reduced urine output promptly"
            },
            nursingNotesList = new List<string>
            {
                "Kidney dysfunction may alter fluid, electrolyte, and acid-base balance",
                "Early recognition of decreased urine output is important"
            },
            nursingRedFlags = new List<string>
            {
                "Oliguria",
                "Hematuria",
                "Severe edema",
                "Hypertension",
                "Sudden change in mental status with renal dysfunction"
            },
            commonDisordersBlocks = new List<BlockSeed>
            {
                B("Acute Kidney Injury", "Acute kidney injury is a sudden decline in kidney function that reduces the kidneys' ability to filter waste products and maintain fluid and electrolyte balance."),
                B("Chronic Kidney Disease", "Chronic kidney disease is a gradual loss of kidney function over time. It may lead to waste buildup, anemia, hypertension, and eventually kidney failure."),
                B("Kidney Stones", "Kidney stones are hard mineral deposits that form in the urinary tract and may cause severe flank pain, hematuria, and urinary obstruction.")
            },
            glossary = new List<GlossarySeed>
            {
                G("Nephron", "The functional unit of the kidney responsible for filtering blood and forming urine."),
                G("Glomerulus", "A network of capillaries in the nephron where blood filtration begins."),
                G("Filtration", "The process of removing water and small solutes from the blood into the nephron."),
                G("Reabsorption", "The movement of needed substances from the filtrate back into the blood."),
                G("Urine", "The liquid waste product formed by the kidneys.")
            },
            referencesApa = DefaultReferences()
        };
    }

    private static OrganSeedData Liver()
    {
        return new OrganSeedData
        {
            organId = "liver",
            displayName = "Liver",
            shortDescription = "Large organ involved in metabolism, detoxification, and bile production.",
            overviewDescription = "The liver is a large glandular organ that performs many essential functions, including metabolism of nutrients, detoxification of harmful substances, bile production, and storage of glycogen and vitamins.",
            learningObjectives = new List<string>
            {
                "At the end of this lesson, the learner will be able to identify the major functions of the liver with at least 80% accuracy in a short quiz.",
                "At the end of this lesson, the learner will be able to explain the role of the liver in metabolism, detoxification, and bile production using correct terminology.",
                "At the end of this lesson, the learner will be able to relate liver dysfunction to common clinical manifestations such as jaundice and edema.",
                "At the end of this lesson, the learner will be able to recognize priority nursing observations related to impaired liver function."
            },
            keyFunctions = new List<string>
            {
                "Metabolizes nutrients",
                "Detoxifies harmful substances",
                "Produces bile for fat digestion",
                "Stores glycogen, vitamins, and minerals"
            },
            anatomyInfo = "The liver is located in the right upper quadrant of the abdomen and is supplied by the hepatic artery and portal vein.",
            nursingNotes = "Assess jaundice, abdominal distention, nutrition, bleeding tendency, and mental status changes.",

            anatomyBlocks = new List<BlockSeed>
            {
                B("Location and Structure", "The liver is located in the right upper quadrant of the abdomen. It is one of the largest organs in the body."),
                B("Blood Supply", "The liver receives oxygenated blood from the hepatic artery and nutrient-rich blood from the portal vein."),
                B("Bile Flow", "The liver produces bile, which is transported through bile ducts to aid digestion.")
            },
            physiologyBlocks = new List<BlockSeed>
            {
                B("Metabolism", "The liver processes carbohydrates, proteins, and fats and helps regulate nutrient levels in the blood."),
                B("Detoxification", "The liver helps break down and remove toxins, drugs, and metabolic waste products."),
                B("Bile Production", "Bile produced by the liver helps emulsify fats and supports digestion in the small intestine.")
            },
            nursingAssessment = new List<string>
            {
                "Assess for jaundice and abdominal swelling",
                "Monitor nutritional status",
                "Observe for bleeding tendencies",
                "Assess mental status for signs of hepatic encephalopathy"
            },
            nursingInterventions = new List<string>
            {
                "Promote adequate nutrition as tolerated",
                "Monitor laboratory values related to liver function",
                "Observe for worsening jaundice or ascites",
                "Educate about avoiding hepatotoxic substances"
            },
            nursingNotesList = new List<string>
            {
                "Liver dysfunction may affect clotting, metabolism, and mental status",
                "Careful observation is needed for fluid retention and jaundice"
            },
            nursingRedFlags = new List<string>
            {
                "Jaundice",
                "Ascites",
                "Bleeding",
                "Confusion",
                "Severe right upper quadrant pain"
            },
            commonDisordersBlocks = new List<BlockSeed>
            {
                B("Hepatitis", "Hepatitis is inflammation of the liver caused by viral infection, alcohol use, toxins, or autoimmune disease."),
                B("Cirrhosis", "Cirrhosis is the progressive scarring of liver tissue that interferes with blood flow and normal liver function."),
                B("Fatty Liver Disease", "Fatty liver disease occurs when excess fat accumulates in liver cells and may be associated with obesity, diabetes, or alcohol use.")
            },
            glossary = new List<GlossarySeed>
            {
                G("Hepatocyte", "The main functional cell of the liver."),
                G("Bile", "A digestive fluid produced by the liver that helps break down fats."),
                G("Portal Vein", "A vein that carries nutrient-rich blood from the digestive organs to the liver."),
                G("Detoxification", "The process by which the liver neutralizes and removes harmful substances."),
                G("Cirrhosis", "Permanent scarring of the liver that reduces its ability to function properly.")
            },
            referencesApa = DefaultReferences()
        };
    }

    private static OrganSeedData Stomach()
    {
        return new OrganSeedData
        {
            organId = "stomach",
            displayName = "Stomach",
            shortDescription = "A muscular digestive organ that stores and breaks down food.",
            overviewDescription = "The stomach is a muscular hollow organ that stores food, mixes it with gastric secretions, and begins the digestion of proteins before the contents move into the small intestine.",
            learningObjectives = new List<string>
            {
                "At the end of this lesson, the learner will be able to identify the basic structure and function of the stomach with at least 80% accuracy in a short quiz.",
                "At the end of this lesson, the learner will be able to explain how the stomach contributes to mechanical and chemical digestion using correct terms.",
                "At the end of this lesson, the learner will be able to distinguish the role of gastric acid, enzymes, and motility in digestion.",
                "At the end of this lesson, the learner will be able to recognize common assessment findings associated with altered stomach function."
            },
            keyFunctions = new List<string>
            {
                "Stores food temporarily",
                "Mixes food with gastric secretions",
                "Begins protein digestion",
                "Moves chyme into the small intestine"
            },
            anatomyInfo = "The stomach lies between the esophagus and small intestine and contains regions such as the fundus, body, and pylorus.",
            nursingNotes = "Assess abdominal pain, nausea, vomiting, appetite, and signs of gastrointestinal bleeding.",

            anatomyBlocks = new List<BlockSeed>
            {
                B("Main Regions", "The stomach includes the cardia, fundus, body, and pylorus."),
                B("Stomach Wall", "The stomach wall contains layers of muscle and a mucosal lining that protects against acid."),
                B("Connection to Other Organs", "The stomach receives food from the esophagus and empties chyme into the duodenum.")
            },
            physiologyBlocks = new List<BlockSeed>
            {
                B("Mechanical Digestion", "The stomach churns food through muscular contractions."),
                B("Chemical Digestion", "Gastric acid and enzymes such as pepsin begin the digestion of proteins."),
                B("Formation of Chyme", "Food mixes with gastric secretions to form chyme, which moves into the small intestine.")
            },
            nursingAssessment = new List<string>
            {
                "Assess for abdominal discomfort",
                "Observe for nausea and vomiting",
                "Monitor appetite and oral intake",
                "Check for signs of bleeding such as dark vomitus or stool"
            },
            nursingInterventions = new List<string>
            {
                "Promote dietary modifications as appropriate",
                "Monitor hydration status",
                "Administer prescribed medications",
                "Educate about avoiding irritants such as alcohol or excessive NSAID use"
            },
            nursingNotesList = new List<string>
            {
                "Persistent vomiting may lead to dehydration",
                "Bleeding from the upper GI tract requires immediate attention"
            },
            nursingRedFlags = new List<string>
            {
                "Severe abdominal pain",
                "Persistent vomiting",
                "Blood in vomit",
                "Black tarry stool",
                "Sudden abdominal rigidity"
            },
            commonDisordersBlocks = new List<BlockSeed>
            {
                B("Gastritis", "Gastritis is inflammation of the stomach lining that may cause abdominal pain, nausea, vomiting, and indigestion."),
                B("Peptic Ulcer Disease", "Peptic ulcer disease involves sores in the lining of the stomach or duodenum, often linked to Helicobacter pylori infection or prolonged NSAID use."),
                B("Gastroesophageal Reflux Disease", "GERD is a condition in which stomach acid frequently flows back into the esophagus, causing heartburn and irritation.")
            },
            glossary = new List<GlossarySeed>
            {
                G("Gastric Juice", "A digestive fluid in the stomach containing acid and enzymes."),
                G("Pepsin", "An enzyme in the stomach that begins the digestion of proteins."),
                G("Mucosa", "The inner lining of the stomach that protects it from acid."),
                G("Peristalsis", "Wave-like muscular contractions that move food through the digestive tract."),
                G("Chyme", "The semi-liquid mixture of partially digested food and gastric juice.")
            },
            referencesApa = DefaultReferences()
        };
    }

    private static OrganSeedData Intestine()
    {
        return new OrganSeedData
        {
            organId = "intestine",
            displayName = "Intestine",
            shortDescription = "Digestive organ responsible for absorption and waste formation.",
            overviewDescription = "The intestines are long tubular digestive organs that continue digestion, absorb nutrients and water, and form and eliminate waste.",
            learningObjectives = new List<string>
            {
                "At the end of this lesson, the learner will be able to identify the main parts of the small and large intestines with at least 80% accuracy in a short quiz.",
                "At the end of this lesson, the learner will be able to explain the role of the intestines in digestion, absorption, and waste formation using correct terms.",
                "At the end of this lesson, the learner will be able to distinguish the functions of the small intestine from those of the large intestine.",
                "At the end of this lesson, the learner will be able to recognize common clinical signs associated with altered intestinal function."
            },
            keyFunctions = new List<string>
            {
                "Completes digestion",
                "Absorbs nutrients",
                "Absorbs water",
                "Forms and eliminates feces"
            },
            anatomyInfo = "The small intestine consists of the duodenum, jejunum, and ileum, while the large intestine includes the colon, rectum, and anal canal.",
            nursingNotes = "Assess bowel habits, abdominal pain, stool characteristics, hydration, and signs of obstruction or inflammation.",

            anatomyBlocks = new List<BlockSeed>
            {
                B("Small Intestine", "The small intestine includes the duodenum, jejunum, and ileum and is the main site of nutrient absorption."),
                B("Large Intestine", "The large intestine absorbs water and forms feces before elimination."),
                B("Surface Area", "Structures such as villi increase surface area in the small intestine to improve absorption.")
            },
            physiologyBlocks = new List<BlockSeed>
            {
                B("Digestion and Absorption", "The intestines continue digestion and absorb nutrients, water, and electrolytes."),
                B("Peristalsis", "Peristalsis moves intestinal contents forward through the digestive tract."),
                B("Waste Formation", "The large intestine compacts waste and prepares it for elimination.")
            },
            nursingAssessment = new List<string>
            {
                "Assess bowel movement pattern",
                "Observe for abdominal distention",
                "Monitor stool consistency and frequency",
                "Assess for pain, nausea, and dehydration"
            },
            nursingInterventions = new List<string>
            {
                "Promote hydration and balanced nutrition",
                "Monitor bowel elimination",
                "Encourage mobility when appropriate",
                "Report signs of obstruction or severe bleeding promptly"
            },
            nursingNotesList = new List<string>
            {
                "Intestinal disorders may affect hydration and nutrition",
                "Changes in bowel pattern should be evaluated carefully"
            },
            nursingRedFlags = new List<string>
            {
                "Severe abdominal pain",
                "Persistent diarrhea",
                "Constipation with distention",
                "Blood in stool",
                "Signs of bowel obstruction"
            },
            commonDisordersBlocks = new List<BlockSeed>
            {
                B("Diarrhea", "Diarrhea is the frequent passage of loose or watery stools and may result from infection, inflammation, food intolerance, or other gastrointestinal conditions."),
                B("Constipation", "Constipation is difficulty passing stool or infrequent bowel movements, often associated with low fiber intake, dehydration, or decreased intestinal motility."),
                B("Inflammatory Bowel Disease", "Inflammatory bowel disease includes chronic inflammatory conditions such as Crohn's disease and ulcerative colitis, which affect the intestines and impair normal digestion and absorption.")
            },
            glossary = new List<GlossarySeed>
            {
                G("Villi", "Finger-like projections in the small intestine that increase surface area for absorption."),
                G("Absorption", "The movement of nutrients from digested food into the bloodstream."),
                G("Peristalsis", "Coordinated muscular contractions that move intestinal contents forward."),
                G("Colon", "The major part of the large intestine responsible for water absorption and stool formation."),
                G("Defecation", "The process of eliminating feces from the body.")
            },
            referencesApa = DefaultReferences()
        };
    }

    private static OrganSeedData Pancreas()
    {
        return new OrganSeedData
        {
            organId = "pancreas",
            displayName = "Pancreas",
            shortDescription = "A glandular organ with endocrine and exocrine functions.",
            overviewDescription = "The pancreas is a glandular organ located behind the stomach. It has both endocrine and exocrine functions. It produces hormones that regulate blood glucose and enzymes that aid digestion.",
            learningObjectives = new List<string>
            {
                "At the end of this lesson, the learner will be able to identify the location and basic structure of the pancreas with at least 80% accuracy in a short quiz.",
                "At the end of this lesson, the learner will be able to distinguish the endocrine and exocrine functions of the pancreas using correct anatomical and physiological terms.",
                "At the end of this lesson, the learner will be able to explain the role of insulin and glucagon in blood glucose regulation.",
                "At the end of this lesson, the learner will be able to recognize common assessment findings associated with pancreatic disorders."
            },
            keyFunctions = new List<string>
            {
                "Produces insulin and glucagon",
                "Regulates blood glucose levels",
                "Secretes digestive enzymes",
                "Supports digestion in the small intestine"
            },
            anatomyInfo = "The pancreas is located posterior to the stomach and has head, body, and tail regions. It contains endocrine islets and exocrine acinar tissue.",
            nursingNotes = "Assess abdominal pain, blood glucose abnormalities, digestive symptoms, and signs of pancreatic inflammation.",

            anatomyBlocks = new List<BlockSeed>
            {
                B("Location and Regions", "The pancreas is located behind the stomach and is divided into the head, body, and tail."),
                B("Endocrine Portion", "The islets of Langerhans contain cells that produce hormones such as insulin and glucagon."),
                B("Exocrine Portion", "The exocrine pancreas produces digestive enzymes that are released into the duodenum.")
            },
            physiologyBlocks = new List<BlockSeed>
            {
                B("Endocrine Function", "The pancreas releases insulin and glucagon into the bloodstream to regulate blood glucose."),
                B("Exocrine Function", "Digestive enzymes from the pancreas help break down carbohydrates, proteins, and fats in the small intestine."),
                B("Glucose Regulation", "Insulin lowers blood glucose, while glucagon helps increase blood glucose when needed.")
            },
            nursingAssessment = new List<string>
            {
                "Assess abdominal pain and tenderness",
                "Monitor blood glucose levels",
                "Observe for nausea, vomiting, and poor digestion",
                "Assess for unexplained weight loss"
            },
            nursingInterventions = new List<string>
            {
                "Monitor glucose trends carefully",
                "Support nutritional management as prescribed",
                "Observe for worsening abdominal pain",
                "Educate the patient on disease management and medication adherence"
            },
            nursingNotesList = new List<string>
            {
                "Pancreatic dysfunction may affect both digestion and glucose regulation",
                "Early recognition of severe abdominal pain is important"
            },
            nursingRedFlags = new List<string>
            {
                "Severe abdominal pain",
                "Persistent vomiting",
                "Marked hyperglycemia or hypoglycemia",
                "Jaundice",
                "Rapid unexplained weight loss"
            },
            commonDisordersBlocks = new List<BlockSeed>
            {
                B("Pancreatitis", "Pancreatitis is inflammation of the pancreas that may be acute or chronic. It can interfere with digestion and may cause severe abdominal pain."),
                B("Diabetes Mellitus", "Diabetes mellitus is a metabolic disorder characterized by elevated blood glucose levels due to insufficient insulin production, ineffective insulin action, or both."),
                B("Pancreatic Cancer", "Pancreatic cancer is a malignant disease of the pancreas that is often difficult to detect early and may affect both endocrine and exocrine function.")
            },
            glossary = new List<GlossarySeed>
            {
                G("Insulin", "A hormone produced by the pancreas that lowers blood glucose levels."),
                G("Glucagon", "A hormone produced by the pancreas that raises blood glucose levels."),
                G("Islets of Langerhans", "Clusters of endocrine cells in the pancreas that produce hormones such as insulin and glucagon."),
                G("Exocrine Function", "The pancreatic function of releasing digestive enzymes into the small intestine."),
                G("Endocrine Function", "The pancreatic function of releasing hormones directly into the bloodstream.")
            },
            referencesApa = DefaultReferences()
        };
    }

    private static List<string> DefaultReferences()
    {
        return new List<string>
        {
            "Tortora, G. J., & Derrickson, B. (2017). Principles of anatomy and physiology. Wiley.",
            "Marieb, E. N., & Hoehn, K. (2019). Human anatomy & physiology. Pearson.",
            "Lewis, S. L., Bucher, L., Heitkemper, M. M., Harding, M., Kwong, J., & Roberts, D. (2020). Medical-surgical nursing. Elsevier."
        };
    }

    private static BlockSeed B(string heading, string body)
    {
        return new BlockSeed
        {
            heading = heading,
            body = body,
            tags = new List<string>()
        };
    }

    private static GlossarySeed G(string term, string definition)
    {
        return new GlossarySeed
        {
            term = term,
            definition = definition
        };
    }

    [Serializable]
    private class OrganSeedData
    {
        public string organId;
        public string displayName;
        public string shortDescription;
        public string overviewDescription;
        public List<string> learningObjectives = new();
        public List<string> keyFunctions = new();
        public string anatomyInfo;
        public string nursingNotes;

        public List<BlockSeed> anatomyBlocks = new();
        public List<BlockSeed> physiologyBlocks = new();

        public List<string> nursingAssessment = new();
        public List<string> nursingInterventions = new();
        public List<string> nursingNotesList = new();
        public List<string> nursingRedFlags = new();

        public List<BlockSeed> commonDisordersBlocks = new();
        public List<GlossarySeed> glossary = new();
        public List<string> referencesApa = new();
    }

    [Serializable]
    private class BlockSeed
    {
        public string heading;
        public string body;
        public List<string> tags = new();
    }

    [Serializable]
    private class GlossarySeed
    {
        public string term;
        public string definition;
    }
}
#endif