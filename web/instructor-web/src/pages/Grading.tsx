import { useEffect, useMemo, useState } from 'react';
import { useParams, useNavigate, Link } from 'react-router-dom';
import { doc, getDoc, updateDoc, serverTimestamp } from 'firebase/firestore';
import { db } from '../firebase';
import {
  ArrowLeft,
  CheckCircle2,
  AlertCircle,
  Loader2,
  User,
  BookOpen,
  Clock,
  Award,
} from 'lucide-react';
import { cn } from '../lib/utils';
import { format } from 'date-fns';

type ThemeMode = 'light' | 'dark';

type CaseStudyAnswerItem = {
  answer?: string;
  questionText?: string;
  caseTitle?: string;
  scenario?: string;
  points?: number;
};

export default function Grading() {
  const { classId, quizId, submissionId } = useParams();
  const navigate = useNavigate();

  const [submission, setSubmission] = useState<any>(null);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [caseStudyScore, setCaseStudyScore] = useState<number>(0);
  const [theme, setTheme] = useState<ThemeMode>('dark');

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
    if (classId && quizId && submissionId) {
      fetchSubmissionDetails();
    }
  }, [classId, quizId, submissionId]);

  const normalizeSubmission = (raw: Record<string, any>, id: string) => {
    const autoScore = Number(raw.autoScore ?? 0);
    const savedCaseStudyScore = Number(raw.caseStudyScore ?? 0);
    const derivedCaseStudyMaxPoints = Number(
      raw.caseStudyMaxPoints ?? raw.caseStudyPoints ?? raw.manualPoints ?? 0
    );

    const normalizedCaseStudyAnswers: CaseStudyAnswerItem[] = Array.isArray(raw.caseStudyAnswers)
      ? raw.caseStudyAnswers.map((item: any) => {
          if (typeof item === 'string') {
            return { answer: item };
          }

          return {
            answer: String(
              item?.userAnswer ??
                item?.answer ??
                item?.studentAnswer ??
                item?.response ??
                ''
            ),
            questionText: String(item?.questionText ?? item?.text ?? ''),
            caseTitle: String(item?.caseTitle ?? ''),
            scenario: String(item?.caseDescription ?? item?.scenario ?? ''),
            points: Number(item?.points ?? 0),
          };
        })
      : raw.caseStudyAnswer
        ? [{ answer: String(raw.caseStudyAnswer) }]
        : [];

    const hasCaseStudy =
      Boolean(raw.hasCaseStudy) ||
      derivedCaseStudyMaxPoints > 0 ||
      normalizedCaseStudyAnswers.length > 0;

    const score = Number(
      raw.score ?? autoScore + (hasCaseStudy ? savedCaseStudyScore : 0)
    );

    let totalPossible = 0;

    if (raw.totalPossible !== undefined && raw.totalPossible !== null) {
      totalPossible = Number(raw.totalPossible);
    } else if (raw.total !== undefined && raw.total !== null) {
      totalPossible = Number(raw.total);
    } else if (raw.maxScore !== undefined && raw.maxScore !== null) {
      totalPossible = Number(raw.maxScore);
    } else if (raw.questionCount !== undefined && raw.questionCount !== null) {
      totalPossible = Number(raw.questionCount);
    } else {
      totalPossible = autoScore + (hasCaseStudy ? derivedCaseStudyMaxPoints : 0);
    }

    const normalizedStatus = String(raw.status || '').trim().toLowerCase();

    let finalStatus = 'pending';
    if (normalizedStatus === 'graded') {
      finalStatus = 'graded';
    } else if (normalizedStatus === 'reviewed') {
      finalStatus = 'reviewed';
    } else if (!hasCaseStudy) {
      finalStatus = 'graded';
    }

    return {
      id,
      ...raw,
      autoScore,
      caseStudyScore: hasCaseStudy ? savedCaseStudyScore : 0,
      caseStudyMaxPoints: hasCaseStudy ? derivedCaseStudyMaxPoints : 0,
      caseStudyAnswers: normalizedCaseStudyAnswers,
      caseStudyAnswer:
        normalizedCaseStudyAnswers.length > 0
          ? normalizedCaseStudyAnswers[0].answer || ''
          : '',
      hasCaseStudy,
      score,
      totalPossible,
      status: finalStatus,
    };
  };

  const fetchSubmissionDetails = async () => {
    if (!classId || !quizId || !submissionId) return;

    setLoading(true);

    try {
      const subRef = doc(
        db,
        'classes',
        classId,
        'quizzes',
        quizId,
        'submissions',
        submissionId
      );

      const subDoc = await getDoc(subRef);

      if (!subDoc.exists()) {
        navigate('/submissions');
        return;
      }

      const data = subDoc.data() as Record<string, any>;
      const normalizedSubmission = normalizeSubmission(data, subDoc.id);

      setSubmission(normalizedSubmission);
      setCaseStudyScore(normalizedSubmission.caseStudyScore);
    } catch (error) {
      console.error('Error fetching submission details:', error);
    } finally {
      setLoading(false);
    }
  };

  const handleSaveGrade = async () => {
    if (!classId || !quizId || !submissionId || !submission) return;

    setSaving(true);

    try {
      const autoScore = Number(submission.autoScore ?? 0);
      const hasCaseStudy = Boolean(submission.hasCaseStudy);
      const caseStudyMaxPoints = Number(submission.caseStudyMaxPoints ?? 0);

      const safeCaseStudyScore = hasCaseStudy
        ? Math.max(0, Math.min(Number(caseStudyScore) || 0, caseStudyMaxPoints))
        : 0;

      const finalScore = autoScore + safeCaseStudyScore;

      let totalPossible = 0;

      if (submission.totalPossible !== undefined && submission.totalPossible !== null) {
        totalPossible = Number(submission.totalPossible);
      } else if (submission.total !== undefined && submission.total !== null) {
        totalPossible = Number(submission.total);
      } else if (submission.maxScore !== undefined && submission.maxScore !== null) {
        totalPossible = Number(submission.maxScore);
      } else if (submission.questionCount !== undefined && submission.questionCount !== null) {
        totalPossible = Number(submission.questionCount);
      } else {
        totalPossible = autoScore + (hasCaseStudy ? caseStudyMaxPoints : 0);
      }

      const subRef = doc(
        db,
        'classes',
        classId,
        'quizzes',
        quizId,
        'submissions',
        submissionId
      );

      await updateDoc(subRef, {
        autoScore,
        caseStudyScore: safeCaseStudyScore,
        caseStudyMaxPoints: hasCaseStudy ? caseStudyMaxPoints : 0,
        feedback: '',
        score: finalScore,
        totalPossible,
        status: 'graded',
        gradedAt: serverTimestamp(),
        updatedAt: serverTimestamp(),
      });

      navigate('/submissions');
    } catch (error) {
      console.error('Error saving grade:', error);
      alert('Failed to save grade. Please try again.');
    } finally {
      setSaving(false);
    }
  };

  const isDark = theme === 'dark';

  const caseStudyAnswers: CaseStudyAnswerItem[] = useMemo(() => {
    if (!submission) return [];
    return Array.isArray(submission.caseStudyAnswers) ? submission.caseStudyAnswers : [];
  }, [submission]);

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

  if (!submission) {
    return (
      <div
        className={cn(
          'rounded-3xl p-8',
          isDark
            ? 'border border-white/10 bg-white/5 shadow-xl shadow-black/20'
            : 'border border-gray-100 bg-white shadow-sm'
        )}
      >
        <p className={cn('text-sm', isDark ? 'text-slate-400' : 'text-gray-500')}>
          Submission not found.
        </p>
      </div>
    );
  }

  const autoScore = Number(submission.autoScore ?? 0);
  const hasCaseStudy = Boolean(submission.hasCaseStudy);
  const caseStudyMaxPoints = Number(submission.caseStudyMaxPoints ?? 0);
  const displayScore = autoScore + (hasCaseStudy ? Number(caseStudyScore || 0) : 0);
  const displayTotal = Number(submission.totalPossible ?? 0);

  return (
    <div className="space-y-8 pb-20">
      <header className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
        <div className="space-y-2">
          <Link
            to="/submissions"
            className={cn(
              'inline-flex items-center gap-2 text-sm font-semibold transition-colors',
              isDark ? 'text-slate-400 hover:text-violet-300' : 'text-gray-500 hover:text-indigo-600'
            )}
          >
            <ArrowLeft size={16} />
            Back to Submissions
          </Link>
          <h1 className={cn('text-3xl font-bold tracking-tight', isDark ? 'text-white' : 'text-gray-900')}>
            Review Submission
          </h1>
        </div>

        <button
          onClick={handleSaveGrade}
          disabled={saving}
          className={cn(
            'flex items-center justify-center gap-2 rounded-xl px-6 py-3 text-sm font-bold transition-all disabled:opacity-70',
            isDark
              ? 'bg-violet-600 text-white shadow-lg shadow-violet-950/30 hover:bg-violet-500'
              : 'bg-indigo-600 text-white shadow-lg shadow-indigo-200 hover:bg-indigo-700'
          )}
        >
          {saving ? (
            <Loader2 className="animate-spin" size={18} />
          ) : (
            <CheckCircle2 size={18} />
          )}
          {hasCaseStudy ? 'Finalize Grade' : 'Save Score'}
        </button>
      </header>

      <div className={cn('grid grid-cols-1 gap-8', hasCaseStudy ? 'lg:grid-cols-3' : 'lg:grid-cols-1')}>
        <div className="space-y-6">
          <h2 className={cn('text-xl font-bold', isDark ? 'text-white' : 'text-gray-900')}>
            Submission Info
          </h2>

          <div
            className={cn(
              'space-y-6 rounded-3xl p-6',
              isDark
                ? 'border border-white/10 bg-white/5 shadow-xl shadow-black/20'
                : 'border border-gray-100 bg-white shadow-sm'
            )}
          >
            <div className="flex items-center gap-4">
              <div
                className={cn(
                  'flex h-12 w-12 items-center justify-center rounded-full',
                  isDark ? 'bg-violet-500/15 text-violet-300' : 'bg-indigo-50 text-indigo-600'
                )}
              >
                <User size={22} />
              </div>

              <div>
                <p className={cn('font-bold', isDark ? 'text-white' : 'text-gray-900')}>
                  {submission.studentName || 'Unnamed Student'}
                </p>
                <p className={cn('text-sm', isDark ? 'text-slate-400' : 'text-gray-500')}>
                  {submission.studentEmail || 'No email'}
                </p>
              </div>
            </div>

            <div className={cn('space-y-4 pt-4', isDark ? 'border-t border-white/10' : 'border-t border-gray-50')}>
              <div className="flex items-center justify-between">
                <div className={cn('flex items-center gap-2 text-sm', isDark ? 'text-slate-400' : 'text-gray-500')}>
                  <BookOpen size={16} />
                  <span>Quiz</span>
                </div>
                <span className={cn('text-sm font-bold', isDark ? 'text-white' : 'text-gray-900')}>
                  {submission.quizTitle || 'Untitled Quiz'}
                </span>
              </div>

              <div className="flex items-center justify-between">
                <div className={cn('flex items-center gap-2 text-sm', isDark ? 'text-slate-400' : 'text-gray-500')}>
                  <Clock size={16} />
                  <span>Submitted</span>
                </div>
                <span className={cn('text-sm font-bold', isDark ? 'text-white' : 'text-gray-900')}>
                  {submission.submittedAt?.toDate
                    ? format(submission.submittedAt.toDate(), 'MMM dd, HH:mm')
                    : '—'}
                </span>
              </div>

              <div className="flex items-center justify-between">
                <div className={cn('flex items-center gap-2 text-sm', isDark ? 'text-slate-400' : 'text-gray-500')}>
                  <Award size={16} />
                  <span>Current Score</span>
                </div>
                <span className={cn('text-sm font-bold', isDark ? 'text-violet-300' : 'text-indigo-600')}>
                  {displayScore} / {displayTotal}
                </span>
              </div>

              <div className="flex items-center justify-between">
                <div className={cn('flex items-center gap-2 text-sm', isDark ? 'text-slate-400' : 'text-gray-500')}>
                  <Award size={16} />
                  <span>Auto-Graded Score</span>
                </div>
                <span className={cn('text-sm font-bold', isDark ? 'text-white' : 'text-gray-900')}>
                  {autoScore}
                </span>
              </div>

              {hasCaseStudy && (
                <div className="flex items-center justify-between">
                  <div className={cn('flex items-center gap-2 text-sm', isDark ? 'text-slate-400' : 'text-gray-500')}>
                    <Award size={16} />
                    <span>Case Study Max Points</span>
                  </div>
                  <span className={cn('text-sm font-bold', isDark ? 'text-white' : 'text-gray-900')}>
                    {caseStudyMaxPoints}
                  </span>
                </div>
              )}
            </div>

            <div
              className={cn(
                'flex items-center gap-3 rounded-2xl p-4',
                submission.status === 'graded'
                  ? isDark
                    ? 'bg-emerald-500/10 text-emerald-300'
                    : 'bg-emerald-50 text-emerald-800'
                  : isDark
                    ? 'bg-amber-500/10 text-amber-300'
                    : 'bg-amber-50 text-amber-800'
              )}
            >
              {submission.status === 'graded' ? (
                <CheckCircle2 size={20} />
              ) : (
                <AlertCircle size={20} />
              )}
              <p className="text-xs font-bold uppercase tracking-wider">
                Status: {submission.status}
              </p>
            </div>
          </div>
        </div>

        {hasCaseStudy ? (
          <div className="space-y-6 lg:col-span-2">
            <h2 className={cn('text-xl font-bold', isDark ? 'text-white' : 'text-gray-900')}>
              Case Study Grading
            </h2>

            <div
              className={cn(
                'space-y-6 rounded-3xl p-6',
                isDark
                  ? 'border border-white/10 bg-white/5 shadow-xl shadow-black/20'
                  : 'border border-gray-100 bg-white shadow-sm'
              )}
            >
              {caseStudyAnswers.length > 0 ? (
                caseStudyAnswers.map((item, index) => (
                  <div
                    key={index}
                    className={cn(
                      'space-y-4 rounded-2xl p-4',
                      isDark ? 'border border-white/10 bg-white/5' : 'border border-gray-100 bg-gray-50'
                    )}
                  >
                    <div className="flex items-center justify-between">
                      <p className={cn('text-sm font-bold', isDark ? 'text-violet-300' : 'text-indigo-600')}>
                        Case-Based Answer {index + 1}
                      </p>
                      {item.points ? (
                        <span className={cn('text-xs', isDark ? 'text-slate-400' : 'text-gray-500')}>
                          {item.points} pts
                        </span>
                      ) : null}
                    </div>

                    {item.caseTitle ? (
                      <div>
                        <label className={cn('mb-2 block text-xs font-bold uppercase', isDark ? 'text-slate-400' : 'text-gray-500')}>
                          Case Title
                        </label>
                        <div
                          className={cn(
                            'rounded-xl border p-3 text-sm',
                            isDark ? 'border-white/10 bg-white/5 text-slate-200' : 'border-gray-100 bg-white text-gray-900'
                          )}
                        >
                          {item.caseTitle}
                        </div>
                      </div>
                    ) : null}

                    {item.questionText ? (
                      <div>
                        <label className={cn('mb-2 block text-xs font-bold uppercase', isDark ? 'text-slate-400' : 'text-gray-500')}>
                          Question
                        </label>
                        <div
                          className={cn(
                            'rounded-xl border p-3 text-sm',
                            isDark ? 'border-white/10 bg-white/5 text-slate-200' : 'border-gray-100 bg-white text-gray-900'
                          )}
                        >
                          {item.questionText}
                        </div>
                      </div>
                    ) : null}

                    {item.scenario ? (
                      <div>
                        <label className={cn('mb-2 block text-xs font-bold uppercase', isDark ? 'text-slate-400' : 'text-gray-500')}>
                          Scenario
                        </label>
                        <div
                          className={cn(
                            'rounded-xl border p-3 text-sm',
                            isDark ? 'border-white/10 bg-white/5 text-slate-200' : 'border-gray-100 bg-white text-gray-900'
                          )}
                        >
                          {item.scenario}
                        </div>
                      </div>
                    ) : null}

                    <div>
                      <label className={cn('mb-2 block text-xs font-bold uppercase', isDark ? 'text-slate-400' : 'text-gray-500')}>
                        Student Answer
                      </label>
                      <div
                        className={cn(
                          'min-h-[100px] rounded-xl border p-4 text-sm',
                          isDark ? 'border-white/10 bg-white/5 text-slate-200' : 'border-gray-100 bg-white text-gray-900'
                        )}
                      >
                        {item.answer || 'No answer submitted.'}
                      </div>
                    </div>
                  </div>
                ))
              ) : (
                <div>
                  <label
                    className={cn(
                      'mb-2 block text-xs font-bold uppercase',
                      isDark ? 'text-slate-400' : 'text-gray-500'
                    )}
                  >
                    Student Answer
                  </label>
                  <div
                    className={cn(
                      'min-h-[120px] rounded-2xl border p-4 text-sm',
                      isDark
                        ? 'border-white/10 bg-white/5 text-slate-200'
                        : 'border-gray-100 bg-white text-gray-900'
                    )}
                  >
                    {submission.caseStudyAnswer || 'No case study answer submitted.'}
                  </div>
                </div>
              )}

              <div
                className={cn(
                  'grid grid-cols-1 gap-4 pt-4',
                  isDark ? 'border-t border-white/10' : 'border-t border-gray-50'
                )}
              >
                <div>
                  <label
                    className={cn(
                      'mb-1.5 block text-xs font-bold uppercase',
                      isDark ? 'text-slate-400' : 'text-gray-500'
                    )}
                  >
                    Case Study Score
                  </label>
                  <input
                    type="number"
                    min={0}
                    max={caseStudyMaxPoints}
                    value={caseStudyScore}
                    onChange={(e) =>
                      setCaseStudyScore(
                        Math.max(0, Math.min(Number(e.target.value) || 0, caseStudyMaxPoints))
                      )
                    }
                    className={cn(
                      'w-full rounded-xl px-4 py-2 text-sm focus:outline-none',
                      isDark
                        ? 'border border-white/10 bg-white/5 text-white placeholder:text-slate-500 focus:border-violet-400/50'
                        : 'border border-gray-200 bg-gray-50 focus:ring-2 focus:ring-indigo-500'
                    )}
                  />
                  <p className={cn('mt-1 text-xs', isDark ? 'text-slate-500' : 'text-gray-500')}>
                    Maximum: {caseStudyMaxPoints} points
                  </p>
                </div>

                <div
                  className={cn(
                    'rounded-2xl p-4',
                    isDark ? 'bg-violet-500/10' : 'bg-indigo-50'
                  )}
                >
                  <p className={cn('text-sm font-semibold', isDark ? 'text-white' : 'text-gray-900')}>
                    Final Score Preview
                  </p>
                  <p className={cn('mt-2 text-3xl font-bold', isDark ? 'text-violet-300' : 'text-indigo-600')}>
                    {displayScore} / {displayTotal}
                  </p>
                </div>
              </div>
            </div>
          </div>
        ) : null}
      </div>
    </div>
  );
}