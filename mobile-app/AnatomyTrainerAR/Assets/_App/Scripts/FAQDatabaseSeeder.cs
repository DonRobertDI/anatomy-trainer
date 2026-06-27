// Assets/Editor/FAQDatabaseSeeder.cs
#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static class FAQDatabaseSeeder
{
    private const string PROP_ORGAN_FAQS = "organFaqs";
    private const string PROP_ORGAN_ID = "organId";
    private const string PROP_FAQS = "faqs";
    private const string PROP_QUESTION = "question";
    private const string PROP_ANSWER = "answer";
    private const string PROP_KEYWORDS = "keywords";
    private const string PROP_ITEMS = "items";

    [MenuItem("Tools/Anatomy Trainer/Seed FAQ Database (Select Asset First)")]
    public static void SeedSelectedAsset()
    {
        var db = Selection.activeObject as ScriptableObject;
        if (db == null || db.GetType().Name != "FAQDatabaseSO")
        {
            Debug.LogError("Select your FAQDatabaseSO asset in the Project window first (e.g., FAQ_Database).");
            return;
        }

        var so = new SerializedObject(db);

        var organFaqsProp = so.FindProperty(PROP_ORGAN_FAQS);
        if (organFaqsProp == null)
        {
            Debug.LogError($"Cannot find property '{PROP_ORGAN_FAQS}' on FAQDatabaseSO. Rename constants at top to match your script.");
            return;
        }

        organFaqsProp.ClearArray();

        var data = BuildData();

        for (int i = 0; i < data.Count; i++)
        {
            organFaqsProp.InsertArrayElementAtIndex(i);
            var organProp = organFaqsProp.GetArrayElementAtIndex(i);

            var organIdProp = organProp.FindPropertyRelative(PROP_ORGAN_ID);
            if (organIdProp == null)
            {
                Debug.LogError($"Cannot find '{PROP_ORGAN_ID}' under {PROP_ORGAN_FAQS}[{i}]. Fix constant names at top.");
                return;
            }
            organIdProp.stringValue = data[i].organId;

            var faqsProp = organProp.FindPropertyRelative(PROP_FAQS);
            if (faqsProp == null)
            {
                Debug.LogError($"Cannot find '{PROP_FAQS}' under {PROP_ORGAN_FAQS}[{i}]. Fix constant names at top.");
                return;
            }

            faqsProp.ClearArray();

            for (int j = 0; j < data[i].faqs.Count; j++)
            {
                faqsProp.InsertArrayElementAtIndex(j);
                var faqProp = faqsProp.GetArrayElementAtIndex(j);

                SetString(faqProp, PROP_QUESTION, data[i].faqs[j].q);
                SetString(faqProp, PROP_ANSWER, data[i].faqs[j].a);

                SetStringArray(faqProp, PROP_KEYWORDS, data[i].faqs[j].keywords);
                SetStringArray(faqProp, PROP_ITEMS, data[i].faqs[j].items);
            }
        }

        so.ApplyModifiedProperties();
        EditorUtility.SetDirty(db);
        AssetDatabase.SaveAssets();

        Debug.Log("✅ Seeded FAQDatabaseSO successfully.");
        Debug.Log("NOTE: organId must match your OrganDatabaseSO organId exactly (case-sensitive).");
    }

    private static void SetString(SerializedProperty parent, string relName, string value)
    {
        var p = parent.FindPropertyRelative(relName);
        if (p != null) p.stringValue = value;
    }

    private static void SetStringArray(SerializedProperty parent, string relName, List<string> values)
    {
        var arr = parent.FindPropertyRelative(relName);
        if (arr == null || !arr.isArray) return;

        arr.ClearArray();
        if (values == null) return;

        for (int k = 0; k < values.Count; k++)
        {
            arr.InsertArrayElementAtIndex(k);
            var el = arr.GetArrayElementAtIndex(k);
            el.stringValue = values[k];
        }
    }

    private class OrganBlock
    {
        public string organId;
        public List<Faq> faqs = new();
    }

    private class Faq
    {
        public string q;
        public string a;
        public List<string> keywords = new();
        public List<string> items = new();
    }

    private static List<OrganBlock> BuildData()
    {
        return new List<OrganBlock>
        {
            Heart(),
            Lungs(),
            Kidney(),
            Liver(),
            Stomach(),
            Intestine(),
            Pancreas(),
        };
    }

    private static OrganBlock Heart()
    {
        return new OrganBlock
        {
            organId = "heart",
            faqs = new List<Faq>
            {
                new Faq{
                    q="What is the main function of the heart?",
                    a="The heart is a muscular pump that circulates blood. It sends oxygen-poor blood to the lungs for oxygenation and then pumps oxygen-rich blood to the rest of the body.",
                    keywords=new(){ "pump","blood","circulation","oxygen" },
                    items=new(){ "Right side → lungs", "Left side → body", "Works continuously (cardiac cycle)" }
                },
                new Faq{
                    q="What are the chambers of the heart?",
                    a="The heart has four chambers: right atrium, right ventricle, left atrium, and left ventricle. Atria receive blood; ventricles pump blood out of the heart.",
                    keywords=new(){ "atria","ventricles","four chambers" },
                    items=new(){ "RA: receives from body", "RV: pumps to lungs", "LA: receives from lungs", "LV: pumps to body" }
                },
                new Faq{
                    q="What do heart valves do?",
                    a="Valves keep blood moving one direction and prevent backflow. The main valves are tricuspid, pulmonary, mitral (bicuspid), and aortic valves.",
                    keywords=new(){ "valves","backflow","tricuspid","mitral","aortic" },
                    items=new(){ "Atrioventricular: tricuspid, mitral", "Semilunar: pulmonary, aortic" }
                },
                new Faq{
                    q="What are coronary arteries?",
                    a="Coronary arteries supply oxygen-rich blood to the heart muscle (myocardium). If a coronary artery is blocked, it can lead to ischemia or a heart attack.",
                    keywords=new(){ "coronary","myocardium","ischemia" },
                    items=new(){ "Feed the heart muscle", "Blockage reduces oxygen delivery" }
                },
                new Faq{
                    q="What are common warning signs of heart problems?",
                    a="Common warning signs include chest pain/pressure, shortness of breath, unusual fatigue, dizziness, palpitations, and swelling of legs/ankles. Always seek medical help for severe symptoms.",
                    keywords=new(){ "chest pain","shortness of breath","palpitations","swelling" },
                    items=new(){ "Chest pain/pressure", "Dyspnea", "Edema (legs/ankles)" }
                },
            }
        };
    }

    private static OrganBlock Lungs()
    {
        return new OrganBlock
        {
            organId = "lungs",
            faqs = new List<Faq>
            {
                new Faq{
                    q="What is the main function of the lungs?",
                    a="The lungs perform gas exchange: oxygen enters the blood and carbon dioxide leaves the blood through tiny air sacs called alveoli.",
                    keywords=new(){ "gas exchange","alveoli","oxygen","carbon dioxide" },
                    items=new(){ "O₂ into blood", "CO₂ out of blood", "Alveoli are the exchange site" }
                },
                new Faq{
                    q="How does breathing happen?",
                    a="Breathing is driven mainly by the diaphragm. When it contracts, the chest cavity expands and air flows in. When it relaxes, air flows out.",
                    keywords=new(){ "diaphragm","inhalation","exhalation" },
                    items=new(){ "Diaphragm contracts → inhale", "Diaphragm relaxes → exhale" }
                },
                new Faq{
                    q="What is the pleura?",
                    a="The pleura are thin membranes around the lungs. Pleural fluid reduces friction so the lungs can move smoothly during breathing.",
                    keywords=new(){ "pleura","pleural fluid","membrane" },
                    items=new(){ "Visceral pleura: covers lung", "Parietal pleura: lines chest wall" }
                },
                new Faq{
                    q="What are bronchi and bronchioles?",
                    a="Bronchi are large airways branching from the trachea into each lung. They divide into smaller bronchioles that lead to alveoli.",
                    keywords=new(){ "trachea","bronchi","bronchioles","airways" },
                    items=new(){ "Trachea → bronchi → bronchioles → alveoli" }
                },
                new Faq{
                    q="Common lung conditions students should know?",
                    a="Common conditions include asthma (airway narrowing), pneumonia (infection), and COPD (chronic airway limitation). Symptoms often include cough, wheeze, and shortness of breath.",
                    keywords=new(){ "asthma","pneumonia","COPD","cough","wheeze" },
                    items=new(){ "Asthma: reversible airway spasm", "Pneumonia: infection", "COPD: chronic limitation" }
                },
            }
        };
    }

    private static OrganBlock Kidney()
    {
        return new OrganBlock
        {
            organId = "kidney",
            faqs = new List<Faq>
            {
                new Faq{
                    q="What do the kidneys do?",
                    a="Kidneys filter the blood to remove wastes and extra water, forming urine. They also regulate electrolytes, acid–base balance, and blood pressure.",
                    keywords=new(){ "filter","urine","electrolytes","blood pressure" },
                    items=new(){ "Waste removal", "Fluid/electrolyte control", "Acid–base balance" }
                },
                new Faq{
                    q="What is a nephron?",
                    a="A nephron is the functional unit of the kidney where filtration, reabsorption, and secretion occur. Each kidney contains about a million nephrons.",
                    keywords=new(){ "nephron","filtration","reabsorption" },
                    items=new(){ "Glomerulus: filtration", "Tubules: reabsorption/secretion" }
                },
                new Faq{
                    q="What hormones are linked to kidney function?",
                    a="Kidneys help regulate blood pressure via renin, stimulate red blood cell production via erythropoietin (EPO), and activate vitamin D for calcium balance.",
                    keywords=new(){ "renin","EPO","vitamin D" },
                    items=new(){ "Renin → blood pressure control", "EPO → RBC production", "Activates vitamin D" }
                },
                new Faq{
                    q="What do creatinine and GFR indicate?",
                    a="Creatinine is a waste product used to estimate kidney filtration. GFR (glomerular filtration rate) reflects how well kidneys filter blood; lower GFR suggests reduced kidney function.",
                    keywords=new(){ "creatinine","GFR","kidney function" },
                    items=new(){ "Higher creatinine often = lower filtration", "GFR estimates filtering ability" }
                },
                new Faq{
                    q="What are common kidney-related problems?",
                    a="Common problems include kidney stones, urinary tract infections that ascend to the kidney (pyelonephritis), and chronic kidney disease. Symptoms may include pain, fever, swelling, or changes in urination.",
                    keywords=new(){ "stones","UTI","pyelonephritis","CKD" },
                    items=new(){ "Stones: flank pain", "Infection: fever + pain", "CKD: fatigue, swelling" }
                },
            }
        };
    }

    private static OrganBlock Liver()
    {
        return new OrganBlock
        {
            organId = "liver",
            faqs = new List<Faq>
            {
                new Faq{
                    q="What are the main functions of the liver?",
                    a="The liver processes nutrients, produces bile, detoxifies substances, stores glycogen and vitamins, and produces proteins like albumin and clotting factors.",
                    keywords=new(){ "bile","detox","albumin","clotting factors","glycogen" },
                    items=new(){ "Metabolism & storage", "Detoxification", "Protein production" }
                },
                new Faq{
                    q="What is bile and why is it important?",
                    a="Bile helps emulsify fats so they can be digested and absorbed. It is produced by the liver and stored in the gallbladder.",
                    keywords=new(){ "bile","fat digestion","gallbladder" },
                    items=new(){ "Emulsifies fats", "Stored in gallbladder" }
                },
                new Faq{
                    q="How does blood flow through the liver?",
                    a="The liver receives oxygenated blood from the hepatic artery and nutrient-rich blood from the portal vein. Blood drains via hepatic veins into the inferior vena cava.",
                    keywords=new(){ "portal vein","hepatic artery","hepatic vein" },
                    items=new(){ "Portal vein: from GI tract", "Hepatic artery: oxygen", "Hepatic veins: outflow" }
                },
                new Faq{
                    q="What is the portal circulation?",
                    a="Portal circulation carries nutrients and substances absorbed from the intestines to the liver first, where they can be processed or detoxified before entering systemic circulation.",
                    keywords=new(){ "portal circulation","detoxification","intestines" },
                    items=new(){ "First-pass processing", "Detox & metabolism" }
                },
                new Faq{
                    q="Common signs of liver issues?",
                    a="Possible signs include jaundice (yellow skin/eyes), dark urine, pale stool, easy bruising/bleeding, abdominal swelling, and fatigue. Severe symptoms need medical evaluation.",
                    keywords=new(){ "jaundice","dark urine","pale stool","bruising" },
                    items=new(){ "Jaundice", "Bleeding tendency", "Ascites (fluid)" }
                },
            }
        };
    }

    private static OrganBlock Stomach()
    {
        return new OrganBlock
        {
            organId = "stomach",
            faqs = new List<Faq>
            {
                new Faq{
                    q="What does the stomach do?",
                    a="The stomach stores food, mixes it, and starts protein digestion using acid and enzymes. It turns food into a semi-liquid called chyme.",
                    keywords=new(){ "digestion","acid","chyme","protein" },
                    items=new(){ "Storage", "Mixing", "Protein digestion begins" }
                },
                new Faq{
                    q="What are the main parts of the stomach?",
                    a="Main parts include the cardia, fundus, body, antrum, and pylorus. The pyloric sphincter controls emptying into the small intestine.",
                    keywords=new(){ "cardia","fundus","pylorus","sphincter" },
                    items=new(){ "Pylorus controls emptying", "Connects to duodenum" }
                },
                new Faq{
                    q="Why doesn’t the stomach digest itself?",
                    a="The stomach lining produces mucus and bicarbonate that protect it from acid. Cells also regenerate regularly to maintain the barrier.",
                    keywords=new(){ "mucus","bicarbonate","protection" },
                    items=new(){ "Mucus barrier", "Bicarbonate neutralizes acid near lining" }
                },
                new Faq{
                    q="What is gastric acid for?",
                    a="Gastric acid helps break down food, kills many microbes, and activates digestive enzymes like pepsin for protein digestion.",
                    keywords=new(){ "HCl","pepsin","enzymes" },
                    items=new(){ "Helps digestion", "Antimicrobial effect" }
                },
                new Faq{
                    q="Common stomach problems?",
                    a="Common problems include gastritis, peptic ulcers, and GERD. Symptoms can include burning pain, nausea, bloating, or reflux.",
                    keywords=new(){ "gastritis","ulcer","GERD","reflux" },
                    items=new(){ "Gastritis: inflammation", "Ulcer: lining break", "GERD: reflux" }
                },
            }
        };
    }

    private static OrganBlock Intestine()
    {
        return new OrganBlock
        {
            organId = "intestine",
            faqs = new List<Faq>
            {
                new Faq{
                    q="What is the difference between small and large intestine?",
                    a="The small intestine mainly digests food and absorbs nutrients. The large intestine mainly absorbs water/electrolytes and forms stool.",
                    keywords=new(){ "small intestine","large intestine","absorption","stool" },
                    items=new(){ "Small: nutrients", "Large: water + stool formation" }
                },
                new Faq{
                    q="What are the parts of the small intestine?",
                    a="The small intestine has three parts: duodenum (first), jejunum (middle), and ileum (last). Most absorption happens in the jejunum and ileum.",
                    keywords=new(){ "duodenum","jejunum","ileum" },
                    items=new(){ "Duodenum: receives bile + enzymes", "Jejunum/Ileum: major absorption" }
                },
                new Faq{
                    q="How does the intestine absorb nutrients efficiently?",
                    a="The lining has folds, villi, and microvilli which greatly increase surface area for absorption into blood and lymphatic vessels.",
                    keywords=new(){ "villi","microvilli","surface area","absorption" },
                    items=new(){ "Folds → villi → microvilli", "More surface area = better absorption" }
                },
                new Faq{
                    q="What is peristalsis?",
                    a="Peristalsis is the wave-like muscle contraction that moves food through the digestive tract. It helps push contents forward even against gravity.",
                    keywords=new(){ "peristalsis","motility","smooth muscle" },
                    items=new(){ "Wave-like contractions", "Moves contents forward" }
                },
                new Faq{
                    q="Common intestinal issues students should know?",
                    a="Common issues include diarrhea, constipation, intestinal infections, and bowel obstruction. Red flags include severe pain, blood in stool, persistent vomiting, or dehydration.",
                    keywords=new(){ "diarrhea","constipation","obstruction","blood in stool" },
                    items=new(){ "Diarrhea: fluid loss risk", "Constipation: slow transit", "Obstruction: severe pain/vomiting" }
                },
            }
        };
    }

    private static OrganBlock Pancreas()
    {
        return new OrganBlock
        {
            organId = "pancreas",
            faqs = new List<Faq>
            {
                new Faq{
                    q="What is the main function of the pancreas?",
                    a="The pancreas has both digestive and endocrine functions. It produces digestive enzymes that help break down food and hormones such as insulin and glucagon that help regulate blood glucose levels.",
                    keywords=new(){ "pancreas","function","digestive","endocrine","blood sugar" },
                    items=new(){ "Produces digestive enzymes", "Releases insulin and glucagon", "Supports digestion and glucose regulation" }
                },
                new Faq{
                    q="Is the pancreas part of the digestive system or endocrine system?",
                    a="The pancreas is part of both the digestive and endocrine systems. Its exocrine portion releases digestive enzymes, while its endocrine portion releases hormones into the bloodstream.",
                    keywords=new(){ "digestive system","endocrine system","exocrine","endocrine" },
                    items=new(){ "Exocrine: digestive enzymes", "Endocrine: hormones into blood" }
                },
                new Faq{
                    q="What hormones does the pancreas produce?",
                    a="The pancreas mainly produces insulin and glucagon. These hormones help maintain normal blood glucose levels.",
                    keywords=new(){ "insulin","glucagon","hormones","blood glucose" },
                    items=new(){ "Insulin lowers blood sugar", "Glucagon raises blood sugar" }
                },
                new Faq{
                    q="What is the exocrine function of the pancreas?",
                    a="The exocrine pancreas produces digestive enzymes such as amylase, lipase, and proteases. These enzymes are released into the small intestine to help digest carbohydrates, fats, and proteins.",
                    keywords=new(){ "exocrine","digestive enzymes","amylase","lipase","proteases" },
                    items=new(){ "Breaks down carbohydrates", "Breaks down fats", "Breaks down proteins" }
                },
                new Faq{
                    q="What is the endocrine function of the pancreas?",
                    a="The endocrine pancreas releases hormones into the bloodstream. These hormones, especially insulin and glucagon, help regulate blood sugar levels.",
                    keywords=new(){ "endocrine","insulin","glucagon","blood sugar","hormones" },
                    items=new(){ "Hormones enter bloodstream", "Regulates blood glucose levels" }
                },
                new Faq{
                    q="What are common disorders of the pancreas?",
                    a="Common pancreatic disorders include pancreatitis, diabetes mellitus, and pancreatic cancer. These conditions can affect digestion, glucose regulation, or both.",
                    keywords=new(){ "pancreatitis","diabetes","pancreatic cancer","disorders" },
                    items=new(){ "Pancreatitis: inflammation", "Diabetes: glucose regulation problem", "Cancer: serious pancreatic disease" }
                },
            }
        };
    }
}
#endif