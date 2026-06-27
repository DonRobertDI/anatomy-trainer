using System.Collections.Generic;
using UnityEngine;

public class QuizDatabaseSeeder : MonoBehaviour
{
    [SerializeField] private QuizDatabaseSO targetDatabase;
    [SerializeField] private bool clearExisting = true;

    [ContextMenu("Seed Database")]
    public void SeedDatabase()
    {
        if (targetDatabase == null)
        {
            Debug.LogError("QuizDatabaseSeeder: targetDatabase is null.");
            return;
        }

        if (targetDatabase.questions == null)
            targetDatabase.questions = new List<QuizQuestion>();

        if (clearExisting)
            targetDatabase.questions.Clear();

        // =========================
        // HEART / CARDIOVASCULAR
        // =========================
        AddMCQ("heart_mcq_001", "Heart", QuizDifficulty.Easy,
            "What organ pumps blood throughout the body?",
            "The heart is the muscular organ responsible for pumping blood through the circulatory system.",
            0,
            "Heart", "Lungs", "Liver", "Kidney");

        AddMCQ("heart_mcq_002", "Heart", QuizDifficulty.Easy,
            "Which chamber of the heart pumps oxygenated blood to the body?",
            "The left ventricle pumps oxygenated blood into the aorta for systemic circulation.",
            1,
            "Right atrium", "Left ventricle", "Right ventricle", "Left atrium");

        AddMCQ("heart_mcq_003", "Heart", QuizDifficulty.Easy,
            "Which blood vessel carries oxygenated blood away from the left ventricle?",
            "The aorta carries oxygen-rich blood from the left ventricle to the body.",
            2,
            "Pulmonary artery", "Superior vena cava", "Aorta", "Inferior vena cava");

        AddMCQ("heart_mcq_004", "Heart", QuizDifficulty.Easy,
            "Which side of the heart receives deoxygenated blood from the body?",
            "The right side of the heart receives deoxygenated blood returning from systemic circulation.",
            0,
            "Right side", "Left side", "Mitral side", "Aortic side");

        AddMCQ("heart_mcq_005", "Heart", QuizDifficulty.Medium,
            "Which valve is located between the left atrium and left ventricle?",
            "The mitral or bicuspid valve separates the left atrium and left ventricle.",
            3,
            "Tricuspid valve", "Pulmonary valve", "Aortic valve", "Mitral valve");

        AddMCQ("heart_mcq_006", "Heart", QuizDifficulty.Medium,
            "Which valve prevents backflow from the right ventricle into the right atrium?",
            "The tricuspid valve prevents backflow into the right atrium during ventricular contraction.",
            1,
            "Mitral valve", "Tricuspid valve", "Aortic valve", "Pulmonary valve");

        AddMCQ("heart_mcq_007", "Heart", QuizDifficulty.Medium,
            "What is the primary function of the coronary arteries?",
            "Coronary arteries supply oxygenated blood to the heart muscle itself.",
            2,
            "Carry blood to the lungs", "Drain blood from the body", "Supply the myocardium", "Control heart rhythm");

        AddMCQ("heart_mcq_008", "Heart", QuizDifficulty.Hard,
            "Which part of the heart normally initiates the heartbeat?",
            "The sinoatrial node is the natural pacemaker of the heart.",
            0,
            "SA node", "AV node", "Bundle of His", "Purkinje fibers");

        AddMCQ("heart_mcq_009", "Heart", QuizDifficulty.Hard,
            "Which layer of the heart is primarily responsible for contraction?",
            "The myocardium is the thick muscular middle layer responsible for pumping action.",
            1,
            "Endocardium", "Myocardium", "Pericardium", "Epicardium");

        AddMCQ("heart_mcq_010", "Heart", QuizDifficulty.Medium,
            "Which circulation carries blood between the heart and lungs?",
            "Pulmonary circulation moves blood from the heart to the lungs and back.",
            3,
            "Coronary circulation", "Systemic circulation", "Portal circulation", "Pulmonary circulation");

        AddTF("heart_tf_001", "Heart", QuizDifficulty.Easy,
            "The heart has four chambers.",
            "The heart has two atria and two ventricles.", true);

        AddTF("heart_tf_002", "Heart", QuizDifficulty.Easy,
            "The left ventricle has a thicker wall than the right ventricle.",
            "The left ventricle has a thicker muscular wall because it pumps blood to the entire body.", true);

        AddTF("heart_tf_003", "Heart", QuizDifficulty.Easy,
            "The pulmonary artery carries oxygen-rich blood.",
            "The pulmonary artery usually carries deoxygenated blood from the right ventricle to the lungs.", false);

        AddTF("heart_tf_004", "Heart", QuizDifficulty.Medium,
            "The tricuspid valve is found on the left side of the heart.",
            "The tricuspid valve is on the right side, between the right atrium and right ventricle.", false);

        AddTF("heart_tf_005", "Heart", QuizDifficulty.Medium,
            "The SA node is known as the natural pacemaker of the heart.",
            "The SA node initiates the normal electrical impulse of the heart.", true);

        AddCase("heart_case_001", "Heart", QuizDifficulty.Medium,
            "A patient has reduced blood flow to the heart muscle due to blockage in the coronary arteries. Which structure is primarily affected?",
            "Coronary arteries supply the myocardium. Blockage reduces oxygen delivery to heart muscle.",
            2,
            "Pericardium", "Endocardium", "Myocardium", "Pleura");

        AddCase("heart_case_002", "Heart", QuizDifficulty.Hard,
            "A patient has damage to the sinoatrial node. Which function is most directly affected?",
            "The SA node initiates the heartbeat, so damage affects heart rhythm initiation.",
            1,
            "Blood oxygenation", "Heart rhythm initiation", "Valve closure", "Venous return");

        AddMCQ("heart_mcq_011", "Heart", QuizDifficulty.Easy,
    "Which chamber receives oxygenated blood from the lungs?",
    "The left atrium receives oxygenated blood returning from the lungs through the pulmonary veins.",
    2,
    "Right atrium", "Right ventricle", "Left atrium", "Left ventricle");

        AddMCQ("heart_mcq_012", "Heart", QuizDifficulty.Easy,
            "Which chamber pumps blood to the lungs?",
            "The right ventricle pumps deoxygenated blood to the lungs through the pulmonary artery.",
            1,
            "Left atrium", "Right ventricle", "Left ventricle", "Right atrium");

        AddMCQ("heart_mcq_013", "Heart", QuizDifficulty.Easy,
            "Which blood vessels bring blood back to the heart from the body?",
            "The venae cavae return deoxygenated blood from the body to the right atrium.",
            0,
            "Venae cavae", "Pulmonary veins", "Aorta", "Coronary arteries");

        AddMCQ("heart_mcq_014", "Heart", QuizDifficulty.Easy,
            "How many chambers does the human heart normally have?",
            "The heart has four chambers: two atria and two ventricles.",
            3,
            "Two", "Three", "Five", "Four");

        AddMCQ("heart_mcq_015", "Heart", QuizDifficulty.Easy,
            "Which side of the heart mainly handles oxygenated blood?",
            "The left side of the heart mainly receives and pumps oxygenated blood.",
            1,
            "Right side", "Left side", "Both equally", "Neither side");

        AddMCQ("heart_mcq_016", "Heart", QuizDifficulty.Easy,
            "Which structure separates the left and right sides of the heart?",
            "The septum separates the left and right sides of the heart.",
            2,
            "Valve", "Pleura", "Septum", "Pericardium");

        AddMCQ("heart_mcq_017", "Heart", QuizDifficulty.Medium,
    "Which valve lies between the right atrium and right ventricle?",
    "The tricuspid valve separates the right atrium from the right ventricle.",
    0,
    "Tricuspid valve", "Mitral valve", "Aortic valve", "Pulmonary valve");

        AddMCQ("heart_mcq_018", "Heart", QuizDifficulty.Medium,
            "Which vessel returns oxygenated blood from the lungs to the heart?",
            "Pulmonary veins carry oxygenated blood from the lungs to the left atrium.",
            3,
            "Pulmonary artery", "Superior vena cava", "Aorta", "Pulmonary veins");

        AddMCQ("heart_mcq_019", "Heart", QuizDifficulty.Medium,
            "Which chamber has the thickest muscular wall?",
            "The left ventricle has the thickest wall because it pumps blood to the entire body.",
            1,
            "Right ventricle", "Left ventricle", "Right atrium", "Left atrium");

        AddMCQ("heart_mcq_020", "Heart", QuizDifficulty.Medium,
            "Which heart sound is commonly associated with closure of the AV valves?",
            "The first heart sound, S1, is produced mainly by closure of the mitral and tricuspid valves.",
            2,
            "S2", "S3", "S1", "Murmur");

        AddMCQ("heart_mcq_021", "Heart", QuizDifficulty.Medium,
            "Which structure prevents backflow into the left atrium during ventricular contraction?",
            "The mitral valve prevents blood from flowing backward into the left atrium.",
            0,
            "Mitral valve", "Pulmonary valve", "Aortic arch", "Septum");

        AddMCQ("heart_mcq_022", "Heart", QuizDifficulty.Medium,
            "The myocardium is best described as what?",
            "The myocardium is the muscular layer of the heart wall.",
            1,
            "Outer membrane", "Heart muscle layer", "Sac around the heart", "Valve tissue");

        AddTF("heart_tf_006", "Heart", QuizDifficulty.Easy,
    "The right atrium receives blood returning from the body.",
    "The right atrium receives systemic venous blood from the superior and inferior vena cava.", true);

        AddTF("heart_tf_007", "Heart", QuizDifficulty.Easy,
            "The aorta carries blood away from the heart to the body.",
            "The aorta is the main artery for systemic circulation.", true);

        AddTF("heart_tf_008", "Heart", QuizDifficulty.Easy,
            "The heart is located in the abdominal cavity.",
            "The heart is located in the thoracic cavity, not the abdomen.", false);

        AddTF("heart_tf_009", "Heart", QuizDifficulty.Easy,
            "The left atrium receives oxygenated blood from the lungs.",
            "Pulmonary veins return oxygenated blood to the left atrium.", true);

        AddTF("heart_tf_010", "Heart", QuizDifficulty.Easy,
            "The heart contains only two chambers.",
            "The human heart normally contains four chambers.", false);

        AddTF("heart_tf_011", "Heart", QuizDifficulty.Easy,
            "The ventricles are the lower chambers of the heart.",
            "The ventricles are the lower pumping chambers.", true);

        AddTF("heart_tf_012", "Heart", QuizDifficulty.Easy,
            "The pulmonary artery usually carries deoxygenated blood.",
            "It carries deoxygenated blood from the right ventricle to the lungs.", true);

        AddTF("heart_tf_013", "Heart", QuizDifficulty.Medium,
    "The mitral valve is also called the bicuspid valve.",
    "Mitral and bicuspid refer to the same valve.", true);

        AddTF("heart_tf_014", "Heart", QuizDifficulty.Medium,
            "Coronary arteries supply blood to the lungs.",
            "Coronary arteries supply the heart muscle, not the lungs.", false);

        AddTF("heart_tf_015", "Heart", QuizDifficulty.Medium,
            "The left ventricle pumps blood into the aorta.",
            "The aorta receives blood from the left ventricle.", true);

        AddTF("heart_tf_016", "Heart", QuizDifficulty.Medium,
            "Pulmonary veins usually carry deoxygenated blood.",
            "Pulmonary veins usually carry oxygenated blood.", false);

        AddTF("heart_tf_017", "Heart", QuizDifficulty.Medium,
            "The septum helps separate oxygenated and deoxygenated blood in the heart.",
            "The septum divides the right and left sides of the heart.", true);

        AddTF("heart_tf_018", "Heart", QuizDifficulty.Medium,
            "The tricuspid valve is located between the left atrium and left ventricle.",
            "That location belongs to the mitral valve, not the tricuspid valve.", false);

        AddTF("heart_tf_019", "Heart", QuizDifficulty.Medium,
            "The myocardium is the main contractile layer of the heart.",
            "The myocardium generates the pumping force of the heart.", true);

        AddTF("heart_tf_020", "Heart", QuizDifficulty.Medium,
            "The SA node normally starts the electrical impulse of the heart.",
            "The SA node is the normal pacemaker.", true);

        AddCase("heart_case_003", "Heart", QuizDifficulty.Medium,
    "A patient has failure of the valve between the right atrium and right ventricle. Which valve is affected?",
    "The tricuspid valve is located between the right atrium and right ventricle.",
    1,
    "Mitral valve", "Tricuspid valve", "Aortic valve", "Pulmonary valve");

        AddCase("heart_case_004", "Heart", QuizDifficulty.Medium,
            "A patient has an enlarged left ventricle. Which function is most directly associated with this chamber?",
            "The left ventricle pumps blood to the systemic circulation.",
            2,
            "Receiving blood from the body", "Sending blood to the lungs", "Pumping blood to the body", "Generating bile");

        AddCase("heart_case_005", "Heart", QuizDifficulty.Hard,
            "A patient develops blockage in a vessel supplying the myocardium. Which vessel type is blocked?",
            "Coronary arteries supply the myocardium with oxygenated blood.",
            0,
            "Coronary artery", "Pulmonary vein", "Vena cava", "Portal vein");

        AddCase("heart_case_006", "Heart", QuizDifficulty.Hard,
            "A patient has damage to the mitral valve. Backflow would most likely occur into which chamber?",
            "The mitral valve separates the left atrium and left ventricle, so failure can cause backflow into the left atrium.",
            3,
            "Right atrium", "Right ventricle", "Left ventricle", "Left atrium");

        AddMCQ("heart_mcq_101", "Heart", QuizDifficulty.Easy,
    "Which chamber of the heart receives blood from the body?",
    "The right atrium receives deoxygenated blood returning from the body.",
    0,
    "Right atrium", "Left atrium", "Right ventricle", "Left ventricle");

        AddMCQ("heart_mcq_102", "Heart", QuizDifficulty.Easy,
            "Which chamber sends blood to the lungs?",
            "The right ventricle pumps deoxygenated blood to the lungs.",
            2,
            "Right atrium", "Left ventricle", "Right ventricle", "Left atrium");

        AddMCQ("heart_mcq_103", "Heart", QuizDifficulty.Medium,
            "Which vessel carries oxygenated blood from the lungs to the heart?",
            "Pulmonary veins return oxygenated blood to the left atrium.",
            1,
            "Pulmonary artery", "Pulmonary veins", "Aorta", "Vena cava");

        AddMCQ("heart_mcq_104", "Heart", QuizDifficulty.Medium,
            "What is the name of the valve between the right atrium and right ventricle?",
            "The tricuspid valve separates the right atrium and right ventricle.",
            3,
            "Mitral valve", "Aortic valve", "Pulmonary valve", "Tricuspid valve");

        AddMCQ("heart_mcq_105", "Heart", QuizDifficulty.Hard,
            "Which part of the heart wall is the innermost layer?",
            "The endocardium is the inner lining of the heart chambers.",
            0,
            "Endocardium", "Myocardium", "Pericardium", "Epicardium");

        AddMCQ("heart_mcq_106", "Heart", QuizDifficulty.Hard,
            "Which structure carries blood away from the right ventricle?",
            "The pulmonary artery carries blood from the right ventricle to the lungs.",
            2,
            "Aorta", "Pulmonary veins", "Pulmonary artery", "Superior vena cava");

        AddTF("heart_tf_101", "Heart", QuizDifficulty.Easy,
            "The left ventricle pumps blood to the body.",
            "The left ventricle sends oxygenated blood into systemic circulation.", true);

        AddTF("heart_tf_102", "Heart", QuizDifficulty.Easy,
            "The right atrium receives oxygen-rich blood from the lungs.",
            "The right atrium receives deoxygenated blood from the body, not oxygen-rich blood from the lungs.", false);

        AddTF("heart_tf_103", "Heart", QuizDifficulty.Medium,
            "The mitral valve is found on the left side of the heart.",
            "The mitral valve lies between the left atrium and left ventricle.", true);

        AddTF("heart_tf_104", "Heart", QuizDifficulty.Medium,
            "The aorta carries blood to the lungs.",
            "The aorta carries blood to the body; the pulmonary artery carries blood to the lungs.", false);

        AddTF("heart_tf_105", "Heart", QuizDifficulty.Hard,
            "The myocardium is the main muscular layer responsible for contraction.",
            "The myocardium produces the pumping action of the heart.", true);

        AddTF("heart_tf_106", "Heart", QuizDifficulty.Hard,
            "Pulmonary veins usually carry deoxygenated blood.",
            "Pulmonary veins usually carry oxygenated blood from the lungs to the heart.", false);

        // =========================
        // LUNGS / RESPIRATORY
        // =========================
        AddMCQ("lung_mcq_001", "Lungs", QuizDifficulty.Easy,
            "What is the primary function of the lungs?",
            "The lungs perform gas exchange, bringing oxygen into the blood and removing carbon dioxide.",
            0,
            "Gas exchange", "Pump blood", "Filter urine", "Digest food");

        AddMCQ("lung_mcq_002", "Lungs", QuizDifficulty.Easy,
            "Which tiny air sacs in the lungs are the main site of gas exchange?",
            "Alveoli are the microscopic sacs where oxygen and carbon dioxide are exchanged.",
            2,
            "Bronchi", "Bronchioles", "Alveoli", "Pleura");

        AddMCQ("lung_mcq_003", "Lungs", QuizDifficulty.Easy,
            "Which structure carries air from the larynx toward the bronchi?",
            "The trachea is the airway that connects the upper airway to the bronchi.",
            1,
            "Esophagus", "Trachea", "Aorta", "Diaphragm");

        AddMCQ("lung_mcq_009", "Lungs", QuizDifficulty.Easy,
    "What gas do the lungs bring into the body during breathing?",
    "The lungs bring oxygen into the body during inhalation.",
    2,
    "Nitrogen", "Hydrogen", "Oxygen", "Chlorine");

        AddMCQ("lung_mcq_010", "Lungs", QuizDifficulty.Easy,
            "Which structure is also called the windpipe?",
            "The trachea is commonly called the windpipe.",
            1,
            "Esophagus", "Trachea", "Bronchiole", "Pleura");

        AddMCQ("lung_mcq_011", "Lungs", QuizDifficulty.Easy,
            "How many lungs does a healthy person normally have?",
            "Humans normally have two lungs.",
            0,
            "Two", "One", "Three", "Four");

        AddMCQ("lung_mcq_012", "Lungs", QuizDifficulty.Easy,
            "Which process mainly occurs in the alveoli?",
            "Gas exchange occurs across the alveolar walls.",
            3,
            "Blood clotting", "Food digestion", "Urine formation", "Gas exchange");

        AddMCQ("lung_mcq_013", "Lungs", QuizDifficulty.Easy,
            "Which organ system includes the lungs?",
            "The lungs belong to the respiratory system.",
            1,
            "Digestive system", "Respiratory system", "Urinary system", "Endocrine system");

        AddMCQ("lung_mcq_014", "Lungs", QuizDifficulty.Easy,
            "Which gas is mainly removed from the blood by the lungs?",
            "The lungs remove carbon dioxide during exhalation.",
            2,
            "Oxygen", "Helium", "Carbon dioxide", "Sodium");

        AddMCQ("lung_mcq_004", "Lungs", QuizDifficulty.Medium,
            "Which muscle is the main muscle of inspiration?",
            "The diaphragm contracts and moves downward during inspiration.",
            3,
            "Biceps", "Intercostal cartilage", "Rectus abdominis", "Diaphragm");

        AddMCQ("lung_mcq_005", "Lungs", QuizDifficulty.Medium,
            "Which lung has three lobes?",
            "The right lung has three lobes while the left lung has two.",
            0,
            "Right lung", "Left lung", "Both lungs", "Neither lung");

        AddMCQ("lung_mcq_006", "Lungs", QuizDifficulty.Medium,
            "What is the main waste gas exhaled by the lungs?",
            "Carbon dioxide is the primary waste gas removed from the blood by the lungs.",
            1,
            "Nitrogen", "Carbon dioxide", "Hydrogen", "Ozone");

        AddMCQ("lung_mcq_015", "Lungs", QuizDifficulty.Medium,
    "Which structure branches into smaller bronchioles?",
    "The bronchi divide into progressively smaller bronchioles.",
    0,
    "Bronchi", "Alveoli", "Pleura", "Larynx");

        AddMCQ("lung_mcq_016", "Lungs", QuizDifficulty.Medium,
            "Which side contains the lung with two lobes?",
            "The left lung has two lobes to make room for the heart.",
            1,
            "Right side", "Left side", "Both sides", "Neither side");

        AddMCQ("lung_mcq_017", "Lungs", QuizDifficulty.Medium,
            "What happens to the diaphragm during inhalation?",
            "It contracts and moves downward, increasing thoracic volume.",
            2,
            "It relaxes upward", "It stops moving", "It contracts downward", "It closes the airway");

        AddMCQ("lung_mcq_018", "Lungs", QuizDifficulty.Medium,
            "Which structure is lined by pleura?",
            "The lungs are covered by pleural membranes.",
            3,
            "Liver", "Kidney", "Heart valves", "Lungs");

        AddMCQ("lung_mcq_019", "Lungs", QuizDifficulty.Medium,
            "Which airway comes directly after the trachea?",
            "The trachea divides into the primary bronchi.",
            1,
            "Bronchioles", "Primary bronchi", "Alveoli", "Nasal cavity");

        AddMCQ("lung_mcq_020", "Lungs", QuizDifficulty.Medium,
            "Which structure helps expand the lungs by changing thoracic pressure?",
            "The diaphragm is the major muscle responsible for breathing movements.",
            0,
            "Diaphragm", "Esophagus", "Pericardium", "Appendix");

        AddTF("lung_tf_005", "Lungs", QuizDifficulty.Easy,
    "The lungs are located in the thoracic cavity.",
    "The lungs occupy most of the thoracic cavity.", true);

        AddTF("lung_tf_006", "Lungs", QuizDifficulty.Easy,
            "The trachea carries air toward the lungs.",
            "The trachea conducts air from the upper airway to the bronchi.", true);

        AddTF("lung_tf_007", "Lungs", QuizDifficulty.Easy,
            "The lungs are responsible for producing urine.",
            "Urine is produced by the kidneys, not the lungs.", false);

        AddTF("lung_tf_008", "Lungs", QuizDifficulty.Easy,
            "Alveoli are tiny sacs where gas exchange occurs.",
            "Gas exchange happens mainly in the alveoli.", true);

        AddTF("lung_tf_009", "Lungs", QuizDifficulty.Easy,
            "The right lung usually has three lobes.",
            "The right lung has three lobes in normal anatomy.", true);

        AddTF("lung_tf_010", "Lungs", QuizDifficulty.Easy,
            "The bronchi are part of the respiratory system.",
            "The bronchi are major conducting airways.", true);

        AddTF("lung_tf_011", "Lungs", QuizDifficulty.Medium,
            "The pleura helps reduce friction as the lungs move during breathing.",
            "Pleural fluid and pleural membranes reduce friction.", true);

        AddTF("lung_tf_012", "Lungs", QuizDifficulty.Medium,
            "Carbon dioxide is usually inhaled as the main useful gas.",
            "Oxygen is the main useful inhaled gas, while carbon dioxide is exhaled.", false);

        AddTF("lung_tf_013", "Lungs", QuizDifficulty.Medium,
            "The left lung is smaller partly because of the position of the heart.",
            "The cardiac notch makes the left lung smaller.", true);

        AddTF("lung_tf_014", "Lungs", QuizDifficulty.Medium,
            "The diaphragm relaxes downward during inhalation.",
            "It contracts downward during inhalation; relaxation is upward.", false);

        AddTF("lung_tf_015", "Lungs", QuizDifficulty.Medium,
            "Primary bronchi branch from the trachea.",
            "The trachea divides into right and left primary bronchi.", true);

        AddTF("lung_tf_016", "Lungs", QuizDifficulty.Medium,
            "Gas exchange mainly occurs in the bronchi.",
            "Gas exchange mainly occurs in the alveoli, not bronchi.", false);

        AddMCQ("lung_mcq_007", "Lungs", QuizDifficulty.Hard,
            "Which membrane surrounds the lungs?",
            "The pleura is the membrane that surrounds and protects the lungs.",
            2,
            "Peritoneum", "Pericardium", "Pleura", "Meninges");

        AddMCQ("lung_mcq_008", "Lungs", QuizDifficulty.Hard,
            "Which structure branches directly from the trachea?",
            "The trachea divides into the right and left primary bronchi.",
            0,
            "Primary bronchi", "Alveoli", "Pleural sacs", "Pulmonary veins");

        AddTF("lung_tf_001", "Lungs", QuizDifficulty.Easy,
            "The alveoli are the main site of gas exchange in the lungs.",
            "Gas exchange takes place across the thin walls of the alveoli and surrounding capillaries.", true);

        AddTF("lung_tf_002", "Lungs", QuizDifficulty.Easy,
            "The left lung is larger than the right lung.",
            "The right lung is generally larger. The left lung is smaller to accommodate the heart.", false);

        AddTF("lung_tf_003", "Lungs", QuizDifficulty.Medium,
            "The diaphragm moves downward during inhalation.",
            "During inhalation, the diaphragm contracts and descends, increasing thoracic volume.", true);

        AddTF("lung_tf_004", "Lungs", QuizDifficulty.Medium,
            "The bronchi carry food to the stomach.",
            "The bronchi are air passages in the respiratory system, not part of the digestive tract.", false);

        AddCase("lung_case_001", "Lungs", QuizDifficulty.Medium,
            "A patient has impaired oxygen exchange due to fluid-filled air sacs. Which structure is most directly affected?",
            "Fluid in the alveoli interferes with oxygen and carbon dioxide exchange.",
            2,
            "Bronchi", "Trachea", "Alveoli", "Pharynx");

        AddCase("lung_case_002", "Lungs", QuizDifficulty.Hard,
            "A stab wound causes air to enter the pleural space and collapse part of a lung. Which membrane space is involved?",
            "Air in the pleural space can lead to lung collapse because normal negative pressure is lost.",
            1,
            "Pericardial space", "Pleural space", "Peritoneal space", "Cranial space");

        AddCase("lung_case_003", "Lungs", QuizDifficulty.Medium,
    "A patient has difficulty with the main muscle of inspiration. Which muscle is primarily involved?",
    "The diaphragm is the main muscle of inspiration.",
    2,
    "Biceps", "Rectus femoris", "Diaphragm", "Masseter");

        AddCase("lung_case_004", "Lungs", QuizDifficulty.Medium,
            "A patient has inflammation of the membrane covering the lungs. Which membrane is affected?",
            "The pleura covers the lungs and lines the thoracic cavity.",
            1,
            "Pericardium", "Pleura", "Peritoneum", "Meninges");

        AddCase("lung_case_005", "Lungs", QuizDifficulty.Hard,
            "A patient has blockage where the trachea first divides. Which structures are most directly affected next?",
            "The trachea divides into the right and left primary bronchi.",
            0,
            "Primary bronchi", "Alveoli", "Pulmonary veins", "Nasal passages");

        AddCase("lung_case_006", "Lungs", QuizDifficulty.Hard,
            "A patient has severe damage to alveolar walls. Which function is most impaired?",
            "Alveoli are essential for oxygen and carbon dioxide exchange.",
            3,
            "Food digestion", "Urine storage", "Bile production", "Gas exchange");

        AddMCQ("lung_mcq_101", "Lungs", QuizDifficulty.Easy,
    "Which organ is mainly responsible for gas exchange?",
    "The lungs perform gas exchange between air and blood.",
    1,
    "Heart", "Lungs", "Liver", "Kidney");

        AddMCQ("lung_mcq_102", "Lungs", QuizDifficulty.Easy,
            "Which structure is known as the windpipe?",
            "The trachea is commonly called the windpipe.",
            0,
            "Trachea", "Esophagus", "Bronchiole", "Alveolus");

        AddMCQ("lung_mcq_103", "Lungs", QuizDifficulty.Medium,
            "Which lung is smaller because of the heart’s position?",
            "The left lung is smaller because of the cardiac notch.",
            2,
            "Right lung", "Both lungs", "Left lung", "Neither lung");

        AddMCQ("lung_mcq_104", "Lungs", QuizDifficulty.Medium,
            "Which structure branches into bronchioles?",
            "The bronchi divide into smaller bronchioles.",
            3,
            "Pleura", "Alveoli", "Diaphragm", "Bronchi");

        AddMCQ("lung_mcq_105", "Lungs", QuizDifficulty.Hard,
            "Which membrane covers the lungs?",
            "The pleura is the membrane associated with the lungs.",
            1,
            "Pericardium", "Pleura", "Peritoneum", "Meninges");

        AddMCQ("lung_mcq_106", "Lungs", QuizDifficulty.Hard,
            "Which muscle moves downward during inhalation?",
            "The diaphragm contracts and moves downward during inhalation.",
            0,
            "Diaphragm", "Biceps", "Deltoid", "Trapezius");

        AddTF("lung_tf_101", "Lungs", QuizDifficulty.Easy,
            "The alveoli are tiny air sacs in the lungs.",
            "Alveoli are microscopic sacs where gas exchange occurs.", true);

        AddTF("lung_tf_102", "Lungs", QuizDifficulty.Easy,
            "The lungs are part of the digestive system.",
            "The lungs belong to the respiratory system.", false);

        AddTF("lung_tf_103", "Lungs", QuizDifficulty.Medium,
            "The right lung normally has three lobes.",
            "The right lung has three lobes, while the left usually has two.", true);

        AddTF("lung_tf_104", "Lungs", QuizDifficulty.Medium,
            "The diaphragm relaxes downward during inhalation.",
            "The diaphragm contracts downward during inhalation.", false);

        AddTF("lung_tf_105", "Lungs", QuizDifficulty.Hard,
            "Gas exchange mainly occurs in the alveoli.",
            "The alveoli are the primary site of oxygen and carbon dioxide exchange.", true);

        AddTF("lung_tf_106", "Lungs", QuizDifficulty.Hard,
            "The pleura is a valve inside the heart.",
            "The pleura is a membrane associated with the lungs, not a heart valve.", false);

        // =========================
        // KIDNEY / URINARY
        // =========================
        AddMCQ("kidney_mcq_101", "Kidney", QuizDifficulty.Easy,
    "Which organ helps filter waste from the blood?",
    "The kidneys filter blood and remove waste products.",
    2,
    "Liver", "Lungs", "Kidney", "Stomach");

        AddMCQ("kidney_mcq_102", "Kidney", QuizDifficulty.Easy,
            "What is the name of the tube that carries urine to the bladder?",
            "The ureter carries urine from the kidney to the bladder.",
            1,
            "Urethra", "Ureter", "Aorta", "Esophagus");

        AddMCQ("kidney_mcq_103", "Kidney", QuizDifficulty.Medium,
            "What is the functional unit of the kidney?",
            "The nephron is the microscopic functional unit of the kidney.",
            0,
            "Nephron", "Neuron", "Alveolus", "Hepatocyte");

        AddMCQ("kidney_mcq_104", "Kidney", QuizDifficulty.Medium,
            "Which structure stores urine before it leaves the body?",
            "The urinary bladder stores urine before excretion.",
            3,
            "Kidney", "Ureter", "Renal pelvis", "Urinary bladder");

        AddMCQ("kidney_mcq_105", "Kidney", QuizDifficulty.Hard,
            "Which blood vessel brings blood into the kidney for filtration?",
            "The renal artery carries blood to the kidney.",
            2,
            "Renal vein", "Urethra", "Renal artery", "Inferior vena cava");

        AddMCQ("kidney_mcq_106", "Kidney", QuizDifficulty.Hard,
            "Which part of the nephron is mainly responsible for initial filtration?",
            "Initial filtration occurs in the glomerulus.",
            1,
            "Loop of Henle", "Glomerulus", "Collecting duct", "Ureter");

        AddTF("kidney_tf_101", "Kidney", QuizDifficulty.Easy,
            "The kidneys help regulate fluid balance.",
            "The kidneys regulate water, electrolytes, and waste removal.", true);

        AddTF("kidney_tf_102", "Kidney", QuizDifficulty.Easy,
            "The urethra carries urine from the kidney to the bladder.",
            "The ureter carries urine from kidney to bladder; the urethra carries urine out of the body.", false);

        AddTF("kidney_tf_103", "Kidney", QuizDifficulty.Medium,
            "The nephron is the functional unit of the kidney.",
            "Each kidney contains many nephrons that filter blood.", true);

        AddTF("kidney_tf_104", "Kidney", QuizDifficulty.Medium,
            "The kidneys are part of the respiratory system.",
            "The kidneys are organs of the urinary system.", false);

        AddTF("kidney_tf_105", "Kidney", QuizDifficulty.Hard,
            "The renal artery usually carries blood into the kidney.",
            "Blood enters the kidney through the renal artery.", true);

        AddTF("kidney_tf_106", "Kidney", QuizDifficulty.Hard,
            "Creatinine is unrelated to kidney function assessment.",
            "Creatinine is commonly used to assess kidney function.", false);


        AddMCQ("kidney_mcq_001", "Kidney", QuizDifficulty.Easy,
            "What is the main function of the kidneys?",
            "The kidneys filter blood, remove wastes, and regulate fluid and electrolyte balance.",
            3,
            "Produce bile", "Exchange gases", "Pump blood", "Filter blood and form urine");

        AddMCQ("kidney_mcq_002", "Kidney", QuizDifficulty.Easy,
            "What tube carries urine from the kidney to the bladder?",
            "The ureter carries urine from each kidney to the urinary bladder.",
            0,
            "Ureter", "Urethra", "Aorta", "Esophagus");

        AddMCQ("kidney_mcq_003", "Kidney", QuizDifficulty.Easy,
            "What is the functional unit of the kidney?",
            "The nephron is the microscopic functional unit that filters blood and forms urine.",
            1,
            "Neuron", "Nephron", "Alveolus", "Hepatocyte");

        AddMCQ("kidney_mcq_004", "Kidney", QuizDifficulty.Medium,
            "Which structure stores urine before excretion?",
            "The urinary bladder stores urine until voiding occurs.",
            2,
            "Kidney", "Ureter", "Urinary bladder", "Urethra");

        AddMCQ("kidney_mcq_005", "Kidney", QuizDifficulty.Medium,
            "Which substance level is commonly used to help assess kidney function?",
            "Creatinine is commonly used in assessing renal function.",
            1,
            "Bilirubin", "Creatinine", "Hemoglobin", "Amylase");

        AddMCQ("kidney_mcq_006", "Kidney", QuizDifficulty.Medium,
            "Which structure carries urine out of the body?",
            "The urethra carries urine from the bladder to the outside of the body.",
            3,
            "Ureter", "Renal artery", "Renal vein", "Urethra");

        AddMCQ("kidney_mcq_007", "Kidney", QuizDifficulty.Hard,
            "Which part of the nephron is responsible for initial blood filtration?",
            "Blood filtration begins in the glomerulus.",
            0,
            "Glomerulus", "Loop of Henle", "Collecting duct", "Ureter");

        AddMCQ("kidney_mcq_008", "Kidney", QuizDifficulty.Hard,
            "Which blood vessel brings unfiltered blood into the kidney?",
            "The renal artery carries blood to the kidney for filtration.",
            2,
            "Renal vein", "Ureter", "Renal artery", "Inferior vena cava");

        AddTF("kidney_tf_001", "Kidney", QuizDifficulty.Easy,
            "The kidneys help regulate fluid and electrolyte balance.",
            "The kidneys are essential in maintaining fluid volume and electrolyte levels.", true);

        AddTF("kidney_tf_002", "Kidney", QuizDifficulty.Easy,
            "The urethra carries urine from the kidney to the bladder.",
            "The ureter carries urine from kidney to bladder. The urethra carries urine from bladder to outside.", false);

        AddTF("kidney_tf_003", "Kidney", QuizDifficulty.Medium,
            "The nephron is the functional unit of the kidney.",
            "Each kidney contains many nephrons that filter blood and form urine.", true);

        AddTF("kidney_tf_004", "Kidney", QuizDifficulty.Medium,
            "The kidneys are part of the respiratory system.",
            "The kidneys belong to the urinary system.", false);

        AddCase("kidney_case_001", "Kidney", QuizDifficulty.Medium,
            "A patient has low urine output and rising creatinine. Which organ is most likely affected?",
            "Low urine output and elevated creatinine strongly suggest impaired kidney function.",
            2,
            "Liver", "Heart", "Kidney", "Lungs");

        AddCase("kidney_case_002", "Kidney", QuizDifficulty.Hard,
            "A patient has obstruction in the tube that connects the kidney to the bladder. Which structure is blocked?",
            "The ureter transports urine from kidney to bladder.",
            1,
            "Urethra", "Ureter", "Nephron", "Renal cortex");

        // =========================
        // LIVER
        // =========================
        AddMCQ("liver_mcq_101", "Liver", QuizDifficulty.Easy,
    "Which organ produces bile?",
    "The liver produces bile to help digest fats.",
    0,
    "Liver", "Kidney", "Heart", "Lungs");

        AddMCQ("liver_mcq_102", "Liver", QuizDifficulty.Easy,
            "Where is the liver located mainly?",
            "The liver is mainly found in the right upper abdomen.",
            2,
            "Pelvic cavity", "Left lower abdomen", "Right upper abdomen", "Cranial cavity");

        AddMCQ("liver_mcq_103", "Liver", QuizDifficulty.Medium,
            "Bile mainly helps digest which nutrient?",
            "Bile helps emulsify fats for digestion.",
            1,
            "Protein", "Fat", "Water", "Minerals");

        AddMCQ("liver_mcq_104", "Liver", QuizDifficulty.Medium,
            "Which organ stores bile produced by the liver?",
            "The gallbladder stores and concentrates bile.",
            3,
            "Pancreas", "Stomach", "Spleen", "Gallbladder");

        AddMCQ("liver_mcq_105", "Liver", QuizDifficulty.Hard,
            "Which vessel carries nutrient-rich blood from the intestines to the liver?",
            "The hepatic portal vein carries nutrient-rich blood to the liver.",
            2,
            "Aorta", "Renal artery", "Hepatic portal vein", "Pulmonary vein");

        AddMCQ("liver_mcq_106", "Liver", QuizDifficulty.Hard,
            "Which function is strongly associated with the liver?",
            "The liver has a major role in detoxification and metabolism.",
            1,
            "Gas exchange", "Detoxification", "Urine storage", "Heartbeat initiation");

        AddTF("liver_tf_101", "Liver", QuizDifficulty.Easy,
            "The liver produces bile.",
            "Bile is produced by the liver and helps digest fats.", true);

        AddTF("liver_tf_102", "Liver", QuizDifficulty.Easy,
            "The liver is the main organ for urine storage.",
            "Urine is stored in the urinary bladder, not the liver.", false);

        AddTF("liver_tf_103", "Liver", QuizDifficulty.Medium,
            "The liver plays a role in metabolism.",
            "The liver helps process nutrients and regulate metabolism.", true);

        AddTF("liver_tf_104", "Liver", QuizDifficulty.Medium,
            "The liver is located mainly in the left lower abdomen.",
            "The liver is mainly in the right upper abdomen.", false);

        AddTF("liver_tf_105", "Liver", QuizDifficulty.Hard,
            "The hepatic portal vein carries blood to the liver from digestive organs.",
            "This vessel transports nutrient-rich blood from the digestive tract to the liver.", true);

        AddTF("liver_tf_106", "Liver", QuizDifficulty.Hard,
            "Bile mainly digests carbohydrates.",
            "Bile mainly helps emulsify fats, not carbohydrates.", false);


        AddMCQ("liver_mcq_001", "Liver", QuizDifficulty.Easy,
            "What is a major function of the liver?",
            "The liver performs many functions including bile production, detoxification, and metabolism.",
            2,
            "Pump blood", "Store urine", "Produce bile", "Exchange oxygen");

        AddMCQ("liver_mcq_002", "Liver", QuizDifficulty.Easy,
            "Where is the liver located primarily?",
            "The liver is located mainly in the right upper quadrant of the abdomen.",
            0,
            "Right upper abdomen", "Left lower abdomen", "Pelvic cavity", "Thoracic cavity");

        AddMCQ("liver_mcq_003", "Liver", QuizDifficulty.Medium,
            "Bile produced by the liver helps in the digestion of which nutrient?",
            "Bile emulsifies fats to aid their digestion and absorption.",
            1,
            "Protein", "Fat", "Water", "Minerals");

        AddMCQ("liver_mcq_004", "Liver", QuizDifficulty.Medium,
            "Which organ stores and concentrates bile?",
            "The gallbladder stores and concentrates bile produced by the liver.",
            3,
            "Pancreas", "Stomach", "Spleen", "Gallbladder");

        AddMCQ("liver_mcq_005", "Liver", QuizDifficulty.Hard,
            "Which blood vessel carries nutrient-rich blood from the digestive tract to the liver?",
            "The hepatic portal vein carries nutrient-rich blood from the digestive organs to the liver.",
            2,
            "Hepatic artery", "Aorta", "Hepatic portal vein", "Inferior vena cava");

        AddMCQ("liver_mcq_006", "Liver", QuizDifficulty.Hard,
            "Which statement best describes detoxification by the liver?",
            "The liver processes and helps remove harmful substances from the bloodstream.",
            0,
            "It modifies and neutralizes harmful substances", "It stores oxygen", "It produces urine", "It initiates heartbeats");

        AddTF("liver_tf_001", "Liver", QuizDifficulty.Easy,
            "The liver produces bile.",
            "Bile is produced by the liver and aids in fat digestion.", true);

        AddTF("liver_tf_002", "Liver", QuizDifficulty.Easy,
            "The liver is the main organ that stores urine.",
            "Urine is stored in the urinary bladder, not the liver.", false);

        AddTF("liver_tf_003", "Liver", QuizDifficulty.Medium,
            "The liver plays a role in metabolism and detoxification.",
            "The liver is a major organ for metabolism, storage, and detoxification.", true);

        AddTF("liver_tf_004", "Liver", QuizDifficulty.Medium,
            "Bile mainly helps digest carbohydrates.",
            "Bile mainly helps emulsify fats, not carbohydrates.", false);

        AddCase("liver_case_001", "Liver", QuizDifficulty.Medium,
            "A patient has impaired bile production. Digestion of which nutrient is most affected?",
            "Bile is important for digestion and absorption of fats.",
            1,
            "Protein", "Fat", "Water", "Sodium");

        AddCase("liver_case_002", "Liver", QuizDifficulty.Hard,
            "A patient has disease affecting detoxification of substances in the blood. Which organ is most directly involved?",
            "The liver is the main organ responsible for detoxification.",
            0,
            "Liver", "Kidney", "Stomach", "Lung");

        // =========================
        // STOMACH
        // =========================
        AddMCQ("stomach_mcq_101", "Stomach", QuizDifficulty.Easy,
    "Which organ begins mechanical and chemical digestion of food?",
    "The stomach stores food and begins digestion.",
    1,
    "Kidney", "Stomach", "Lung", "Heart");

        AddMCQ("stomach_mcq_102", "Stomach", QuizDifficulty.Easy,
            "Which acid is found in the stomach?",
            "Hydrochloric acid helps in digestion in the stomach.",
            0,
            "Hydrochloric acid", "Sulfuric acid", "Nitric acid", "Acetic acid");

        AddMCQ("stomach_mcq_103", "Stomach", QuizDifficulty.Medium,
            "Which enzyme begins protein digestion in the stomach?",
            "Pepsin is one of the main enzymes involved in protein digestion in the stomach.",
            2,
            "Amylase", "Lipase", "Pepsin", "Trypsin");

        AddMCQ("stomach_mcq_104", "Stomach", QuizDifficulty.Medium,
            "Food enters the stomach from which structure?",
            "The esophagus transports food into the stomach.",
            3,
            "Duodenum", "Jejunum", "Ileum", "Esophagus");

        AddMCQ("stomach_mcq_105", "Stomach", QuizDifficulty.Hard,
            "What is the semi-liquid mixture formed in the stomach called?",
            "Chyme is the partially digested semi-fluid mass in the stomach.",
            1,
            "Bolus", "Chyme", "Bile", "Plasma");

        AddMCQ("stomach_mcq_106", "Stomach", QuizDifficulty.Hard,
            "Which part of the digestive tract follows the stomach?",
            "The duodenum is the first part of the small intestine after the stomach.",
            0,
            "Duodenum", "Rectum", "Colon", "Esophagus");

        AddTF("stomach_tf_101", "Stomach", QuizDifficulty.Easy,
            "The stomach is part of the digestive system.",
            "The stomach is a major digestive organ.", true);

        AddTF("stomach_tf_102", "Stomach", QuizDifficulty.Easy,
            "The stomach is the main site of gas exchange.",
            "Gas exchange occurs in the lungs, not in the stomach.", false);

        AddTF("stomach_tf_103", "Stomach", QuizDifficulty.Medium,
            "Pepsin helps digest proteins in the stomach.",
            "Pepsin is a digestive enzyme involved in protein breakdown.", true);

        AddTF("stomach_tf_104", "Stomach", QuizDifficulty.Medium,
            "Food normally enters the stomach from the trachea.",
            "Food enters through the esophagus, not the trachea.", false);

        AddTF("stomach_tf_105", "Stomach", QuizDifficulty.Hard,
            "Hydrochloric acid helps create an acidic environment in the stomach.",
            "The acidic environment supports digestion and enzyme activity.", true);

        AddTF("stomach_tf_106", "Stomach", QuizDifficulty.Hard,
            "The stomach stores urine before excretion.",
            "Urine is stored in the bladder, not the stomach.", false);



        AddMCQ("stomach_mcq_001", "Stomach", QuizDifficulty.Easy,
            "What is the main function of the stomach?",
            "The stomach stores food temporarily and begins mechanical and chemical digestion.",
            2,
            "Filter blood", "Produce urine", "Digest food", "Exchange gases");

        AddMCQ("stomach_mcq_002", "Stomach", QuizDifficulty.Easy,
            "Which acid is secreted in the stomach?",
            "Hydrochloric acid is secreted by the stomach to aid digestion.",
            0,
            "Hydrochloric acid", "Acetic acid", "Carbonic acid", "Lactic acid");

        AddMCQ("stomach_mcq_003", "Stomach", QuizDifficulty.Medium,
            "Which substance in the stomach begins protein digestion?",
            "Pepsin is an enzyme in the stomach that starts digestion of proteins.",
            1,
            "Amylase", "Pepsin", "Lipase", "Trypsin");

        AddMCQ("stomach_mcq_004", "Stomach", QuizDifficulty.Medium,
            "The stomach connects superiorly to which structure?",
            "Food enters the stomach from the esophagus.",
            3,
            "Duodenum", "Jejunum", "Ileum", "Esophagus");

        AddMCQ("stomach_mcq_005", "Stomach", QuizDifficulty.Hard,
            "What is the semi-liquid mixture of partially digested food in the stomach called?",
            "Chyme is the semi-fluid mass formed in the stomach during digestion.",
            2,
            "Bile", "Bolus", "Chyme", "Plasma");

        AddTF("stomach_tf_001", "Stomach", QuizDifficulty.Easy,
            "The stomach is part of the digestive system.",
            "The stomach is a major digestive organ.", true);

        AddTF("stomach_tf_002", "Stomach", QuizDifficulty.Easy,
            "The stomach is the main site of water reabsorption.",
            "Most water reabsorption occurs in the intestines, especially the large intestine.", false);

        AddTF("stomach_tf_003", "Stomach", QuizDifficulty.Medium,
            "Pepsin helps break down proteins in the stomach.",
            "Pepsin is an important enzyme for protein digestion in the stomach.", true);

        AddTF("stomach_tf_004", "Stomach", QuizDifficulty.Medium,
            "The stomach receives food directly from the trachea.",
            "Food passes through the esophagus, not the trachea, into the stomach.", false);

        AddCase("stomach_case_001", "Stomach", QuizDifficulty.Medium,
            "A patient has irritation of the stomach lining from excessive acid. Which organ is directly affected?",
            "Excessive acid can irritate the gastric mucosa of the stomach.",
            1,
            "Liver", "Stomach", "Kidney", "Heart");

        AddCase("stomach_case_002", "Stomach", QuizDifficulty.Hard,
            "A patient has impaired protein digestion in the stomach due to low pepsin activity. Which digestive process is reduced?",
            "Pepsin specifically helps digest proteins in the stomach.",
            0,
            "Protein digestion", "Fat emulsification", "Gas exchange", "Urine concentration");

        // =========================
        // INTESTINES
        // =========================
        AddMCQ("intestine_mcq_101", "Intestines", QuizDifficulty.Easy,
    "Which part of the digestive tract absorbs most nutrients?",
    "Most nutrient absorption occurs in the small intestine.",
    0,
    "Small intestine", "Large intestine", "Esophagus", "Rectum");

        AddMCQ("intestine_mcq_102", "Intestines", QuizDifficulty.Easy,
            "Which part of the bowel mainly absorbs water?",
            "The large intestine absorbs water and helps form feces.",
            1,
            "Small intestine", "Large intestine", "Stomach", "Liver");

        AddMCQ("intestine_mcq_103", "Intestines", QuizDifficulty.Medium,
            "Which is the first part of the small intestine?",
            "The duodenum is the first part of the small intestine.",
            2,
            "Jejunum", "Ileum", "Duodenum", "Colon");

        AddMCQ("intestine_mcq_104", "Intestines", QuizDifficulty.Medium,
            "Which structures increase surface area for absorption?",
            "Villi help increase surface area in the small intestine.",
            3,
            "Alveoli", "Bronchi", "Nephrons", "Villi");

        AddMCQ("intestine_mcq_105", "Intestines", QuizDifficulty.Hard,
            "Which part of the large intestine is attached to the appendix?",
            "The appendix is attached to the cecum.",
            0,
            "Cecum", "Rectum", "Sigmoid colon", "Jejunum");

        AddMCQ("intestine_mcq_106", "Intestines", QuizDifficulty.Hard,
            "Which section follows the stomach in the digestive tract?",
            "The duodenum comes after the stomach.",
            1,
            "Colon", "Duodenum", "Rectum", "Appendix");

        AddTF("intestine_tf_101", "Intestines", QuizDifficulty.Easy,
            "Most nutrient absorption occurs in the small intestine.",
            "The small intestine is the primary site of nutrient absorption.", true);

        AddTF("intestine_tf_102", "Intestines", QuizDifficulty.Easy,
            "The large intestine is the main site of gas exchange.",
            "Gas exchange occurs in the lungs, not the intestines.", false);

        AddTF("intestine_tf_103", "Intestines", QuizDifficulty.Medium,
            "Villi increase absorptive surface area.",
            "Villi help increase the surface area available for nutrient absorption.", true);

        AddTF("intestine_tf_104", "Intestines", QuizDifficulty.Medium,
            "The duodenum is part of the large intestine.",
            "The duodenum is part of the small intestine.", false);

        AddTF("intestine_tf_105", "Intestines", QuizDifficulty.Hard,
            "The large intestine helps absorb water.",
            "Water absorption is one of the major functions of the large intestine.", true);

        AddTF("intestine_tf_106", "Intestines", QuizDifficulty.Hard,
            "The appendix is attached to the liver.",
            "The appendix is attached to the cecum, not the liver.", false);


        AddMCQ("intestine_mcq_001", "Intestines", QuizDifficulty.Easy,
            "Which part of the digestive tract absorbs most nutrients?",
            "Most nutrient absorption occurs in the small intestine.",
            0,
            "Small intestine", "Large intestine", "Esophagus", "Rectum");

        AddMCQ("intestine_mcq_002", "Intestines", QuizDifficulty.Easy,
            "Which part of the intestine is mainly involved in water absorption?",
            "The large intestine absorbs water and helps form feces.",
            1,
            "Small intestine", "Large intestine", "Stomach", "Gallbladder");

        AddMCQ("intestine_mcq_003", "Intestines", QuizDifficulty.Medium,
            "Which is the first part of the small intestine?",
            "The duodenum is the first section of the small intestine.",
            2,
            "Jejunum", "Ileum", "Duodenum", "Cecum");

        AddMCQ("intestine_mcq_004", "Intestines", QuizDifficulty.Medium,
            "Which structure increases surface area for absorption in the small intestine?",
            "Villi increase the surface area available for absorption.",
            3,
            "Alveoli", "Glomeruli", "Bronchioles", "Villi");

        AddMCQ("intestine_mcq_005", "Intestines", QuizDifficulty.Hard,
            "Which part of the digestive tract connects the stomach to the small intestine?",
            "The pyloric end of the stomach opens into the duodenum, the first part of the small intestine.",
            1,
            "Rectum", "Duodenum", "Colon", "Cecum");

        AddMCQ("intestine_mcq_006", "Intestines", QuizDifficulty.Hard,
            "Which segment of the large intestine is commonly associated with the appendix?",
            "The appendix is attached to the cecum.",
            0,
            "Cecum", "Sigmoid colon", "Rectum", "Jejunum");

        AddTF("intestine_tf_001", "Intestines", QuizDifficulty.Easy,
            "Most nutrient absorption occurs in the small intestine.",
            "The small intestine is the main site of nutrient absorption.", true);

        AddTF("intestine_tf_002", "Intestines", QuizDifficulty.Easy,
            "The large intestine is the primary site of oxygen exchange.",
            "Oxygen exchange happens in the lungs, not in the intestines.", false);

        AddTF("intestine_tf_003", "Intestines", QuizDifficulty.Medium,
            "Villi help increase the absorptive surface area of the small intestine.",
            "Villi and microvilli greatly increase absorptive area.", true);

        AddTF("intestine_tf_004", "Intestines", QuizDifficulty.Medium,
            "The duodenum is part of the large intestine.",
            "The duodenum is the first part of the small intestine.", false);

        AddCase("intestine_case_001", "Intestines", QuizDifficulty.Medium,
            "A patient has poor nutrient absorption due to disease affecting intestinal villi. Which organ region is most affected?",
            "Villi are found in the small intestine and are essential for nutrient absorption.",
            0,
            "Small intestine", "Large intestine", "Esophagus", "Rectum");

        AddCase("intestine_case_002", "Intestines", QuizDifficulty.Hard,
            "A patient has severe dehydration related to reduced water absorption in the bowel. Which area is most directly involved?",
            "The large intestine is important for water absorption.",
            2,
            "Stomach", "Liver", "Large intestine", "Gallbladder");

        // =========================
        // GENERAL / NURSING ANATOMY
        // =========================
        AddMCQ("gen_mcq_101", "General", QuizDifficulty.Easy,
    "Which body cavity contains the heart and lungs?",
    "The thoracic cavity contains the heart and lungs.",
    2,
    "Abdominal cavity", "Pelvic cavity", "Thoracic cavity", "Cranial cavity");

        AddMCQ("gen_mcq_102", "General", QuizDifficulty.Medium,
            "Which term means closer to the point of attachment?",
            "Proximal means closer to the point of origin or attachment.",
            1,
            "Distal", "Proximal", "Superior", "Posterior");

        AddMCQ("gen_mcq_103", "General", QuizDifficulty.Hard,
            "Which plane divides the body into upper and lower parts?",
            "The transverse plane divides the body into superior and inferior parts.",
            0,
            "Transverse plane", "Sagittal plane", "Frontal plane", "Oblique plane");

        AddTF("gen_tf_101", "General", QuizDifficulty.Easy,
            "The thoracic cavity contains the lungs.",
            "The lungs are located in the thoracic cavity.", true);

        AddTF("gen_tf_102", "General", QuizDifficulty.Medium,
            "Distal means nearer to the trunk.",
            "Distal means farther from the trunk or point of attachment.", false);

        AddTF("gen_tf_103", "General", QuizDifficulty.Hard,
            "The anatomical position includes palms facing forward.",
            "In anatomical position, the body is upright with palms forward.", true);



        AddMCQ("gen_mcq_001", "General", QuizDifficulty.Easy,
            "Which body system transports oxygen, nutrients, and wastes throughout the body?",
            "The circulatory or cardiovascular system transports blood and dissolved materials throughout the body.",
            1,
            "Digestive system", "Circulatory system", "Nervous system", "Urinary system");

        AddMCQ("gen_mcq_002", "General", QuizDifficulty.Easy,
            "Which body cavity contains the lungs?",
            "The lungs are located in the thoracic cavity.",
            2,
            "Pelvic cavity", "Abdominal cavity", "Thoracic cavity", "Cranial cavity");

        AddMCQ("gen_mcq_003", "General", QuizDifficulty.Easy,
            "Which body cavity contains the urinary bladder?",
            "The urinary bladder is located in the pelvic cavity.",
            3,
            "Thoracic cavity", "Cranial cavity", "Spinal cavity", "Pelvic cavity");

        AddMCQ("gen_mcq_004", "General", QuizDifficulty.Medium,
            "Which term means toward the head?",
            "Superior means toward the head or upper part of the body.",
            0,
            "Superior", "Inferior", "Distal", "Posterior");

        AddMCQ("gen_mcq_005", "General", QuizDifficulty.Medium,
            "Which term means farther from the point of attachment?",
            "Distal means farther from the point of origin or attachment.",
            2,
            "Medial", "Proximal", "Distal", "Superficial");

        AddMCQ("gen_mcq_006", "General", QuizDifficulty.Medium,
            "Which position is commonly used as the standard anatomical reference?",
            "The anatomical position is the standard reference position used in anatomy.",
            1,
            "Prone position", "Anatomical position", "Trendelenburg position", "Sims' position");

        AddMCQ("gen_mcq_007", "General", QuizDifficulty.Hard,
            "Which plane divides the body into right and left portions?",
            "The sagittal plane divides the body into right and left parts.",
            0,
            "Sagittal plane", "Frontal plane", "Transverse plane", "Oblique plane");

        AddMCQ("gen_mcq_008", "General", QuizDifficulty.Hard,
            "Which plane divides the body into anterior and posterior portions?",
            "The frontal or coronal plane divides the body into front and back portions.",
            1,
            "Sagittal plane", "Frontal plane", "Transverse plane", "Median plane");

        AddTF("gen_tf_001", "General", QuizDifficulty.Easy,
            "The thoracic cavity contains the heart and lungs.",
            "The thoracic cavity houses both the heart and lungs.", true);

        AddTF("gen_tf_002", "General", QuizDifficulty.Easy,
            "Distal means closer to the point of attachment.",
            "Distal means farther, while proximal means closer.", false);

        AddTF("gen_tf_003", "General", QuizDifficulty.Medium,
            "The anatomical position includes the palms facing forward.",
            "In anatomical position, the body is upright with palms facing forward.", true);

        AddTF("gen_tf_004", "General", QuizDifficulty.Medium,
            "The transverse plane divides the body into right and left sections.",
            "The transverse plane divides the body into upper and lower portions.", false);

        AddCase("gen_case_001", "General", QuizDifficulty.Medium,
            "A nurse documents that pain is located in the right upper quadrant. Which organ is commonly found in that region?",
            "The liver is primarily located in the right upper quadrant.",
            0,
            "Liver", "Urinary bladder", "Sigmoid colon", "Appendix");

        AddCase("gen_case_002", "General", QuizDifficulty.Hard,
            "A nurse explains that an injury is distal to the elbow. What does distal mean in this context?",
            "Distal means farther away from the trunk or point of attachment.",
            2,
            "Closer to the trunk", "Toward the midline", "Farther from the elbow's attachment point", "Toward the head");

        Debug.Log($"Quiz database seeded successfully. Total questions: {targetDatabase.questions.Count}");

#if UNITY_EDITOR
        UnityEditor.EditorUtility.SetDirty(targetDatabase);
        UnityEditor.AssetDatabase.SaveAssets();
#endif
    }

    private void AddMCQ(
        string id,
        string organ,
        QuizDifficulty difficulty,
        string questionText,
        string rationale,
        int correctAnswerIndex,
        params string[] choices)
    {
        QuizQuestion q = new QuizQuestion
        {
            id = id,
            organ = organ,
            mode = QuizMode.MCQ,
            difficulty = difficulty,
            questionText = questionText,
            rationale = rationale,
            correctAnswerIndex = correctAnswerIndex,
            choices = new List<string>(choices)
        };

        targetDatabase.questions.Add(q);
    }

    private void AddTF(
        string id,
        string organ,
        QuizDifficulty difficulty,
        string statement,
        string rationale,
        bool isTrue)
    {
        QuizQuestion q = new QuizQuestion
        {
            id = id,
            organ = organ,
            mode = QuizMode.TrueFalse,
            difficulty = difficulty,
            questionText = statement,
            rationale = rationale,
            correctAnswerIndex = isTrue ? 0 : 1,
            choices = new List<string> { "True", "False" }
        };

        targetDatabase.questions.Add(q);
    }

    private void AddCase(
        string id,
        string organ,
        QuizDifficulty difficulty,
        string questionText,
        string rationale,
        int correctAnswerIndex,
        params string[] choices)
    {
        QuizQuestion q = new QuizQuestion
        {
            id = id,
            organ = organ,
            mode = QuizMode.CaseBased,
            difficulty = difficulty,
            questionText = questionText,
            rationale = rationale,
            correctAnswerIndex = correctAnswerIndex,
            choices = new List<string>(choices)
        };

        targetDatabase.questions.Add(q);
    }
}