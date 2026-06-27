import { useEffect, useState } from 'react';
import { collection, query, where, getDocs } from 'firebase/firestore';
import { onAuthStateChanged, type User } from 'firebase/auth';
import { db, auth } from '../firebase';
import {
  GraduationCap,
  BookOpen,
  Users,
  ChevronRight,
  TrendingUp,
  AlertCircle,
} from 'lucide-react';
import { motion, AnimatePresence } from 'motion/react';
import { cn } from '../lib/utils';
import { Link, useNavigate } from 'react-router-dom';

type ThemeMode = 'light' | 'dark';

export default function Dashboard() {
  const [stats, setStats] = useState({
    totalClasses: 0,
    totalQuizzes: 0,
    totalStudents: 0,
    pendingGrading: 0,
  });
  const [recentQuizzes, setRecentQuizzes] = useState<any[]>([]);
  const [loading, setLoading] = useState(true);
  const [theme, setTheme] = useState<ThemeMode>('dark');

  const [showQuizDialog, setShowQuizDialog] = useState(false);
  const [selectedQuiz, setSelectedQuiz] = useState<any>(null);

  const navigate = useNavigate();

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
    const fetchDashboardData = async (user: User) => {
      setLoading(true);

      try {
        const classesQuery = query(
          collection(db, 'classes'),
          where('instructorId', '==', user.uid)
        );

        const classesSnapshot = await getDocs(classesQuery);
        const classesCount = classesSnapshot.size;

        let quizzesCount = 0;
        let pendingGradingCount = 0;
        const quizzesList: any[] = [];
        const uniqueStudentEmails = new Set<string>();

        for (const classDoc of classesSnapshot.docs) {
          const classId = classDoc.id;
          const classData = classDoc.data() as Record<string, any>;
          const className = classData.name || 'Unnamed Class';

          try {
            const quizzesSnapshot = await getDocs(
              collection(db, 'classes', classId, 'quizzes')
            );

            quizzesCount += quizzesSnapshot.size;

            quizzesSnapshot.docs.forEach((quizDoc) => {
              const quizData = quizDoc.data() as Record<string, any>;
              quizzesList.push({
                id: quizDoc.id,
                classId,
                className,
                ...quizData,
              });
            });

            for (const quizDoc of quizzesSnapshot.docs) {
              const quizId = quizDoc.id;

              try {
                const submissionsSnapshot = await getDocs(
                  collection(db, 'classes', classId, 'quizzes', quizId, 'submissions')
                );

                submissionsSnapshot.docs.forEach((subDoc) => {
                  const subData = subDoc.data() as Record<string, any>;
                  const normalizedStatus = String(subData.status || '').trim().toLowerCase();
                  const hasCaseStudy =
                    Boolean(subData.hasCaseStudy) ||
                    Number(subData.caseStudyMaxPoints ?? 0) > 0;

                  let finalStatus = 'pending';

                  if (normalizedStatus === 'graded') {
                    finalStatus = 'graded';
                  } else if (normalizedStatus === 'reviewed') {
                    finalStatus = 'reviewed';
                  } else if (normalizedStatus === 'pending') {
                    finalStatus = 'pending';
                  } else if (!hasCaseStudy) {
                    finalStatus = 'graded';
                  }

                  if (finalStatus === 'pending') {
                    pendingGradingCount += 1;
                  }
                });
              } catch (error) {
                console.error(`Error fetching submissions for class ${classId}, quiz ${quizId}:`, error);
              }
            }
          } catch (error) {
            console.error(`Error fetching quizzes for class ${classId}:`, error);
          }

          try {
            const studentsSnapshot = await getDocs(
              collection(db, 'classes', classId, 'students')
            );

            studentsSnapshot.docs.forEach((studentDoc) => {
              const studentData = studentDoc.data() as Record<string, any>;
              const email = String(studentData.email || studentData.studentEmail || '')
                .trim()
                .toLowerCase();

              if (email) {
                uniqueStudentEmails.add(email);
              }
            });
          } catch (error) {
            console.error(`Error fetching students for class ${classId}:`, error);
          }
        }

        setStats({
          totalClasses: classesCount,
          totalQuizzes: quizzesCount,
          totalStudents: uniqueStudentEmails.size,
          pendingGrading: pendingGradingCount,
        });

        setRecentQuizzes(
          quizzesList
            .sort((a, b) => {
              const aTime = a.createdAt?.toMillis?.() || 0;
              const bTime = b.createdAt?.toMillis?.() || 0;
              return bTime - aTime;
            })
            .slice(0, 5)
        );
      } catch (error) {
        console.error('Error fetching dashboard data:', error);
      } finally {
        setLoading(false);
      }
    };

    const unsubscribe = onAuthStateChanged(auth, async (user) => {
      if (!user) {
        setStats({
          totalClasses: 0,
          totalQuizzes: 0,
          totalStudents: 0,
          pendingGrading: 0,
        });
        setRecentQuizzes([]);
        setLoading(false);
        return;
      }

      await fetchDashboardData(user);
    });

    return () => unsubscribe();
  }, []);

  const isDark = theme === 'dark';

  const statCards = [
    {
      name: 'Total Classes',
      value: stats.totalClasses,
      icon: GraduationCap,
      color: isDark ? 'bg-blue-500/20 text-blue-300' : 'bg-blue-500 text-white',
      trend: 'Your classes',
    },
    {
      name: 'Total Quizzes',
      value: stats.totalQuizzes,
      icon: BookOpen,
      color: isDark ? 'bg-violet-500/20 text-violet-300' : 'bg-indigo-500 text-white',
      trend: 'Across all classes',
    },
    {
      name: 'Total Students',
      value: stats.totalStudents,
      icon: Users,
      color: isDark ? 'bg-emerald-500/20 text-emerald-300' : 'bg-emerald-500 text-white',
      trend: 'Unique by email',
    },
    {
      name: 'Pending Grading',
      value: stats.pendingGrading,
      icon: AlertCircle,
      color: isDark ? 'bg-amber-500/20 text-amber-300' : 'bg-amber-500 text-white',
      trend: 'Needs attention',
    },
  ];

  const openQuizDialog = (quiz: any) => {
    setSelectedQuiz(quiz);
    setShowQuizDialog(true);
  };

  const closeQuizDialog = () => {
    setShowQuizDialog(false);
    setSelectedQuiz(null);
  };

  const proceedToQuizEdit = () => {
    if (!selectedQuiz) return;
    navigate(`/quizzes/edit/${selectedQuiz.id}?classId=${selectedQuiz.classId}`);
  };

  if (loading) {
    return (
      <div className="flex h-64 items-center justify-center">
        <div
          className={cn(
            'h-8 w-8 animate-spin rounded-full border-4 border-t-transparent',
            isDark ? 'border-violet-400' : 'border-indigo-600'
          )}
        />
      </div>
    );
  }

  return (
    <>
      <div className="space-y-8">
        <header>
          <h1 className={cn('text-3xl font-bold tracking-tight', isDark ? 'text-white' : 'text-gray-900')}>
            Dashboard Overview
          </h1>
          <p className={cn('mt-1', isDark ? 'text-slate-400' : 'text-gray-500')}>
            Welcome back! Here&apos;s what&apos;s happening in your classes today.
          </p>
        </header>

        <div className="grid grid-cols-1 gap-6 sm:grid-cols-2 lg:grid-cols-4">
          {statCards.map((stat, i) => (
            <motion.div
              key={stat.name}
              initial={{ opacity: 0, y: 20 }}
              animate={{ opacity: 1, y: 0 }}
              transition={{ delay: i * 0.1 }}
              className={cn(
                'group relative overflow-hidden rounded-3xl p-6 transition-all',
                isDark
                  ? 'border border-white/10 bg-white/5 shadow-xl shadow-black/20 hover:bg-white/[0.07]'
                  : 'border border-gray-100 bg-white shadow-sm hover:shadow-md'
              )}
            >
              <div className="flex items-center justify-between">
                <div
                  className={cn(
                    'flex h-12 w-12 items-center justify-center rounded-2xl shadow-lg',
                    stat.color
                  )}
                >
                  <stat.icon size={24} />
                </div>

                <div
                  className={cn(
                    'flex items-center gap-1 text-xs font-medium',
                    isDark ? 'text-emerald-300' : 'text-emerald-600'
                  )}
                >
                  <TrendingUp size={14} />
                  {stat.trend}
                </div>
              </div>

              <div className="mt-4">
                <p className={cn('text-sm font-medium', isDark ? 'text-slate-400' : 'text-gray-500')}>
                  {stat.name}
                </p>
                <p className={cn('text-3xl font-bold', isDark ? 'text-white' : 'text-gray-900')}>
                  {stat.value}
                </p>
              </div>
            </motion.div>
          ))}
        </div>

        <div className="grid grid-cols-1 gap-8 lg:grid-cols-3">
          <div className="space-y-4 lg:col-span-2">
            <div className="flex items-center justify-between">
              <h2 className={cn('text-xl font-bold', isDark ? 'text-white' : 'text-gray-900')}>
                Recent Quizzes
              </h2>
              <Link
                to="/quizzes"
                className={cn(
                  'text-sm font-semibold transition',
                  isDark ? 'text-violet-300 hover:text-violet-200' : 'text-indigo-600 hover:text-indigo-700'
                )}
              >
                View all
              </Link>
            </div>

            <div
              className={cn(
                'overflow-hidden rounded-3xl',
                isDark
                  ? 'border border-white/10 bg-white/5 shadow-xl shadow-black/20'
                  : 'border border-gray-100 bg-white shadow-sm'
              )}
            >
              {recentQuizzes.length > 0 ? (
                <div className={cn(isDark ? 'divide-y divide-white/10' : 'divide-y divide-gray-50')}>
                  {recentQuizzes.map((quiz) => (
                    <button
                      key={`${quiz.classId}_${quiz.id}`}
                      type="button"
                      onClick={() => openQuizDialog(quiz)}
                      className={cn(
                        'flex w-full items-center justify-between p-5 text-left transition-colors',
                        isDark ? 'hover:bg-white/[0.04]' : 'hover:bg-gray-50'
                      )}
                    >
                      <div className="flex items-center gap-4">
                        <div
                          className={cn(
                            'flex h-10 w-10 items-center justify-center rounded-xl',
                            isDark ? 'bg-violet-500/15 text-violet-300' : 'bg-indigo-50 text-indigo-600'
                          )}
                        >
                          <BookOpen size={20} />
                        </div>

                        <div>
                          <p className={cn('font-semibold', isDark ? 'text-white' : 'text-gray-900')}>
                            {quiz.title || 'Untitled Quiz'}
                          </p>
                          <p className={cn('text-xs', isDark ? 'text-slate-400' : 'text-gray-500')}>
                            {quiz.className} • {quiz.questionCount || 0} Questions
                          </p>
                        </div>
                      </div>

                      <div className="flex items-center gap-4">
                        <span
                          className={cn(
                            'rounded-full px-2.5 py-0.5 text-[10px] font-bold uppercase tracking-wider',
                            quiz.status === 'published'
                              ? isDark
                                ? 'bg-emerald-500/15 text-emerald-300'
                                : 'bg-emerald-100 text-emerald-700'
                              : isDark
                                ? 'bg-white/10 text-slate-300'
                                : 'bg-gray-100 text-gray-600'
                          )}
                        >
                          {quiz.status || 'draft'}
                        </span>
                        <ChevronRight size={18} className={cn(isDark ? 'text-slate-500' : 'text-gray-300')} />
                      </div>
                    </button>
                  ))}
                </div>
              ) : (
                <div className="flex flex-col items-center justify-center py-12 text-center">
                  <div
                    className={cn(
                      'mb-4 rounded-full p-4',
                      isDark ? 'bg-white/5 text-slate-500' : 'bg-gray-50 text-gray-400'
                    )}
                  >
                    <BookOpen size={32} />
                  </div>
                  <p className={cn('text-sm font-medium', isDark ? 'text-slate-400' : 'text-gray-500')}>
                    No quizzes created yet.
                  </p>
                  <Link
                    to="/quizzes/new"
                    className={cn(
                      'mt-4 text-sm font-bold transition',
                      isDark ? 'text-violet-300 hover:text-violet-200' : 'text-indigo-600 hover:text-indigo-700'
                    )}
                  >
                    Create your first quiz
                  </Link>
                </div>
              )}
            </div>
          </div>

          <div className="space-y-4">
            <h2 className={cn('text-xl font-bold', isDark ? 'text-white' : 'text-gray-900')}>
              Pending Grading
            </h2>

            <div
              className={cn(
                'rounded-3xl p-6',
                isDark
                  ? 'border border-white/10 bg-white/5 shadow-xl shadow-black/20'
                  : 'border border-gray-100 bg-white shadow-sm'
              )}
            >
              {stats.pendingGrading > 0 ? (
                <div className="space-y-4">
                  <div
                    className={cn(
                      'flex items-center gap-3 rounded-2xl p-4',
                      isDark ? 'bg-amber-500/10 text-amber-300' : 'bg-amber-50 text-amber-800'
                    )}
                  >
                    <AlertCircle size={20} className="shrink-0" />
                    <p className="text-sm font-medium">
                      You have {stats.pendingGrading} case studies waiting to be graded.
                    </p>
                  </div>

                  <Link
                    to="/submissions"
                    className={cn(
                      'flex w-full items-center justify-center gap-2 rounded-xl py-3 text-sm font-bold transition-all',
                      isDark
                        ? 'bg-violet-600 text-white hover:bg-violet-500'
                        : 'bg-gray-900 text-white hover:bg-gray-800'
                    )}
                  >
                    Start Grading
                    <ChevronRight size={16} />
                  </Link>
                </div>
              ) : (
                <div className="flex flex-col items-center justify-center py-8 text-center">
                  <div
                    className={cn(
                      'mb-3 rounded-full p-3',
                      isDark ? 'bg-emerald-500/10 text-emerald-300' : 'bg-emerald-50 text-emerald-500'
                    )}
                  >
                    <TrendingUp size={24} />
                  </div>
                  <p className={cn('text-sm font-medium', isDark ? 'text-slate-400' : 'text-gray-500')}>
                    All caught up! No pending submissions.
                  </p>
                </div>
              )}
            </div>
          </div>
        </div>
      </div>

      <AnimatePresence>
        {showQuizDialog && selectedQuiz && (
          <motion.div
            initial={{ opacity: 0 }}
            animate={{ opacity: 1 }}
            exit={{ opacity: 0 }}
            className="fixed inset-0 z-[100] flex items-center justify-center bg-black/60 px-4 backdrop-blur-sm"
          >
            <motion.div
              initial={{ opacity: 0, scale: 0.95, y: 10 }}
              animate={{ opacity: 1, scale: 1, y: 0 }}
              exit={{ opacity: 0, scale: 0.95, y: 10 }}
              className={cn(
                'w-full max-w-md rounded-3xl p-6 shadow-2xl',
                isDark
                  ? 'border border-white/10 bg-slate-900'
                  : 'border border-gray-100 bg-white'
              )}
            >
              <h3 className={cn('text-xl font-bold', isDark ? 'text-white' : 'text-gray-900')}>
                Open Quiz Editor?
              </h3>

              <p className={cn('mt-3 text-sm leading-6', isDark ? 'text-slate-300' : 'text-gray-600')}>
                Are you sure you want to proceed to edit
                <span className={cn('font-semibold', isDark ? 'text-violet-300' : 'text-indigo-600')}>
                  {' '}"{selectedQuiz.title || 'Untitled Quiz'}"
                </span>
                ?
              </p>

              <p className={cn('mt-2 text-xs', isDark ? 'text-slate-500' : 'text-gray-500')}>
                Class: {selectedQuiz.className || 'Unnamed Class'}
              </p>

              <div className="mt-6 flex justify-end gap-3">
                <button
                  type="button"
                  onClick={closeQuizDialog}
                  className={cn(
                    'rounded-xl px-4 py-2 text-sm font-semibold transition',
                    isDark
                      ? 'border border-white/10 text-slate-200 hover:bg-white/5'
                      : 'border border-gray-300 text-gray-700 hover:bg-gray-50'
                  )}
                >
                  Cancel
                </button>

                <button
                  type="button"
                  onClick={proceedToQuizEdit}
                  className={cn(
                    'rounded-xl px-4 py-2 text-sm font-semibold text-white transition',
                    isDark
                      ? 'bg-violet-600 hover:bg-violet-500'
                      : 'bg-indigo-600 hover:bg-indigo-700'
                  )}
                >
                  Yes, Proceed
                </button>
              </div>
            </motion.div>
          </motion.div>
        )}
      </AnimatePresence>
    </>
  );
}