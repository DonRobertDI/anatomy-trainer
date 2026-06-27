import { useEffect, useMemo, useState } from 'react';
import { useSearchParams, Link } from 'react-router-dom';
import {
  collection,
  query,
  where,
  getDocs,
  deleteDoc,
  doc,
  updateDoc,
  increment,
} from 'firebase/firestore';
import { onAuthStateChanged, type User } from 'firebase/auth';
import { db, auth } from '../firebase';
import {
  BookOpen,
  Plus,
  Search,
  Trash2,
  Edit2,
  Clock,
  Calendar,
  FileText,
  Loader2,
  Filter,
  GraduationCap,
  AlertTriangle,
} from 'lucide-react';
import { motion, AnimatePresence } from 'motion/react';
import { cn } from '../lib/utils';
import { format } from 'date-fns';
import CustomSelect from '../components/CustomSelect';

type ThemeMode = 'light' | 'dark';

export default function Quizzes() {
  const [searchParams] = useSearchParams();
  const classIdParam = searchParams.get('classId');

  const [quizzes, setQuizzes] = useState<any[]>([]);
  const [classes, setClasses] = useState<any[]>([]);
  const [loading, setLoading] = useState(true);
  const [searchQuery, setSearchQuery] = useState('');
  const [selectedClassId, setSelectedClassId] = useState<string>(classIdParam || 'all');
  const [theme, setTheme] = useState<ThemeMode>('dark');

  const [quizToDelete, setQuizToDelete] = useState<any | null>(null);
  const [deleting, setDeleting] = useState(false);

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

  const fetchClassesAndQuizzes = async (user: User, classId: string) => {
    setLoading(true);

    try {
      const classesQuery = query(
        collection(db, 'classes'),
        where('instructorId', '==', user.uid)
      );
      const classesSnapshot = await getDocs(classesQuery);

      const classesList = classesSnapshot.docs.map((doc) => ({
        id: doc.id,
        ...doc.data(),
      }));

      setClasses(classesList);

      let quizzesList: any[] = [];

      if (classId === 'all') {
        for (const classDoc of classesSnapshot.docs) {
          const quizzesQuery = query(collection(db, 'classes', classDoc.id, 'quizzes'));
          const quizzesSnapshot = await getDocs(quizzesQuery);

          quizzesSnapshot.docs.forEach((quizDoc) => {
            quizzesList.push({
              id: quizDoc.id,
              classId: classDoc.id,
              className: (classDoc.data() as any).name,
              ...quizDoc.data(),
            });
          });
        }
      } else {
        const quizzesQuery = query(collection(db, 'classes', classId, 'quizzes'));
        const quizzesSnapshot = await getDocs(quizzesQuery);

        const className =
          (classesList as any[]).find((c) => c.id === classId)?.name || '';

        quizzesList = quizzesSnapshot.docs.map((quizDoc) => ({
          id: quizDoc.id,
          classId,
          className,
          ...quizDoc.data(),
        }));
      }

      setQuizzes(
        quizzesList.sort(
          (a, b) => (b.createdAt?.toMillis?.() || 0) - (a.createdAt?.toMillis?.() || 0)
        )
      );
    } catch (error) {
      console.error('Error fetching quizzes:', error);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    let active = true;

    const unsubscribe = onAuthStateChanged(auth, async (user) => {
      if (!active) return;

      if (!user) {
        setClasses([]);
        setQuizzes([]);
        setLoading(false);
        return;
      }

      await fetchClassesAndQuizzes(user, selectedClassId);
    });

    return () => {
      active = false;
      unsubscribe();
    };
  }, [selectedClassId]);

  const openDeleteDialog = (quiz: any) => {
    setQuizToDelete(quiz);
  };

  const closeDeleteDialog = () => {
    if (deleting) return;
    setQuizToDelete(null);
  };

  const handleConfirmDeleteQuiz = async () => {
    if (!quizToDelete) return;

    try {
      setDeleting(true);

      await deleteDoc(doc(db, 'classes', quizToDelete.classId, 'quizzes', quizToDelete.id));

      await updateDoc(doc(db, 'classes', quizToDelete.classId), {
        quizCount: increment(-1),
      });

      setQuizToDelete(null);

      if (auth.currentUser) {
        await fetchClassesAndQuizzes(auth.currentUser, selectedClassId);
      }
    } catch (error) {
      console.error('Error deleting quiz:', error);
    } finally {
      setDeleting(false);
    }
  };

  const handleToggleStatus = async (
    classId: string,
    quizId: string,
    currentStatus: string
  ) => {
    const newStatus = currentStatus === 'published' ? 'closed' : 'published';

    try {
      await updateDoc(doc(db, 'classes', classId, 'quizzes', quizId), {
        status: newStatus,
      });

      setQuizzes((prev) =>
        prev.map((q) => (q.id === quizId ? { ...q, status: newStatus } : q))
      );
    } catch (error) {
      console.error('Error updating quiz status:', error);
    }
  };

  const filteredQuizzes = quizzes.filter((q) => {
    const title = String(q.title || '').toLowerCase();
    const className = String(q.className || '').toLowerCase();
    const search = searchQuery.toLowerCase();

    return title.includes(search) || className.includes(search);
  });

  const classOptions = useMemo(
    () => [
      { value: 'all', label: 'All Classes' },
      ...classes.map((c: any) => ({
        value: c.id,
        label: c.name,
      })),
    ],
    [classes]
  );

  const isDark = theme === 'dark';

  return (
    <>
      <div className="space-y-8">
        <header className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
          <div>
            <h1 className={cn('text-3xl font-bold tracking-tight', isDark ? 'text-white' : 'text-gray-900')}>
              Quiz Management
            </h1>
            <p className={cn('mt-1', isDark ? 'text-slate-400' : 'text-gray-500')}>
              Create, edit, and publish quizzes for your students.
            </p>
          </div>

          <Link
            to="/quizzes/new"
            className={cn(
              'flex items-center justify-center gap-2 rounded-xl px-6 py-3 text-sm font-bold transition-all',
              isDark
                ? 'bg-violet-600 text-white shadow-lg shadow-violet-950/30 hover:bg-violet-500'
                : 'bg-indigo-600 text-white shadow-lg shadow-indigo-200 hover:bg-indigo-700'
            )}
          >
            <Plus size={20} />
            Create Quiz
          </Link>
        </header>

        <div className="flex flex-col gap-4 sm:flex-row sm:items-center">
          <div className="relative flex-1">
            <div
              className={cn(
                'pointer-events-none absolute inset-y-0 left-0 flex items-center pl-4',
                isDark ? 'text-slate-500' : 'text-gray-400'
              )}
            >
              <Search size={20} />
            </div>
            <input
              type="text"
              placeholder="Search quizzes by title..."
              value={searchQuery}
              onChange={(e) => setSearchQuery(e.target.value)}
              className={cn(
                'w-full rounded-2xl py-4 pl-12 pr-4 text-sm transition-all focus:outline-none',
                isDark
                  ? 'border border-white/10 bg-white/5 text-white placeholder:text-slate-500 focus:border-violet-400/50 focus:bg-white/10'
                  : 'border border-gray-100 bg-white shadow-sm focus:border-indigo-600 focus:ring-4 focus:ring-indigo-50'
              )}
            />
          </div>

          <div className="w-full sm:w-[220px]">
            <CustomSelect
              value={selectedClassId}
              onChange={(value) => setSelectedClassId(String(value))}
              options={classOptions}
              icon={<Filter size={18} />}
            />
          </div>
        </div>

        {loading ? (
          <div className="flex h-64 items-center justify-center">
            <Loader2
              className={cn('animate-spin', isDark ? 'text-violet-300' : 'text-indigo-600')}
              size={32}
            />
          </div>
        ) : filteredQuizzes.length > 0 ? (
          <div className="grid grid-cols-1 gap-6">
            {filteredQuizzes.map((quiz, i) => (
              <motion.div
                key={`${quiz.classId}_${quiz.id}`}
                initial={{ opacity: 0, x: -20 }}
                animate={{ opacity: 1, x: 0 }}
                transition={{ delay: i * 0.05 }}
                className={cn(
                  'group flex flex-col justify-between rounded-3xl p-6 transition-all sm:flex-row sm:items-center',
                  isDark
                    ? 'border border-white/10 bg-white/5 shadow-xl shadow-black/20 hover:bg-white/[0.07]'
                    : 'border border-gray-100 bg-white shadow-sm hover:shadow-md'
                )}
              >
                <div className="flex items-center gap-5">
                  <div
                    className={cn(
                      'flex h-14 w-14 items-center justify-center rounded-2xl shadow-sm',
                      quiz.status === 'published'
                        ? isDark
                          ? 'bg-emerald-500/15 text-emerald-300'
                          : 'bg-emerald-50 text-emerald-600'
                        : quiz.status === 'draft'
                          ? isDark
                            ? 'bg-white/10 text-slate-300'
                            : 'bg-gray-50 text-gray-600'
                          : isDark
                            ? 'bg-red-500/15 text-red-300'
                            : 'bg-red-50 text-red-600'
                    )}
                  >
                    <BookOpen size={28} />
                  </div>

                  <div>
                    <div className="flex flex-wrap items-center gap-3">
                      <h3 className={cn('text-xl font-bold', isDark ? 'text-white' : 'text-gray-900')}>
                        {quiz.title || 'Untitled Quiz'}
                      </h3>
                      <span
                        className={cn(
                          'rounded-full px-2.5 py-0.5 text-[10px] font-bold uppercase tracking-wider',
                          quiz.status === 'published'
                            ? isDark
                              ? 'bg-emerald-500/15 text-emerald-300'
                              : 'bg-emerald-100 text-emerald-700'
                            : quiz.status === 'draft'
                              ? isDark
                                ? 'bg-white/10 text-slate-300'
                                : 'bg-gray-100 text-gray-600'
                              : isDark
                                ? 'bg-red-500/15 text-red-300'
                                : 'bg-red-100 text-red-700'
                        )}
                      >
                        {quiz.status}
                      </span>
                    </div>

                    <div className={cn('mt-1 flex flex-wrap items-center gap-x-4 gap-y-1 text-sm', isDark ? 'text-slate-400' : 'text-gray-500')}>
                      <div
                        className={cn(
                          'flex items-center gap-1.5 font-medium',
                          isDark ? 'text-violet-300' : 'text-indigo-600'
                        )}
                      >
                        <GraduationCap size={14} />
                        {quiz.className}
                      </div>

                      <div className="flex items-center gap-1.5">
                        <FileText size={14} />
                        {quiz.questionCount || 0} Questions
                      </div>

                      {quiz.isTimed && (
                        <div className="flex items-center gap-1.5">
                          <Clock size={14} />
                          {quiz.duration} mins
                        </div>
                      )}

                      <div className="flex items-center gap-1.5">
                        <Calendar size={14} />
                        {quiz.createdAt?.toDate ? format(quiz.createdAt.toDate(), 'MMM d, yyyy') : 'No date'}
                      </div>
                    </div>
                  </div>
                </div>

                <div className="mt-6 flex items-center gap-3 sm:mt-0">
                  <button
                    onClick={() => handleToggleStatus(quiz.classId, quiz.id, quiz.status)}
                    className={cn(
                      'flex items-center gap-2 rounded-xl px-4 py-2.5 text-sm font-bold transition-all',
                      quiz.status === 'published'
                        ? isDark
                          ? 'bg-amber-500/10 text-amber-300 hover:bg-amber-500/15'
                          : 'bg-amber-50 text-amber-600 hover:bg-amber-100'
                        : isDark
                          ? 'bg-emerald-500/10 text-emerald-300 hover:bg-emerald-500/15'
                          : 'bg-emerald-50 text-emerald-600 hover:bg-emerald-100'
                    )}
                  >
                    {quiz.status === 'published' ? 'Close Quiz' : 'Publish Quiz'}
                  </button>

                  <Link
                    to={`/quizzes/edit/${quiz.id}?classId=${quiz.classId}`}
                    className={cn(
                      'flex h-10 w-10 items-center justify-center rounded-xl transition-all',
                      isDark
                        ? 'bg-white/5 text-slate-300 hover:bg-violet-500/15 hover:text-violet-300'
                        : 'bg-gray-50 text-gray-600 hover:bg-indigo-50 hover:text-indigo-600'
                    )}
                  >
                    <Edit2 size={18} />
                  </Link>

                  <button
                    onClick={() => openDeleteDialog(quiz)}
                    className={cn(
                      'flex h-10 w-10 items-center justify-center rounded-xl transition-all',
                      isDark
                        ? 'bg-white/5 text-slate-500 hover:bg-red-500/10 hover:text-red-300'
                        : 'bg-gray-50 text-gray-400 hover:bg-red-50 hover:text-red-600'
                    )}
                  >
                    <Trash2 size={18} />
                  </button>
                </div>
              </motion.div>
            ))}
          </div>
        ) : (
          <div className="flex flex-col items-center justify-center py-20 text-center">
            <div
              className={cn(
                'mb-6 rounded-full p-6',
                isDark ? 'bg-white/5 text-slate-500' : 'bg-gray-50 text-gray-400'
              )}
            >
              <BookOpen size={48} />
            </div>
            <h3 className={cn('text-xl font-bold', isDark ? 'text-white' : 'text-gray-900')}>
              No quizzes found
            </h3>
            <p className={cn('mt-2', isDark ? 'text-slate-400' : 'text-gray-500')}>
              Create quizzes to test your students&apos; knowledge.
            </p>
            <Link
              to="/quizzes/new"
              className={cn(
                'mt-8 rounded-xl px-8 py-3 text-sm font-bold transition-all',
                isDark
                  ? 'bg-violet-600 text-white shadow-lg shadow-violet-950/30 hover:bg-violet-500'
                  : 'bg-indigo-600 text-white shadow-lg shadow-indigo-200 hover:bg-indigo-700'
              )}
            >
              Create Quiz
            </Link>
          </div>
        )}
      </div>

      <AnimatePresence>
        {quizToDelete && (
          <motion.div
            initial={{ opacity: 0 }}
            animate={{ opacity: 1 }}
            exit={{ opacity: 0 }}
            className="fixed inset-0 z-[80] flex items-center justify-center px-4 backdrop-blur-sm"
          >
            <div
              className={cn(
                'absolute inset-0',
                isDark ? 'bg-black/60' : 'bg-gray-900/40'
              )}
              onClick={closeDeleteDialog}
            />

            <motion.div
              initial={{ opacity: 0, scale: 0.95, y: 12 }}
              animate={{ opacity: 1, scale: 1, y: 0 }}
              exit={{ opacity: 0, scale: 0.95, y: 12 }}
              className={cn(
                'relative w-full max-w-md rounded-3xl p-6 shadow-2xl',
                isDark
                  ? 'border border-white/10 bg-slate-900'
                  : 'border border-gray-100 bg-white'
              )}
            >
              <div className="flex items-start gap-4">
                <div
                  className={cn(
                    'flex h-12 w-12 shrink-0 items-center justify-center rounded-2xl',
                    isDark ? 'bg-red-500/10 text-red-300' : 'bg-red-50 text-red-600'
                  )}
                >
                  <AlertTriangle size={24} />
                </div>

                <div className="flex-1">
                  <h3 className={cn('text-xl font-bold', isDark ? 'text-white' : 'text-gray-900')}>
                    Delete Quiz?
                  </h3>

                  <p className={cn('mt-3 text-sm leading-6', isDark ? 'text-slate-300' : 'text-gray-600')}>
                    Are you sure you want to delete
                    <span className={cn('font-semibold', isDark ? 'text-violet-300' : 'text-indigo-600')}>
                      {' '}"{quizToDelete.title || 'Untitled Quiz'}"
                    </span>
                    ?
                  </p>

                  <p className={cn('mt-2 text-xs', isDark ? 'text-slate-500' : 'text-gray-500')}>
                    All student submissions related to this quiz may also be affected. This action cannot be undone.
                  </p>
                </div>
              </div>

              <div className="mt-6 flex justify-end gap-3">
                <button
                  type="button"
                  onClick={closeDeleteDialog}
                  disabled={deleting}
                  className={cn(
                    'rounded-xl px-4 py-2 text-sm font-semibold transition disabled:opacity-60',
                    isDark
                      ? 'border border-white/10 text-slate-200 hover:bg-white/5'
                      : 'border border-gray-300 text-gray-700 hover:bg-gray-50'
                  )}
                >
                  Cancel
                </button>

                <button
                  type="button"
                  onClick={handleConfirmDeleteQuiz}
                  disabled={deleting}
                  className="rounded-xl bg-red-600 px-4 py-2 text-sm font-semibold text-white transition hover:bg-red-700 disabled:opacity-60"
                >
                  {deleting ? 'Deleting...' : 'Yes, Delete'}
                </button>
              </div>
            </motion.div>
          </motion.div>
        )}
      </AnimatePresence>
    </>
  );
}