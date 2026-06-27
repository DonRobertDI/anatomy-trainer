import { useEffect, useMemo, useRef, useState } from 'react';
import { useParams, useNavigate, useSearchParams, Link } from 'react-router-dom';
import {
  doc,
  getDoc,
  collection,
  addDoc,
  updateDoc,
  serverTimestamp,
  getDocs,
  increment,
  writeBatch,
  query,
  where,
  Timestamp,
} from 'firebase/firestore';
import { onAuthStateChanged, type User } from 'firebase/auth';
import { db, auth } from '../firebase';
import {
  ArrowLeft,
  Save,
  Plus,
  Trash2,
  CheckCircle2,
  HelpCircle,
  Loader2,
  Copy,
  CalendarClock,
  X,
  AlertCircle,
} from 'lucide-react';
import { motion } from 'motion/react';
import { cn } from '../lib/utils';
import { Question, QuestionType, TopicTag } from '../types';
import CustomSelect from '../components/CustomSelect';

type QuizQuestion = Question & {
  points?: number;
  clientId?: string;
  correctAnswerIndex?: number;
};

type ThemeMode = 'light' | 'dark';
type PublishMode = 'draft' | 'published' | 'scheduled';
type DialogTone = 'info' | 'success' | 'error';

const TOPIC_OPTIONS: { value: TopicTag | ''; label: string }[] = [
  { value: '', label: 'Select topic' },
  { value: 'Anatomy', label: 'Anatomy' },
  { value: 'Physiology', label: 'Physiology' },
  { value: 'Function', label: 'Function' },
  { value: 'Location', label: 'Location' },
  { value: 'BloodSupply', label: 'Blood Supply' },
  { value: 'Hormones', label: 'Hormones' },
  { value: 'Disorders', label: 'Disorders' },
  { value: 'SignsAndSymptoms', label: 'Signs and Symptoms' },
  { value: 'Diagnosis', label: 'Diagnosis' },
  { value: 'Treatment', label: 'Treatment' },
  { value: 'ClinicalSignificance', label: 'Clinical Significance' },
  { value: 'Other', label: 'Other' },
];

export default function QuizBuilder() {
  const { quizId } = useParams();
  const [searchParams] = useSearchParams();
  const classIdParam = searchParams.get('classId');

  const navigate = useNavigate();
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [copying, setCopying] = useState(false);
  const [classes, setClasses] = useState<any[]>([]);
  const [theme, setTheme] = useState<ThemeMode>('dark');
  const [pendingScrollId, setPendingScrollId] = useState<string | null>(null);
  const [showCopyDialog, setShowCopyDialog] = useState(false);

  const [showFeedbackDialog, setShowFeedbackDialog] = useState(false);
  const [feedbackDialog, setFeedbackDialog] = useState({
    title: '',
    message: '',
    tone: 'info' as DialogTone,
  });

  const [showDuplicateTitleDialog, setShowDuplicateTitleDialog] = useState(false);
  const [suggestedDuplicateTitle, setSuggestedDuplicateTitle] = useState('');
  const [pendingSavePublish, setPendingSavePublish] = useState(false);

  const questionRefs = useRef<Record<string, HTMLDivElement | null>>({});

  const [quizData, setQuizData] = useState({
    title: '',
    description: '',
    classId: classIdParam || '',
    isTimed: false,
    duration: 30,
    status: 'draft' as 'draft' | 'published',
    deadlineAt: '',
    scheduledPublishAt: '',
    defaultTopicTag: '' as TopicTag | '',
    defaultCustomTopic: '',
  });

  const [copyData, setCopyData] = useState({
    targetClassId: '',
    title: '',
    publishMode: 'draft' as PublishMode,
    scheduledPublishAt: '',
    copyDeadline: false,
  });

  const [questions, setQuestions] = useState<QuizQuestion[]>([]);

  const isDark = theme === 'dark';

  const openDialog = (title: string, message: string, tone: DialogTone = 'info') => {
    setFeedbackDialog({ title, message, tone });
    setShowFeedbackDialog(true);
  };

  useEffect(() => {
    const syncTheme = () => {
      const currentTheme =
        (document.documentElement.getAttribute('data-theme') as ThemeMode) || 'dark';
      setTheme(currentTheme);
    };

    syncTheme();

    const observer = new MutationObserver(syncTheme);
    observer.observe(document.documentElement, {
      attributes: true,
      attributeFilter: ['data-theme'],
    });

    return () => observer.disconnect();
  }, []);

  useEffect(() => {
    if (!pendingScrollId) return;

    const target = questionRefs.current[pendingScrollId];
    if (!target) return;

    const frame = requestAnimationFrame(() => {
      target.scrollIntoView({ behavior: 'smooth', block: 'start' });

      window.setTimeout(() => {
        const firstInput = target.querySelector(
          'input, textarea, button[role="combobox"]'
        ) as HTMLElement | null;
        firstInput?.focus?.();
      }, 250);

      setPendingScrollId(null);
    });

    return () => cancelAnimationFrame(frame);
  }, [questions, pendingScrollId]);

  const generateClientId = () => {
    return `q_${Date.now()}_${Math.random().toString(36).slice(2, 10)}`;
  };

  const normalizeTitle = (title: string) => title.trim().toLowerCase();

  const generateCopyTitle = (originalTitle: string, existingTitles: string[]) => {
    const base = originalTitle.trim();
    const normalizedExisting = existingTitles.map(normalizeTitle);

    const firstCopy = `${base} (Copy)`;
    if (!normalizedExisting.includes(normalizeTitle(firstCopy))) {
      return firstCopy;
    }

    let counter = 2;
    while (
      normalizedExisting.includes(normalizeTitle(`${base} (Copy ${counter})`))
    ) {
      counter++;
    }

    return `${base} (Copy ${counter})`;
  };

  const generateNumberedTitle = (originalTitle: string, existingTitles: string[]) => {
    const base = originalTitle.trim();
    const normalizedExisting = existingTitles.map(normalizeTitle);

    if (!normalizedExisting.includes(normalizeTitle(base))) {
      return base;
    }

    let counter = 2;
    while (normalizedExisting.includes(normalizeTitle(`${base} (${counter})`))) {
      counter++;
    }

    return `${base} (${counter})`;
  };

  const createEmptyQuestion = (type: QuestionType, order: number): QuizQuestion => ({
    type,
    order,
    text: '',
    correctAnswer: type === 'tf' ? 'true' : '',
    options: type === 'mcq' ? ['', '', '', ''] : [],
    correctAnswerIndex: type === 'mcq' ? -1 : undefined,
    caseTitle: '',
    scenario: '',
    manuallyGraded: type === 'case_study',
    points: type === 'case_study' ? 5 : 1,
    acceptedAnswers: type === 'identification' ? [] : undefined,
    topicTag: '' as any,
    customTopic: '',
    clientId: generateClientId(),
  });

  const fetchClasses = async (user: User) => {
    try {
      const q = query(
        collection(db, 'classes'),
        where('instructorId', '==', user.uid)
      );
      const snapshot = await getDocs(q);
      setClasses(snapshot.docs.map((doc) => ({ id: doc.id, ...doc.data() } as any)));
    } catch (error) {
      console.error('Error fetching classes:', error);
      openDialog(
        'Unable to load classes',
        'There was a problem loading your classes. Please refresh the page and try again.',
        'error'
      );
    }
  };

  const toDatetimeLocalString = (value: any) => {
    if (!value) return '';

    let date: Date | null = null;

    if (value instanceof Timestamp) {
      date = value.toDate();
    } else if (value?.toDate) {
      date = value.toDate();
    } else if (value instanceof Date) {
      date = value;
    } else if (typeof value === 'string' || typeof value === 'number') {
      const parsed = new Date(value);
      if (!Number.isNaN(parsed.getTime())) date = parsed;
    }

    if (!date) return '';

    const pad = (n: number) => String(n).padStart(2, '0');

    const year = date.getFullYear();
    const month = pad(date.getMonth() + 1);
    const day = pad(date.getDate());
    const hours = pad(date.getHours());
    const minutes = pad(date.getMinutes());

    return `${year}-${month}-${day}T${hours}:${minutes}`;
  };

  const fetchQuizDetails = async () => {
    if (!quizId || !classIdParam) return;

    try {
      const quizDoc = await getDoc(doc(db, 'classes', classIdParam, 'quizzes', quizId));

      if (quizDoc.exists()) {
        const data = quizDoc.data();

        setQuizData({
          title: data.title || '',
          description: data.description || '',
          classId: classIdParam,
          isTimed: data.isTimed || false,
          duration: data.duration || 30,
          status: data.status || 'draft',
          deadlineAt: toDatetimeLocalString(data.deadlineAt),
          scheduledPublishAt: toDatetimeLocalString(data.scheduledPublishAt),
          defaultTopicTag: data.defaultTopicTag || '',
          defaultCustomTopic: data.defaultCustomTopic || '',
        });

        const questionsSnapshot = await getDocs(
          collection(db, 'classes', classIdParam, 'quizzes', quizId, 'questions')
        );

        const questionsList = questionsSnapshot.docs.map((docSnap) => {
          const data = docSnap.data() as any;
          const rawQuestion = {
            id: docSnap.id,
            clientId: docSnap.id,
            ...data,
            points: Number(data.points ?? 1),
            topicTag: data.topicTag || '',
            customTopic: data.customTopic || '',
            correctAnswerIndex:
              typeof data.correctAnswerIndex === 'number'
                ? data.correctAnswerIndex
                : Number.isFinite(Number(data.correctAnswerIndex))
                  ? Number(data.correctAnswerIndex)
                  : undefined,
          } as QuizQuestion;

          return normalizeMcqQuestion(rawQuestion);
        });

        setQuestions(questionsList.sort((a, b) => a.order - b.order));
      }
    } catch (error) {
      console.error('Error fetching quiz details:', error);
      openDialog(
        'Unable to load quiz',
        'There was a problem loading this quiz. Please go back and try again.',
        'error'
      );
    }
  };

  useEffect(() => {
    let active = true;

    const unsubscribe = onAuthStateChanged(auth, async (user) => {
      if (!active) return;

      if (!user) {
        setClasses([]);
        setLoading(false);
        return;
      }

      setLoading(true);

      await fetchClasses(user);

      if (quizId && classIdParam) {
        await fetchQuizDetails();
      }

      if (active) {
        setLoading(false);
      }
    });

    return () => {
      active = false;
      unsubscribe();
    };
  }, [quizId, classIdParam]);

  const addQuestion = (type: QuestionType, insertAfterIndex?: number) => {
    const newQuestion = createEmptyQuestion(type, questions.length);

    setQuestions((prev) => {
      const insertIndex =
        typeof insertAfterIndex === 'number' ? insertAfterIndex + 1 : prev.length;

      const next = [...prev];
      next.splice(insertIndex, 0, newQuestion);

      return next.map((q, i) => ({
        ...q,
        order: i,
      }));
    });

    setPendingScrollId(newQuestion.clientId || null);
  };

  const updateQuestion = (index: number, updates: Partial<QuizQuestion>) => {
    const newQuestions = [...questions];
    newQuestions[index] = { ...newQuestions[index], ...updates };
    setQuestions(newQuestions);
  };

  const deleteQuestion = (index: number) => {
    const newQuestions = questions
      .filter((_, i) => i !== index)
      .map((q, i) => ({ ...q, order: i }));

    setQuestions(newQuestions);
  };

  const getSafePoints = (value: unknown) => {
    const parsed = Number(value);
    return Number.isFinite(parsed) && parsed > 0 ? parsed : 1;
  };

  const getQuestionPoints = (q: QuizQuestion) => {
    return q.type === 'case_study' ? getSafePoints(q.points) : 1;
  };

  const getMcqCorrectAnswerIndex = (q: QuizQuestion) => {
    if (q.type !== 'mcq') return -1;

    const options = q.options || [];

    if (Number.isInteger(q.correctAnswerIndex)) {
      const idx = Number(q.correctAnswerIndex);
      if (idx >= 0 && idx < options.length) return idx;
    }

    if (q.correctAnswer) {
      const found = options.findIndex((opt) => opt === q.correctAnswer);
      if (found >= 0) return found;
    }

    return -1;
  };

  const normalizeMcqQuestion = (q: QuizQuestion): QuizQuestion => {
    if (q.type !== 'mcq') return q;

    const options = q.options || ['', '', '', ''];
    const correctAnswerIndex = getMcqCorrectAnswerIndex({ ...q, options });
    const correctAnswer =
      correctAnswerIndex >= 0 && options[correctAnswerIndex]
        ? options[correctAnswerIndex]
        : '';

    return {
      ...q,
      options,
      correctAnswerIndex,
      correctAnswer,
    };
  };

  const validateQuizLevelTopic = () => {
    if (!quizData.defaultTopicTag) {
      openDialog(
        'Default topic required',
        'Please select a default topic for the quiz before saving.',
        'error'
      );
      return false;
    }

    if (quizData.defaultTopicTag === 'Other' && !quizData.defaultCustomTopic.trim()) {
      openDialog(
        'Custom topic required',
        'Please enter a custom default topic when the quiz topic is set to Other.',
        'error'
      );
      return false;
    }

    return true;
  };

  const validateQuestions = () => {
    for (let i = 0; i < questions.length; i++) {
      const q = questions[i];

      if (q.topicTag === 'Other' && !q.customTopic?.trim()) {
        openDialog(
          `Question ${i + 1} needs a custom topic`,
          'Please enter a custom topic when Override Topic is set to Other.',
          'error'
        );
        return false;
      }

      if (q.type === 'mcq') {
        if (!q.text?.trim()) {
          openDialog(
            `Question ${i + 1} is incomplete`,
            'Please enter the question text for this multiple choice question.',
            'error'
          );
          return false;
        }

        if (!q.options || q.options.length < 4 || q.options.some((opt) => !opt?.trim())) {
          openDialog(
            `Question ${i + 1} is incomplete`,
            'Please complete all four options for this multiple choice question.',
            'error'
          );
          return false;
        }

        const correctIndex = getMcqCorrectAnswerIndex(q);

        if (correctIndex < 0 || !q.options[correctIndex]?.trim()) {
          openDialog(
            `Question ${i + 1} has no correct answer selected`,
            'Please click the selector circle beside one of the choices before saving this multiple choice question.',
            'error'
          );
          return false;
        }

        if ((q.correctAnswer || '') !== q.options[correctIndex]) {
          openDialog(
            `Question ${i + 1} is invalid`,
            'The selected correct answer must match the selected choice. Please select the correct answer again.',
            'error'
          );
          return false;
        }
      }

      if (q.type === 'tf') {
        if (!q.text?.trim()) {
          openDialog(
            `Question ${i + 1} is incomplete`,
            'Please enter the statement for this True or False question.',
            'error'
          );
          return false;
        }
      }

      if (q.type === 'identification') {
        if (!q.text?.trim()) {
          openDialog(
            `Question ${i + 1} is incomplete`,
            'Please enter the question text for this identification item.',
            'error'
          );
          return false;
        }

        if (!q.correctAnswer?.trim()) {
          openDialog(
            `Question ${i + 1} is incomplete`,
            'Please enter the correct answer for this identification item.',
            'error'
          );
          return false;
        }
      }

      if (q.type === 'case_study') {
        if (!q.caseTitle?.trim()) {
          openDialog(
            `Question ${i + 1} is incomplete`,
            'Please enter the case study title.',
            'error'
          );
          return false;
        }

        if (!q.scenario?.trim()) {
          openDialog(
            `Question ${i + 1} is incomplete`,
            'Please enter the scenario for this case study.',
            'error'
          );
          return false;
        }
      }
    }

    return true;
  };

  const validateScheduledPublish = (value: string, label = 'scheduled publish') => {
    if (!value) return true;

    const selectedDate = new Date(value);
    if (Number.isNaN(selectedDate.getTime())) {
      openDialog(
        'Invalid date and time',
        `Please enter a valid ${label} date and time.`,
        'error'
      );
      return false;
    }

    if (selectedDate.getTime() <= Date.now()) {
      openDialog(
        'Choose a future date',
        `Please choose a future date and time for ${label}.`,
        'error'
      );
      return false;
    }

    return true;
  };

  const buildQuizPayload = (
    mode: PublishMode,
    options?: {
      copyDeadline?: boolean;
      titleOverride?: string;
      targetClassId?: string;
      scheduledPublishAt?: string;
    }
  ) => {
    const totalPoints = questions.reduce((sum, q) => sum + getQuestionPoints(q), 0);
    const scheduledValue = options?.scheduledPublishAt ?? quizData.scheduledPublishAt;

    const payload: any = {
      title: options?.titleOverride?.trim() || quizData.title,
      description: quizData.description,
      classId: options?.targetClassId || quizData.classId,
      isTimed: quizData.isTimed,
      duration: quizData.duration,
      questionCount: questions.length,
      totalPoints,
      updatedAt: serverTimestamp(),
      defaultTopicTag: quizData.defaultTopicTag || '',
      defaultCustomTopic:
        quizData.defaultTopicTag === 'Other'
          ? quizData.defaultCustomTopic.trim()
          : '',
      deadlineAt:
        options?.copyDeadline === false
          ? null
          : quizData.deadlineAt
            ? new Date(quizData.deadlineAt)
            : null,
    };

    if (mode === 'published') {
      payload.status = 'published';
      payload.publishedAt = serverTimestamp();
      payload.scheduledPublishAt = null;
    } else if (mode === 'scheduled') {
      payload.status = 'draft';
      payload.scheduledPublishAt = scheduledValue ? new Date(scheduledValue) : null;
      payload.publishedAt = null;
    } else {
      payload.status = 'draft';
      payload.scheduledPublishAt = scheduledValue ? new Date(scheduledValue) : null;
      payload.publishedAt = null;
    }

    return payload;
  };

  const writeQuestionsBatch = (
    batch: ReturnType<typeof writeBatch>,
    targetClassId: string,
    targetQuizId: string
  ) => {
    questions.forEach((q, i) => {
      const qRef = doc(
        collection(db, 'classes', targetClassId, 'quizzes', targetQuizId, 'questions')
      );

      const questionData: any = {
        type: q.type,
        order: i,
        manuallyGraded: !!q.manuallyGraded,
        points: getQuestionPoints(q),
        topicTag: q.topicTag || '',
        customTopic: q.topicTag === 'Other' ? (q.customTopic || '').trim() : '',
      };

      if (q.type === 'mcq') {
        const normalized = normalizeMcqQuestion(q);
        const options = (normalized.options || []).map((opt) => opt || '');

        questionData.text = normalized.text || '';
        questionData.options = options;
        questionData.correctAnswerIndex = getMcqCorrectAnswerIndex(normalized);
        questionData.correctAnswer =
          questionData.correctAnswerIndex >= 0
            ? options[questionData.correctAnswerIndex] || ''
            : normalized.correctAnswer || '';
      } else if (q.type === 'tf') {
        questionData.text = q.text || '';
        questionData.correctAnswer = q.correctAnswer || 'true';
      } else if (q.type === 'identification') {
        questionData.text = q.text || '';
        questionData.correctAnswer = q.correctAnswer || '';
        questionData.acceptedAnswers = (q.acceptedAnswers || []).filter(Boolean);
      } else if (q.type === 'case_study') {
        questionData.caseTitle = q.caseTitle || '';
        questionData.scenario = q.scenario || '';
        questionData.correctAnswer = q.correctAnswer || '';
      }

      batch.set(qRef, questionData);
    });
  };

  const saveQuizWithTitle = async (publish: boolean, titleOverride?: string) => {
    const saveMode: PublishMode = publish
      ? 'published'
      : quizData.scheduledPublishAt
        ? 'scheduled'
        : 'draft';

    const payload: any = buildQuizPayload(saveMode, {
      titleOverride,
    });

    if (!quizId) {
      payload.createdAt = serverTimestamp();
    }

    let currentQuizId = quizId;

    if (quizId) {
      await updateDoc(doc(db, 'classes', quizData.classId, 'quizzes', quizId), payload);
    } else {
      const newQuizDoc = await addDoc(
        collection(db, 'classes', quizData.classId, 'quizzes'),
        payload
      );
      currentQuizId = newQuizDoc.id;

      await updateDoc(doc(db, 'classes', quizData.classId), {
        quizCount: increment(1),
      });
    }

    const batch = writeBatch(db);

    if (quizId) {
      const existingQuestions = await getDocs(
        collection(db, 'classes', quizData.classId, 'quizzes', quizId, 'questions')
      );

      existingQuestions.forEach((docSnap) => batch.delete(docSnap.ref));
    }

    writeQuestionsBatch(batch, quizData.classId, currentQuizId!);

    await batch.commit();
    navigate('/quizzes');
  };

  const handleContinueWithSuggestedTitle = async () => {
    if (!suggestedDuplicateTitle) return;

    try {
      setSaving(true);
      setQuizData((prev) => ({
        ...prev,
        title: suggestedDuplicateTitle,
      }));
      setShowDuplicateTitleDialog(false);
      await saveQuizWithTitle(pendingSavePublish, suggestedDuplicateTitle);
    } catch (error) {
      console.error('Error saving quiz with suggested title:', error);
      openDialog(
        'Unable to save quiz',
        'Something went wrong while saving this quiz. Please try again.',
        'error'
      );
    } finally {
      setSaving(false);
    }
  };

  const handleSave = async (publish = false) => {
    if (!quizData.title || !quizData.classId || questions.length === 0) {
      openDialog(
        'Quiz details missing',
        'Please enter a quiz title, choose a class, and add at least one question before saving.',
        'error'
      );
      return;
    }

    if (!validateQuizLevelTopic()) return;
    if (!validateQuestions()) return;
    if (!publish && !validateScheduledPublish(quizData.scheduledPublishAt)) return;

    setSaving(true);

    try {
      const existingQuizzesSnapshot = await getDocs(
        collection(db, 'classes', quizData.classId, 'quizzes')
      );

      const existingTitles = existingQuizzesSnapshot.docs
        .filter((docSnap) => !(quizId && docSnap.id === quizId))
        .map((docSnap) => String(docSnap.data().title || ''));

      const duplicateExists = existingTitles.some(
        (existingTitle) => normalizeTitle(existingTitle) === normalizeTitle(quizData.title)
      );

      if (duplicateExists) {
        const suggestedTitle = generateNumberedTitle(quizData.title, existingTitles);
        setSuggestedDuplicateTitle(suggestedTitle);
        setPendingSavePublish(publish);
        setShowDuplicateTitleDialog(true);
        return;
      }

      await saveQuizWithTitle(publish, quizData.title);
    } catch (error) {
      console.error('Error saving quiz:', error);
      openDialog(
        'Unable to save quiz',
        'Something went wrong while saving this quiz. Please try again.',
        'error'
      );
    } finally {
      setSaving(false);
    }
  };

  const openCopyDialog = async () => {
    const defaultTitle = quizData.title ? `${quizData.title} (Copy)` : '';

    setCopyData({
      targetClassId: '',
      title: defaultTitle,
      publishMode: 'draft',
      scheduledPublishAt: '',
      copyDeadline: false,
    });
    setShowCopyDialog(true);
  };

  const handleCopyQuiz = async () => {
    if (!quizData.title || questions.length === 0) {
      openDialog(
        'Nothing to copy yet',
        'Please complete or save the quiz content before copying it to another class.',
        'error'
      );
      return;
    }

    if (!copyData.targetClassId) {
      openDialog(
        'Target class required',
        'Please select the class where you want to copy this quiz.',
        'error'
      );
      return;
    }

    if (!validateQuizLevelTopic()) return;
    if (!validateQuestions()) return;

    if (
      copyData.publishMode === 'scheduled' &&
      !validateScheduledPublish(copyData.scheduledPublishAt, 'copy schedule')
    ) {
      return;
    }

    setCopying(true);

    try {
      const targetQuizzesSnapshot = await getDocs(
        collection(db, 'classes', copyData.targetClassId, 'quizzes')
      );

      const existingTitles = targetQuizzesSnapshot.docs.map((docSnap) =>
        String(docSnap.data().title || '')
      );

      const isSameClass = copyData.targetClassId === quizData.classId;

      let finalTitle = copyData.title.trim();

      if (isSameClass) {
        if (!finalTitle || normalizeTitle(finalTitle) === normalizeTitle(quizData.title)) {
          finalTitle = generateCopyTitle(quizData.title, existingTitles);
        }
      }

      if (!finalTitle) {
        openDialog(
          'Quiz title required',
          'Please enter a title for the copied quiz.',
          'error'
        );
        return;
      }

      const duplicateExists = existingTitles.some(
        (title) => normalizeTitle(title) === normalizeTitle(finalTitle)
      );

      if (duplicateExists) {
        openDialog(
          'Duplicate quiz title',
          'A quiz with this title already exists in the selected class. Please change the title.',
          'error'
        );
        return;
      }

      const payload = buildQuizPayload(copyData.publishMode, {
        titleOverride: finalTitle,
        targetClassId: copyData.targetClassId,
        copyDeadline: copyData.copyDeadline,
        scheduledPublishAt: copyData.scheduledPublishAt,
      });

      payload.createdAt = serverTimestamp();

      const newQuizDoc = await addDoc(
        collection(db, 'classes', copyData.targetClassId, 'quizzes'),
        payload
      );

      await updateDoc(doc(db, 'classes', copyData.targetClassId), {
        quizCount: increment(1),
      });

      const batch = writeBatch(db);
      writeQuestionsBatch(batch, copyData.targetClassId, newQuizDoc.id);
      await batch.commit();

      setCopyData({
        targetClassId: '',
        title: '',
        publishMode: 'draft',
        scheduledPublishAt: '',
        copyDeadline: false,
      });

      setShowCopyDialog(false);
      openDialog(
        'Quiz copied',
        `The quiz was copied successfully as "${finalTitle}".`,
        'success'
      );
    } catch (error) {
      console.error('Error copying quiz:', error);
      openDialog(
        'Unable to copy quiz',
        'Something went wrong while copying this quiz. Please try again.',
        'error'
      );
    } finally {
      setCopying(false);
    }
  };

  const classOptions = useMemo(
    () => [
      { value: '', label: 'Select a class' },
      ...classes.map((c: any) => ({
        value: c.id,
        label: c.name,
      })),
    ],
    [classes]
  );

  const copyTargetOptions = useMemo(
    () => classOptions,
    [classOptions]
  );

  const renderAddQuestionButtons = (insertAfterIndex?: number, compact = false) => {
    const baseButtonClass = cn(
      'flex items-center gap-2 rounded-xl font-semibold transition-all',
      compact ? 'px-3 py-2 text-xs' : 'px-4 py-2.5 text-sm',
      isDark
        ? 'bg-white/5 text-white hover:bg-white/10'
        : 'bg-white text-gray-800 shadow-sm hover:bg-gray-50'
    );

    return (
      <div className="flex flex-wrap gap-2">
        <button
          type="button"
          onClick={() => addQuestion('mcq', insertAfterIndex)}
          className={baseButtonClass}
        >
          <Plus size={compact ? 14 : 16} />
          MCQ
        </button>

        <button
          type="button"
          onClick={() => addQuestion('tf', insertAfterIndex)}
          className={baseButtonClass}
        >
          <Plus size={compact ? 14 : 16} />
          True / False
        </button>

        <button
          type="button"
          onClick={() => addQuestion('identification', insertAfterIndex)}
          className={baseButtonClass}
        >
          <Plus size={compact ? 14 : 16} />
          Identification
        </button>

        <button
          type="button"
          onClick={() => addQuestion('case_study', insertAfterIndex)}
          className={baseButtonClass}
        >
          <Plus size={compact ? 14 : 16} />
          Case Study
        </button>
      </div>
    );
  };

  const dialogAccentClasses =
    feedbackDialog.tone === 'success'
      ? isDark
        ? 'bg-emerald-500/15 text-emerald-300'
        : 'bg-emerald-50 text-emerald-600'
      : feedbackDialog.tone === 'error'
        ? isDark
          ? 'bg-rose-500/15 text-rose-300'
          : 'bg-rose-50 text-rose-600'
        : isDark
          ? 'bg-violet-500/15 text-violet-300'
          : 'bg-indigo-50 text-indigo-600';

  const dialogButtonClasses =
    feedbackDialog.tone === 'success'
      ? isDark
        ? 'bg-emerald-600 text-white hover:bg-emerald-500'
        : 'bg-emerald-600 text-white hover:bg-emerald-700'
      : feedbackDialog.tone === 'error'
        ? isDark
          ? 'bg-rose-600 text-white hover:bg-rose-500'
          : 'bg-rose-600 text-white hover:bg-rose-700'
        : isDark
          ? 'bg-violet-600 text-white hover:bg-violet-500'
          : 'bg-indigo-600 text-white hover:bg-indigo-700';

  if (loading) {
    return (
      <div className="flex h-64 items-center justify-center">
        <Loader2
          className={cn('animate-spin', isDark ? 'text-violet-300' : 'text-indigo-600')}
          size={32}
        />
      </div>
    );
  }

  return (
    <>
      <div className="mx-auto w-full max-w-7xl px-4 pb-20">
        <header className="mb-8 flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
          <div className="space-y-2">
            <Link
              to="/quizzes"
              className={cn(
                'inline-flex items-center gap-2 text-sm font-semibold transition-colors',
                isDark ? 'text-slate-400 hover:text-violet-300' : 'text-gray-500 hover:text-indigo-600'
              )}
            >
              <ArrowLeft size={16} />
              Back to Quizzes
            </Link>

            <h1
              className={cn(
                'text-3xl font-bold tracking-tight',
                isDark ? 'text-white' : 'text-gray-900'
              )}
            >
              {quizId ? 'Edit Quiz' : 'Create New Quiz'}
            </h1>
          </div>

          <div className="flex flex-wrap items-center gap-3">
            <button
              onClick={() => handleSave(false)}
              disabled={saving}
              className={cn(
                'flex items-center justify-center gap-2 rounded-xl border px-6 py-3 text-sm font-bold transition-all',
                isDark
                  ? 'border-white/10 bg-white/5 text-white hover:bg-white/10 disabled:opacity-50'
                  : 'border-gray-200 bg-white text-gray-800 hover:bg-gray-50 disabled:opacity-50'
              )}
            >
              {saving ? <Loader2 size={18} className="animate-spin" /> : <Save size={18} />}
              Save Draft
            </button>

            <button
              onClick={() => handleSave(true)}
              disabled={saving}
              className={cn(
                'flex items-center justify-center gap-2 rounded-xl px-6 py-3 text-sm font-bold transition-all',
                isDark
                  ? 'bg-violet-600 text-white shadow-lg shadow-violet-950/30 hover:bg-violet-500 disabled:opacity-50'
                  : 'bg-indigo-600 text-white shadow-lg shadow-indigo-200 hover:bg-indigo-700 disabled:opacity-50'
              )}
            >
              {saving ? <Loader2 size={18} className="animate-spin" /> : <CheckCircle2 size={18} />}
              Save & Publish
            </button>
          </div>
        </header>

        <div className="grid grid-cols-1 gap-8 xl:grid-cols-[360px_minmax(0,1fr)]">
          <div className="space-y-6 xl:sticky xl:top-6 xl:self-start">
            <motion.div
              initial={{ opacity: 0, y: 14 }}
              animate={{ opacity: 1, y: 0 }}
              className={cn(
                'rounded-3xl border p-5',
                isDark
                  ? 'border-white/10 bg-white/5 shadow-xl shadow-black/20'
                  : 'border-gray-100 bg-white shadow-sm'
              )}
            >
              <div className="mb-4">
                <h2 className={cn('text-xl font-bold', isDark ? 'text-white' : 'text-gray-900')}>
                  Quiz Settings
                </h2>
                <p className={cn('text-sm', isDark ? 'text-slate-400' : 'text-gray-500')}>
                  Basic quiz information and schedule settings.
                </p>
              </div>

              <div className="grid grid-cols-1 gap-5">
                <div>
                  <label className={cn('mb-2 block text-sm font-semibold', isDark ? 'text-slate-200' : 'text-gray-700')}>
                    Quiz Title
                  </label>
                  <input
                    type="text"
                    value={quizData.title}
                    onChange={(e) => setQuizData({ ...quizData, title: e.target.value })}
                    placeholder="Enter quiz title"
                    className={cn(
                      'w-full rounded-2xl px-4 py-3 text-sm outline-none transition-all',
                      isDark
                        ? 'border border-white/10 bg-slate-900/60 text-white placeholder:text-slate-500 focus:border-violet-400/50'
                        : 'border border-gray-200 bg-white text-gray-900 placeholder:text-gray-400 focus:border-indigo-500'
                    )}
                  />
                </div>

                <div>
                  <label className={cn('mb-2 block text-sm font-semibold', isDark ? 'text-slate-200' : 'text-gray-700')}>
                    Class
                  </label>
                  <CustomSelect
                    value={quizData.classId}
                    onChange={(value) => setQuizData({ ...quizData, classId: value })}
                    options={classOptions}
                    placeholder="Select a class"
                  />
                </div>

                <div>
                  <label className={cn('mb-2 block text-sm font-semibold', isDark ? 'text-slate-200' : 'text-gray-700')}>
                    Description
                  </label>
                  <textarea
                    value={quizData.description}
                    onChange={(e) => setQuizData({ ...quizData, description: e.target.value })}
                    placeholder="Enter quiz description"
                    rows={4}
                    className={cn(
                      'w-full rounded-2xl px-4 py-3 text-sm outline-none transition-all',
                      isDark
                        ? 'border border-white/10 bg-slate-900/60 text-white placeholder:text-slate-500 focus:border-violet-400/50'
                        : 'border border-gray-200 bg-white text-gray-900 placeholder:text-gray-400 focus:border-indigo-500'
                    )}
                  />
                </div>

                <div className="flex items-center gap-3">
                  <input
                    id="timed"
                    type="checkbox"
                    checked={quizData.isTimed}
                    onChange={(e) => setQuizData({ ...quizData, isTimed: e.target.checked })}
                    className="h-4 w-4 rounded border-gray-300 text-violet-600 focus:ring-violet-500"
                  />
                  <label htmlFor="timed" className={cn('text-sm font-medium', isDark ? 'text-slate-200' : 'text-gray-700')}>
                    Timed Quiz
                  </label>
                </div>

                {quizData.isTimed && (
                  <div>
                    <label className={cn('mb-2 block text-sm font-semibold', isDark ? 'text-slate-200' : 'text-gray-700')}>
                      Duration (minutes)
                    </label>
                    <input
                      type="number"
                      min={1}
                      value={quizData.duration}
                      onChange={(e) =>
                        setQuizData({
                          ...quizData,
                          duration: Math.max(1, Number(e.target.value) || 30),
                        })
                      }
                      className={cn(
                        'w-full rounded-2xl px-4 py-3 text-sm outline-none transition-all',
                        isDark
                          ? 'border border-white/10 bg-slate-900/60 text-white placeholder:text-slate-500 focus:border-violet-400/50'
                          : 'border border-gray-200 bg-white text-gray-900 placeholder:text-gray-400 focus:border-indigo-500'
                      )}
                    />
                  </div>
                )}

                <div>
                  <label className={cn('mb-2 block text-sm font-semibold', isDark ? 'text-slate-200' : 'text-gray-700')}>
                    Deadline (optional)
                  </label>
                  <input
                    type="datetime-local"
                    value={quizData.deadlineAt}
                    onChange={(e) => setQuizData({ ...quizData, deadlineAt: e.target.value })}
                    className={cn(
                      'w-full rounded-2xl px-4 py-3 text-sm outline-none transition-all',
                      isDark
                        ? 'border border-white/10 bg-slate-900/60 text-white placeholder:text-slate-500 focus:border-violet-400/50'
                        : 'border border-gray-200 bg-white text-gray-900 placeholder:text-gray-400 focus:border-indigo-500'
                    )}
                  />
                </div>
              </div>
            </motion.div>

            <motion.div
              initial={{ opacity: 0, y: 14 }}
              animate={{ opacity: 1, y: 0 }}
              className={cn(
                'rounded-3xl border p-5',
                isDark
                  ? 'border-white/10 bg-white/5 shadow-xl shadow-black/20'
                  : 'border-gray-100 bg-white shadow-sm'
              )}
            >
              <div className="mb-4 flex items-start gap-3">
                <CalendarClock className={cn('mt-0.5 h-5 w-5', isDark ? 'text-violet-300' : 'text-indigo-600')} />
                <div>
                  <h2 className={cn('text-xl font-bold', isDark ? 'text-white' : 'text-gray-900')}>
                    Schedule Draft Publish
                  </h2>
                  <p className={cn('text-sm', isDark ? 'text-slate-400' : 'text-gray-500')}>
                    Optional. Save this quiz as a draft and set when it should become available.
                  </p>
                </div>
              </div>

              <div className="grid grid-cols-1 gap-4">
                <div>
                  <label className={cn('mb-2 block text-sm font-semibold', isDark ? 'text-slate-200' : 'text-gray-700')}>
                    Scheduled Publish At
                  </label>
                  <input
                    type="datetime-local"
                    value={quizData.scheduledPublishAt}
                    onChange={(e) => setQuizData({ ...quizData, scheduledPublishAt: e.target.value })}
                    className={cn(
                      'w-full rounded-2xl px-4 py-3 text-sm outline-none transition-all',
                      isDark
                        ? 'border border-white/10 bg-slate-900/60 text-white placeholder:text-slate-500 focus:border-violet-400/50'
                        : 'border border-gray-200 bg-white text-gray-900 placeholder:text-gray-400 focus:border-indigo-500'
                    )}
                  />
                </div>

                <div
                  className={cn(
                    'rounded-2xl border px-4 py-3 text-sm leading-6',
                    isDark
                      ? 'border-white/10 bg-slate-900/40 text-slate-400'
                      : 'border-gray-200 bg-gray-50 text-gray-500'
                  )}
                >
                  Leave this blank to keep the quiz as a normal draft. Add a date and time only if
                  you want to schedule its release.
                </div>
              </div>
            </motion.div>

            <motion.div
              initial={{ opacity: 0, y: 14 }}
              animate={{ opacity: 1, y: 0 }}
              className={cn(
                'rounded-3xl border p-5',
                isDark
                  ? 'border-white/10 bg-white/5 shadow-xl shadow-black/20'
                  : 'border-gray-100 bg-white shadow-sm'
              )}
            >
              <div className="mb-4">
                <h2 className={cn('text-xl font-bold', isDark ? 'text-white' : 'text-gray-900')}>
                  Default Quiz Topic
                </h2>
                <p className={cn('text-sm', isDark ? 'text-slate-400' : 'text-gray-500')}>
                  Set one topic for the whole quiz. Questions can optionally override this.
                </p>
              </div>

              <div className="grid grid-cols-1 gap-4">
                <div>
                  <label className={cn('mb-2 block text-sm font-semibold', isDark ? 'text-slate-200' : 'text-gray-700')}>
                    Default Topic
                  </label>
                  <CustomSelect
                    value={quizData.defaultTopicTag}
                    onChange={(value) =>
                      setQuizData({
                        ...quizData,
                        defaultTopicTag: value as TopicTag,
                        defaultCustomTopic: value === 'Other' ? quizData.defaultCustomTopic : '',
                      })
                    }
                    options={TOPIC_OPTIONS}
                    placeholder="Select default topic"
                  />
                </div>

                {quizData.defaultTopicTag === 'Other' ? (
                  <div>
                    <label className={cn('mb-2 block text-sm font-semibold', isDark ? 'text-slate-200' : 'text-gray-700')}>
                      Default Custom Topic
                    </label>
                    <input
                      type="text"
                      value={quizData.defaultCustomTopic}
                      onChange={(e) => setQuizData({ ...quizData, defaultCustomTopic: e.target.value })}
                      placeholder="Enter default custom topic"
                      className={cn(
                        'w-full rounded-2xl px-4 py-3 text-sm outline-none transition-all',
                        isDark
                          ? 'border border-white/10 bg-slate-900/60 text-white placeholder:text-slate-500 focus:border-violet-400/50'
                          : 'border border-gray-200 bg-white text-gray-900 placeholder:text-gray-400 focus:border-indigo-500'
                      )}
                    />
                  </div>
                ) : (
                  <div
                    className={cn(
                      'rounded-2xl border px-4 py-3 text-sm',
                      isDark ? 'border-white/10 bg-slate-900/40 text-slate-400' : 'border-gray-200 bg-gray-50 text-gray-500'
                    )}
                  >
                    This topic will be used for all questions unless a question override is set.
                  </div>
                )}
              </div>
            </motion.div>

            {questions.length > 0 && (
              <motion.div
                initial={{ opacity: 0, y: 14 }}
                animate={{ opacity: 1, y: 0 }}
                className={cn(
                  'rounded-3xl border p-5',
                  isDark
                    ? 'border-white/10 bg-white/5 shadow-xl shadow-black/20'
                    : 'border-gray-100 bg-white shadow-sm'
                )}
              >
                <div className="mb-4 flex items-start gap-3">
                  <Copy className={cn('mt-0.5 h-5 w-5', isDark ? 'text-violet-300' : 'text-indigo-600')} />
                  <div>
                    <h2 className={cn('text-xl font-bold', isDark ? 'text-white' : 'text-gray-900')}>
                      Copy Quiz
                    </h2>
                    <p className={cn('text-sm', isDark ? 'text-slate-400' : 'text-gray-500')}>
                      Reuse this quiz for another class without rebuilding the questions.
                    </p>
                  </div>
                </div>

                <button
                  type="button"
                  onClick={openCopyDialog}
                  className={cn(
                    'flex w-full items-center justify-center gap-2 rounded-2xl px-4 py-3 text-sm font-semibold transition-all',
                    isDark
                      ? 'bg-white/5 text-white hover:bg-white/10'
                      : 'bg-gray-100 text-gray-800 hover:bg-gray-200'
                  )}
                >
                  <Copy size={16} />
                  Copy Quiz to Another Class
                </button>
              </motion.div>
            )}
          </div>

          <div className="space-y-6">
            <div>
              <h2 className={cn('text-xl font-bold', isDark ? 'text-white' : 'text-gray-900')}>
                Questions
              </h2>
              <p className={cn('text-sm', isDark ? 'text-slate-400' : 'text-gray-500')}>
                Build your quiz on the right. Add the next question directly under the current one.
              </p>
            </div>

            {questions.length === 0 ? (
              <div
                className={cn(
                  'rounded-3xl border border-dashed p-8 text-center',
                  isDark ? 'border-white/10 bg-white/5 text-slate-400' : 'border-gray-200 bg-white text-gray-500'
                )}
              >
                <HelpCircle className="mx-auto mb-3" size={28} />
                <p className="mb-4">No questions yet. Add one below.</p>
                <div className="flex justify-center">{renderAddQuestionButtons(undefined, true)}</div>
              </div>
            ) : (
              <div className="space-y-5">
                {questions.map((question, index) => {
                  const questionKey = question.clientId || question.id || `${question.type}-${index}`;

                  return (
                    <motion.div
                      key={questionKey}
                      ref={(el) => {
                        questionRefs.current[questionKey] = el;
                      }}
                      initial={{ opacity: 0, y: 12 }}
                      animate={{ opacity: 1, y: 0 }}
                      className={cn(
                        'rounded-3xl border p-5',
                        isDark
                          ? 'border-white/10 bg-white/5 shadow-xl shadow-black/20'
                          : 'border-gray-100 bg-white shadow-sm'
                      )}
                    >
                      <div className="mb-5 flex items-start justify-between gap-4">
                        <div>
                          <div className={cn('text-sm font-semibold', isDark ? 'text-violet-300' : 'text-indigo-600')}>
                            Question {index + 1}
                          </div>
                          <div className={cn('text-lg font-bold', isDark ? 'text-white' : 'text-gray-900')}>
                            {question.type === 'mcq' && 'Multiple Choice'}
                            {question.type === 'tf' && 'True / False'}
                            {question.type === 'identification' && 'Identification'}
                            {question.type === 'case_study' && 'Case Study'}
                          </div>
                        </div>

                        <button
                          onClick={() => deleteQuestion(index)}
                          className={cn(
                            'rounded-xl p-2 transition-all',
                            isDark ? 'text-rose-300 hover:bg-rose-500/10' : 'text-rose-600 hover:bg-rose-50'
                          )}
                          title="Delete question"
                        >
                          <Trash2 size={18} />
                        </button>
                      </div>

                      <div className="mb-6 grid grid-cols-1 gap-4">
                        <div>
                          <label className={cn('mb-2 block text-sm font-semibold', isDark ? 'text-slate-200' : 'text-gray-700')}>
                            Override Topic (optional)
                          </label>
                          <CustomSelect
                            value={question.topicTag || ''}
                            onChange={(value) =>
                              updateQuestion(index, {
                                topicTag: value as TopicTag,
                                customTopic: value === 'Other' ? question.customTopic || '' : '',
                              })
                            }
                            options={TOPIC_OPTIONS}
                            placeholder="Use quiz default topic"
                          />
                        </div>

                        {question.topicTag === 'Other' ? (
                          <div>
                            <label className={cn('mb-2 block text-sm font-semibold', isDark ? 'text-slate-200' : 'text-gray-700')}>
                              Override Custom Topic
                            </label>
                            <input
                              type="text"
                              value={question.customTopic || ''}
                              onChange={(e) => updateQuestion(index, { customTopic: e.target.value })}
                              placeholder="Enter custom topic"
                              className={cn(
                                'w-full rounded-2xl px-4 py-3 text-sm outline-none transition-all',
                                isDark
                                  ? 'border border-white/10 bg-slate-900/60 text-white placeholder:text-slate-500 focus:border-violet-400/50'
                                  : 'border border-gray-200 bg-white text-gray-900 placeholder:text-gray-400 focus:border-indigo-500'
                              )}
                            />
                          </div>
                        ) : (
                          <div
                            className={cn(
                              'rounded-2xl border px-4 py-3 text-sm',
                              isDark ? 'border-white/10 bg-slate-900/40 text-slate-400' : 'border-gray-200 bg-gray-50 text-gray-500'
                            )}
                          >
                            Leave blank to use the quiz default topic.
                          </div>
                        )}
                      </div>

                      {question.type === 'mcq' && (
                        <div className="space-y-4">
                          <div>
                            <label className={cn('mb-2 block text-sm font-semibold', isDark ? 'text-slate-200' : 'text-gray-700')}>
                              Question Text
                            </label>
                            <textarea
                              rows={3}
                              value={question.text || ''}
                              onChange={(e) => updateQuestion(index, { text: e.target.value })}
                              placeholder="Enter the question"
                              className={cn(
                                'w-full rounded-2xl px-4 py-3 text-sm outline-none transition-all',
                                isDark
                                  ? 'border border-white/10 bg-slate-900/60 text-white placeholder:text-slate-500 focus:border-violet-400/50'
                                  : 'border border-gray-200 bg-white text-gray-900 placeholder:text-gray-400 focus:border-indigo-500'
                              )}
                            />
                          </div>

                          <div>
                            <label className={cn('mb-3 block text-sm font-semibold', isDark ? 'text-slate-200' : 'text-gray-700')}>
                              Choices
                            </label>

                            <div className="space-y-3">
                              {(question.options || ['', '', '', '']).map((option, optIndex) => {
                                const optionLetter = String.fromCharCode(65 + optIndex);
                                const selectedIndex = getMcqCorrectAnswerIndex(question);
                                const isSelected = selectedIndex === optIndex;

                                return (
                                  <div
                                    key={optIndex}
                                    className={cn(
                                      'flex items-center gap-3 rounded-2xl border px-3 py-3 transition-all',
                                      isDark
                                        ? 'border-white/10 bg-slate-900/40'
                                        : 'border-gray-200 bg-gray-50'
                                    )}
                                  >
                                    <button
                                      type="button"
                                      onClick={() => {
                                        if (!option.trim()) return;
                                        updateQuestion(index, {
                                          correctAnswer: option,
                                          correctAnswerIndex: optIndex,
                                        });
                                      }}
                                      className={cn(
                                        'flex h-5 w-5 shrink-0 items-center justify-center rounded-full border transition-all',
                                        isSelected
                                          ? isDark
                                            ? 'border-violet-400 bg-violet-500'
                                            : 'border-indigo-600 bg-indigo-600'
                                          : isDark
                                            ? 'border-slate-500 bg-transparent hover:border-violet-400'
                                            : 'border-gray-400 bg-white hover:border-indigo-500'
                                      )}
                                      title={`Mark Option ${optionLetter} as correct`}
                                      aria-label={`Mark Option ${optionLetter} as correct`}
                                    >
                                      <span
                                        className={cn(
                                          'h-2.5 w-2.5 rounded-full',
                                          isSelected ? 'bg-white' : 'bg-transparent'
                                        )}
                                      />
                                    </button>

                                    <span
                                      className={cn(
                                        'w-6 shrink-0 text-sm font-bold',
                                        isDark ? 'text-slate-300' : 'text-gray-600'
                                      )}
                                    >
                                      {optionLetter}.
                                    </span>

                                    <input
                                      type="text"
                                      value={option}
                                      onChange={(e) => {
                                        const nextOptions = [...(question.options || ['', '', '', ''])];
                                        const previousOption = nextOptions[optIndex];
                                        const newValue = e.target.value;

                                        nextOptions[optIndex] = newValue;

                                        const selectedIndex = getMcqCorrectAnswerIndex(question);
                                        let nextCorrectAnswer = question.correctAnswer || '';
                                        let nextCorrectAnswerIndex = selectedIndex;

                                        if (selectedIndex === optIndex) {
                                          nextCorrectAnswer = newValue;
                                          nextCorrectAnswerIndex = optIndex;
                                        } else if (nextCorrectAnswer === previousOption) {
                                          nextCorrectAnswer = newValue;
                                          nextCorrectAnswerIndex = optIndex;
                                        }

                                        if (
                                          nextCorrectAnswerIndex < 0 ||
                                          nextCorrectAnswerIndex >= nextOptions.length ||
                                          !nextOptions[nextCorrectAnswerIndex]?.trim()
                                        ) {
                                          nextCorrectAnswer = '';
                                          nextCorrectAnswerIndex = -1;
                                        }

                                        updateQuestion(index, {
                                          options: nextOptions,
                                          correctAnswer: nextCorrectAnswer,
                                          correctAnswerIndex: nextCorrectAnswerIndex,
                                        });
                                      }}
                                      placeholder={`Option ${optIndex + 1}`}
                                      className={cn(
                                        'w-full rounded-xl px-3 py-2 text-sm outline-none transition-all',
                                        isDark
                                          ? 'border border-white/10 bg-slate-900/60 text-white placeholder:text-slate-500 focus:border-violet-400/50'
                                          : 'border border-gray-200 bg-white text-gray-900 placeholder:text-gray-400 focus:border-indigo-500'
                                      )}
                                    />
                                  </div>
                                );
                              })}
                            </div>
                          </div>

                          <div
                            className={cn(
                              'rounded-2xl border px-4 py-3 text-sm',
                              isDark
                                ? 'border-white/10 bg-slate-900/40 text-slate-400'
                                : 'border-gray-200 bg-gray-50 text-gray-500'
                            )}
                          >
                            Click the selector circle beside a choice to mark it as the correct answer.
                          </div>
                        </div>
                      )}

                      {question.type === 'tf' && (
                        <div className="space-y-4">
                          <div>
                            <label className={cn('mb-2 block text-sm font-semibold', isDark ? 'text-slate-200' : 'text-gray-700')}>
                              Statement
                            </label>
                            <textarea
                              rows={3}
                              value={question.text || ''}
                              onChange={(e) => updateQuestion(index, { text: e.target.value })}
                              placeholder="Enter the True / False statement"
                              className={cn(
                                'w-full rounded-2xl px-4 py-3 text-sm outline-none transition-all',
                                isDark
                                  ? 'border border-white/10 bg-slate-900/60 text-white placeholder:text-slate-500 focus:border-violet-400/50'
                                  : 'border border-gray-200 bg-white text-gray-900 placeholder:text-gray-400 focus:border-indigo-500'
                              )}
                            />
                          </div>

                          <div>
                            <label className={cn('mb-2 block text-sm font-semibold', isDark ? 'text-slate-200' : 'text-gray-700')}>
                              Correct Answer
                            </label>
                            <CustomSelect
                              value={question.correctAnswer || 'true'}
                              onChange={(value) => updateQuestion(index, { correctAnswer: value })}
                              options={[
                                { value: 'true', label: 'True' },
                                { value: 'false', label: 'False' },
                              ]}
                              placeholder="Select answer"
                            />
                          </div>
                        </div>
                      )}

                      {question.type === 'identification' && (
                        <div className="space-y-4">
                          <div>
                            <label className={cn('mb-2 block text-sm font-semibold', isDark ? 'text-slate-200' : 'text-gray-700')}>
                              Question Text
                            </label>
                            <textarea
                              rows={3}
                              value={question.text || ''}
                              onChange={(e) => updateQuestion(index, { text: e.target.value })}
                              placeholder="Enter the identification question"
                              className={cn(
                                'w-full rounded-2xl px-4 py-3 text-sm outline-none transition-all',
                                isDark
                                  ? 'border border-white/10 bg-slate-900/60 text-white placeholder:text-slate-500 focus:border-violet-400/50'
                                  : 'border border-gray-200 bg-white text-gray-900 placeholder:text-gray-400 focus:border-indigo-500'
                              )}
                            />
                          </div>

                          <div>
                            <label className={cn('mb-2 block text-sm font-semibold', isDark ? 'text-slate-200' : 'text-gray-700')}>
                              Correct Answer
                            </label>
                            <input
                              type="text"
                              value={question.correctAnswer || ''}
                              onChange={(e) => updateQuestion(index, { correctAnswer: e.target.value })}
                              placeholder="Enter the correct answer"
                              className={cn(
                                'w-full rounded-2xl px-4 py-3 text-sm outline-none transition-all',
                                isDark
                                  ? 'border border-white/10 bg-slate-900/60 text-white placeholder:text-slate-500 focus:border-violet-400/50'
                                  : 'border border-gray-200 bg-white text-gray-900 placeholder:text-gray-400 focus:border-indigo-500'
                              )}
                            />
                          </div>
                        </div>
                      )}

                      {question.type === 'case_study' && (
                        <div className="space-y-4">
                          <div>
                            <label className={cn('mb-2 block text-sm font-semibold', isDark ? 'text-slate-200' : 'text-gray-700')}>
                              Case Title
                            </label>
                            <input
                              type="text"
                              value={question.caseTitle || ''}
                              onChange={(e) => updateQuestion(index, { caseTitle: e.target.value })}
                              placeholder="Enter case title"
                              className={cn(
                                'w-full rounded-2xl px-4 py-3 text-sm outline-none transition-all',
                                isDark
                                  ? 'border border-white/10 bg-slate-900/60 text-white placeholder:text-slate-500 focus:border-violet-400/50'
                                  : 'border border-gray-200 bg-white text-gray-900 placeholder:text-gray-400 focus:border-indigo-500'
                              )}
                            />
                          </div>

                          <div>
                            <label className={cn('mb-2 block text-sm font-semibold', isDark ? 'text-slate-200' : 'text-gray-700')}>
                              Scenario
                            </label>
                            <textarea
                              rows={5}
                              value={question.scenario || ''}
                              onChange={(e) => updateQuestion(index, { scenario: e.target.value })}
                              placeholder="Enter case scenario"
                              className={cn(
                                'w-full rounded-2xl px-4 py-3 text-sm outline-none transition-all',
                                isDark
                                  ? 'border border-white/10 bg-slate-900/60 text-white placeholder:text-slate-500 focus:border-violet-400/50'
                                  : 'border border-gray-200 bg-white text-gray-900 placeholder:text-gray-400 focus:border-indigo-500'
                              )}
                            />
                          </div>

                          <div className="grid grid-cols-1 gap-4 md:grid-cols-2">
                            <div>
                              <label className={cn('mb-2 block text-sm font-semibold', isDark ? 'text-slate-200' : 'text-gray-700')}>
                                Suggested Answer / Rubric Note
                              </label>
                              <textarea
                                rows={3}
                                value={question.correctAnswer || ''}
                                onChange={(e) => updateQuestion(index, { correctAnswer: e.target.value })}
                                placeholder="Optional answer guide for grading"
                                className={cn(
                                  'w-full rounded-2xl px-4 py-3 text-sm outline-none transition-all',
                                  isDark
                                    ? 'border border-white/10 bg-slate-900/60 text-white placeholder:text-slate-500 focus:border-violet-400/50'
                                    : 'border border-gray-200 bg-white text-gray-900 placeholder:text-gray-400 focus:border-indigo-500'
                                )}
                              />
                            </div>

                            <div>
                              <label className={cn('mb-2 block text-sm font-semibold', isDark ? 'text-slate-200' : 'text-gray-700')}>
                                Points
                              </label>
                              <input
                                type="number"
                                min={1}
                                value={question.points ?? 5}
                                onChange={(e) =>
                                  updateQuestion(index, {
                                    points: Math.max(1, Number(e.target.value) || 1),
                                  })
                                }
                                className={cn(
                                  'w-full rounded-2xl px-4 py-3 text-sm outline-none transition-all',
                                  isDark
                                    ? 'border border-white/10 bg-slate-900/60 text-white placeholder:text-slate-500 focus:border-violet-400/50'
                                    : 'border border-gray-200 bg-white text-gray-900 placeholder:text-gray-400 focus:border-indigo-500'
                                )}
                              />
                            </div>
                          </div>

                          <div
                            className={cn(
                              'rounded-2xl border px-4 py-3 text-sm',
                              isDark ? 'border-amber-500/20 bg-amber-500/10 text-amber-200' : 'border-amber-200 bg-amber-50 text-amber-700'
                            )}
                          >
                            Case study questions are manually graded.
                          </div>
                        </div>
                      )}

                      <div
                        className={cn(
                          'mt-6 rounded-2xl border px-4 py-4',
                          isDark ? 'border-white/10 bg-slate-900/40' : 'border-gray-200 bg-gray-50'
                        )}
                      >
                        <div className="mb-3">
                          <div className={cn('text-sm font-semibold', isDark ? 'text-white' : 'text-gray-900')}>
                            Add next question
                          </div>
                          <p className={cn('text-xs', isDark ? 'text-slate-400' : 'text-gray-500')}>
                            Continue building without scrolling back to the top.
                          </p>
                        </div>
                        {renderAddQuestionButtons(index, true)}
                      </div>
                    </motion.div>
                  );
                })}
              </div>
            )}
          </div>
        </div>
      </div>

      {showCopyDialog && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/60 px-4 backdrop-blur-sm">
          <div
            className={cn(
              'w-full max-w-2xl rounded-3xl border p-6 shadow-2xl',
              isDark
                ? 'border-white/10 bg-slate-950 text-white'
                : 'border-gray-200 bg-white text-gray-900'
            )}
          >
            <div className="mb-5 flex items-start justify-between gap-4">
              <div>
                <h3 className="text-2xl font-bold">Copy Quiz to Another Class</h3>
                <p className={cn('mt-1 text-sm', isDark ? 'text-slate-400' : 'text-gray-500')}>
                  Duplicate this quiz for another class without rebuilding the questions manually.
                </p>
              </div>

              <button
                type="button"
                onClick={() => setShowCopyDialog(false)}
                className={cn(
                  'rounded-xl p-2 transition-all',
                  isDark ? 'text-slate-300 hover:bg-white/10' : 'text-gray-500 hover:bg-gray-100'
                )}
              >
                <X size={18} />
              </button>
            </div>

            <div className="grid grid-cols-1 gap-5">
              <div>
                <label className={cn('mb-2 block text-sm font-semibold', isDark ? 'text-slate-200' : 'text-gray-700')}>
                  Target Class
                </label>
                <CustomSelect
                  value={copyData.targetClassId}
                  onChange={(value) => setCopyData({ ...copyData, targetClassId: value })}
                  options={copyTargetOptions}
                  placeholder="Select target class"
                />
              </div>

              <div>
                <label className={cn('mb-2 block text-sm font-semibold', isDark ? 'text-slate-200' : 'text-gray-700')}>
                  New Quiz Title
                </label>
                <input
                  type="text"
                  value={copyData.title}
                  onChange={(e) => setCopyData({ ...copyData, title: e.target.value })}
                  placeholder="Enter copied quiz title"
                  className={cn(
                    'w-full rounded-2xl px-4 py-3 text-sm outline-none transition-all',
                    isDark
                      ? 'border border-white/10 bg-slate-900/60 text-white placeholder:text-slate-500 focus:border-violet-400/50'
                      : 'border border-gray-200 bg-white text-gray-900 placeholder:text-gray-400 focus:border-indigo-500'
                  )}
                />
                <p className={cn('mt-2 text-xs', isDark ? 'text-slate-500' : 'text-gray-500')}>
                  If copied into the same class, the system will auto-rename it like (Copy), (Copy 2), and so on if needed.
                </p>
              </div>

              <div>
                <label className={cn('mb-2 block text-sm font-semibold', isDark ? 'text-slate-200' : 'text-gray-700')}>
                  Publish Option
                </label>
                <div className="grid grid-cols-1 gap-3 md:grid-cols-3">
                  {[
                    { value: 'draft', label: 'Save as Draft' },
                    { value: 'published', label: 'Publish Now' },
                    { value: 'scheduled', label: 'Schedule Publish' },
                  ].map((option) => {
                    const active = copyData.publishMode === option.value;

                    return (
                      <button
                        key={option.value}
                        type="button"
                        onClick={() =>
                          setCopyData({
                            ...copyData,
                            publishMode: option.value as PublishMode,
                            scheduledPublishAt:
                              option.value === 'scheduled' ? copyData.scheduledPublishAt : '',
                          })
                        }
                        className={cn(
                          'rounded-2xl border px-4 py-3 text-sm font-semibold transition-all',
                          active
                            ? isDark
                              ? 'border-violet-400/50 bg-violet-500/15 text-white'
                              : 'border-indigo-500 bg-indigo-50 text-indigo-700'
                            : isDark
                              ? 'border-white/10 bg-slate-900/40 text-slate-300 hover:bg-white/5'
                              : 'border-gray-200 bg-white text-gray-700 hover:bg-gray-50'
                        )}
                      >
                        {option.label}
                      </button>
                    );
                  })}
                </div>
              </div>

              {copyData.publishMode === 'scheduled' && (
                <div>
                  <label className={cn('mb-2 block text-sm font-semibold', isDark ? 'text-slate-200' : 'text-gray-700')}>
                    Scheduled Publish At
                  </label>
                  <input
                    type="datetime-local"
                    value={copyData.scheduledPublishAt}
                    onChange={(e) =>
                      setCopyData({ ...copyData, scheduledPublishAt: e.target.value })
                    }
                    className={cn(
                      'w-full rounded-2xl px-4 py-3 text-sm outline-none transition-all',
                      isDark
                        ? 'border border-white/10 bg-slate-900/60 text-white placeholder:text-slate-500 focus:border-violet-400/50'
                        : 'border border-gray-200 bg-white text-gray-900 placeholder:text-gray-400 focus:border-indigo-500'
                    )}
                  />
                </div>
              )}

              <label className="flex items-center gap-3">
                <input
                  type="checkbox"
                  checked={copyData.copyDeadline}
                  onChange={(e) => setCopyData({ ...copyData, copyDeadline: e.target.checked })}
                  className="h-4 w-4 rounded border-gray-300 text-violet-600 focus:ring-violet-500"
                />
                <span className={cn('text-sm', isDark ? 'text-slate-300' : 'text-gray-700')}>
                  Also copy the original deadline
                </span>
              </label>

              <div
                className={cn(
                  'rounded-2xl border px-4 py-3 text-sm leading-6',
                  isDark
                    ? 'border-white/10 bg-slate-900/40 text-slate-400'
                    : 'border-gray-200 bg-gray-50 text-gray-500'
                )}
              >
                This will copy the quiz details and all questions to the selected class. Student
                submissions, scores, and grades will not be copied.
              </div>
            </div>

            <div className="mt-6 flex flex-wrap justify-end gap-3">
              <button
                type="button"
                onClick={() => setShowCopyDialog(false)}
                className={cn(
                  'rounded-2xl border px-4 py-3 text-sm font-semibold transition-all',
                  isDark
                    ? 'border-white/10 bg-white/5 text-white hover:bg-white/10'
                    : 'border-gray-200 bg-white text-gray-700 hover:bg-gray-50'
                )}
              >
                Cancel
              </button>

              <button
                type="button"
                onClick={handleCopyQuiz}
                disabled={copying}
                className={cn(
                  'flex items-center gap-2 rounded-2xl px-5 py-3 text-sm font-semibold transition-all',
                  isDark
                    ? 'bg-violet-600 text-white hover:bg-violet-500 disabled:opacity-50'
                    : 'bg-indigo-600 text-white hover:bg-indigo-700 disabled:opacity-50'
                )}
              >
                {copying ? <Loader2 size={16} className="animate-spin" /> : <Copy size={16} />}
                Copy Quiz
              </button>
            </div>
          </div>
        </div>
      )}

      {showDuplicateTitleDialog && (
        <div className="fixed inset-0 z-[70] flex items-center justify-center bg-black/60 px-4 backdrop-blur-sm">
          <div
            className={cn(
              'w-full max-w-md rounded-3xl border p-6 shadow-2xl',
              isDark
                ? 'border-white/10 bg-slate-950 text-white'
                : 'border-gray-200 bg-white text-gray-900'
            )}
          >
            <div className="mb-4 flex items-start gap-3">
              <div
                className={cn(
                  'flex h-11 w-11 items-center justify-center rounded-2xl',
                  isDark ? 'bg-amber-500/15 text-amber-300' : 'bg-amber-50 text-amber-600'
                )}
              >
                <AlertCircle size={22} />
              </div>

              <div>
                <h3 className="text-xl font-bold">Duplicate quiz title</h3>
                <p className={cn('mt-1 text-sm leading-6', isDark ? 'text-slate-400' : 'text-gray-500')}>
                  A quiz with this title already exists in the same class.
                </p>
              </div>
            </div>

            <div
              className={cn(
                'rounded-2xl border px-4 py-3 text-sm leading-6',
                isDark
                  ? 'border-white/10 bg-slate-900/40 text-slate-300'
                  : 'border-gray-200 bg-gray-50 text-gray-700'
              )}
            >
              You cannot use the same title in one class.
              <br />
              Suggested title:
              <span className={cn('ml-1 font-semibold', isDark ? 'text-violet-300' : 'text-indigo-600')}>
                {suggestedDuplicateTitle}
              </span>
            </div>

            <div className="mt-6 flex justify-end gap-3">
              <button
                type="button"
                onClick={() => setShowDuplicateTitleDialog(false)}
                className={cn(
                  'rounded-2xl border px-4 py-3 text-sm font-semibold transition-all',
                  isDark
                    ? 'border-white/10 bg-white/5 text-white hover:bg-white/10'
                    : 'border-gray-200 bg-white text-gray-700 hover:bg-gray-50'
                )}
              >
                Rename manually
              </button>

              <button
                type="button"
                onClick={handleContinueWithSuggestedTitle}
                className={cn(
                  'rounded-2xl px-4 py-3 text-sm font-semibold transition-all',
                  isDark
                    ? 'bg-violet-600 text-white hover:bg-violet-500'
                    : 'bg-indigo-600 text-white hover:bg-indigo-700'
                )}
              >
                Continue with {suggestedDuplicateTitle}
              </button>
            </div>
          </div>
        </div>
      )}

      {showFeedbackDialog && (
        <div className="fixed inset-0 z-[60] flex items-center justify-center bg-black/60 px-4 backdrop-blur-sm">
          <div
            className={cn(
              'w-full max-w-md rounded-3xl border p-6 shadow-2xl',
              isDark
                ? 'border-white/10 bg-slate-950 text-white'
                : 'border-gray-200 bg-white text-gray-900'
            )}
          >
            <div className="mb-4 flex items-start gap-3">
              <div className={cn('flex h-11 w-11 items-center justify-center rounded-2xl', dialogAccentClasses)}>
                {feedbackDialog.tone === 'success' ? (
                  <CheckCircle2 size={22} />
                ) : (
                  <AlertCircle size={22} />
                )}
              </div>

              <div>
                <h3 className="text-xl font-bold">{feedbackDialog.title}</h3>
                <p className={cn('mt-1 text-sm leading-6', isDark ? 'text-slate-400' : 'text-gray-500')}>
                  {feedbackDialog.message}
                </p>
              </div>
            </div>

            <div
              className={cn(
                'rounded-2xl border px-4 py-3 text-sm leading-6',
                isDark
                  ? 'border-white/10 bg-slate-900/40 text-slate-400'
                  : 'border-gray-200 bg-gray-50 text-gray-500'
              )}
            >
              {feedbackDialog.tone === 'success'
                ? 'You can now review the copied quiz or continue editing this page.'
                : 'Please review the details above and try again.'}
            </div>

            <div className="mt-6 flex justify-end">
              <button
                type="button"
                onClick={() => setShowFeedbackDialog(false)}
                className={cn(
                  'rounded-2xl px-5 py-3 text-sm font-semibold transition-all',
                  dialogButtonClasses
                )}
              >
                Okay
              </button>
            </div>
          </div>
        </div>
      )}
    </>
  );
}