import { useEffect, useMemo, useState } from 'react';
import { useParams, useNavigate, Link } from 'react-router-dom';
import {
  doc,
  getDoc,
  collection,
  getDocs,
  deleteDoc,
  updateDoc,
  query,
  where,
  increment,
} from 'firebase/firestore';
import { db } from '../firebase';
import {
  ArrowLeft,
  Users,
  BookOpen,
  Code,
  Search,
  UserMinus,
  Mail,
  Calendar,
  Loader2,
  AlertCircle,
  AlertTriangle,
  Edit2,
  Clock,
  FileText,
  Trash2,
} from 'lucide-react';
import { format } from 'date-fns';
import { cn } from '../lib/utils';
import { AnimatePresence, motion } from 'motion/react';

type ThemeMode = 'light' | 'dark';

type DialogType = 'student' | 'quiz' | null;

export default function ClassDetails() {
  const { classId } = useParams();
  const navigate = useNavigate();

  const [classData, setClassData] = useState<any>(null);
  const [students, setStudents] = useState<any[]>([]);
  const [quizzes, setQuizzes] = useState<any[]>([]);
  const [loading, setLoading] = useState(true);
  const [studentSearchQuery, setStudentSearchQuery] = useState('');
  const [quizSearchQuery, setQuizSearchQuery] = useState('');
  const [unrolling, setUnrolling] = useState<string | null>(null);
  const [deletingQuiz, setDeletingQuiz] = useState<string | null>(null);
  const [togglingQuiz, setTogglingQuiz] = useState<string | null>(null);
  const [theme, setTheme] = useState<ThemeMode>('dark');

  const [studentToRemove, setStudentToRemove] = useState<any | null>(null);
  const [quizToDelete, setQuizToDelete] = useState<any | null>(null);

  const [dialogType, setDialogType] = useState<DialogType>(null);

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
    if (classId) {
      fetchClassDetails();
    }
  }, [classId]);

  const fetchClassDetails = async () => {
    if (!classId) return;

    setLoading(true);

    try {
      const classRef = doc(db, 'classes', classId);
      const classDoc = await getDoc(classRef);

      if (!classDoc.exists()) {
        navigate('/classes');
        return;
      }

      const firestoreClassData: any = classDoc.data() || {};
      const classObj: any = {
        id: classDoc.id,
        ...firestoreClassData,
      };

      const studentsSnapshot = await getDocs(collection(db, 'classes', classId, 'students'));
      const quizzesSnapshot = await getDocs(collection(db, `classes/${classId}/quizzes`));

      const studentsList = studentsSnapshot.docs.map((studentDoc) => ({
        id: studentDoc.id,
        ...(studentDoc.data() as any),
      }));

      const quizzesList = quizzesSnapshot.docs
        .map((quizDoc) => ({
          id: quizDoc.id,
          classId,
          ...quizDoc.data(),
        }))
        .sort(
          (a: any, b: any) =>
            (b.createdAt?.toMillis?.() || 0) - (a.createdAt?.toMillis?.() || 0)
        );

      setStudents(studentsList);
      setQuizzes(quizzesList);

      const actualStudentCount = studentsList.length;
      const actualQuizCount = quizzesList.length;

      const updates: any = {};
      if ((classObj.studentCount ?? 0) !== actualStudentCount) {
        updates.studentCount = actualStudentCount;
        classObj.studentCount = actualStudentCount;
      }

      if ((classObj.quizCount ?? 0) !== actualQuizCount) {
        updates.quizCount = actualQuizCount;
        classObj.quizCount = actualQuizCount;
      }

      if (Object.keys(updates).length > 0) {
        await updateDoc(classRef, updates);
      }

      setClassData(classObj);
    } catch (error) {
      console.error('Error fetching class details:', error);
    } finally {
      setLoading(false);
    }
  };

  const openRemoveDialog = (student: any) => {
    setStudentToRemove(student);
    setDialogType('student');
  };

  const closeRemoveDialog = () => {
    if (unrolling) return;
    setStudentToRemove(null);
    setDialogType(null);
  };

  const openDeleteQuizDialog = (quiz: any) => {
    setQuizToDelete(quiz);
    setDialogType('quiz');
  };

  const closeDeleteQuizDialog = () => {
    if (deletingQuiz) return;
    setQuizToDelete(null);
    setDialogType(null);
  };

  const handleConfirmUnenroll = async () => {
    if (!classId || !studentToRemove) return;

    const student = studentToRemove;
    setUnrolling(student.id);

    try {
      const rosterRef = collection(db, 'classes', classId, 'students');

      const email = String(student.email || student.studentEmail || '')
        .trim()
        .toLowerCase();

      const studentId = String(student.studentId || '').trim();

      await deleteDoc(doc(db, 'classes', classId, 'students', student.id));

      if (studentId) {
        const sameStudentIdSnap = await getDocs(
          query(rosterRef, where('studentId', '==', studentId))
        );

        for (const dupDoc of sameStudentIdSnap.docs) {
          await deleteDoc(dupDoc.ref);
        }
      }

      if (email) {
        const sameEmailSnap = await getDocs(
          query(rosterRef, where('email', '==', email))
        );

        for (const dupDoc of sameEmailSnap.docs) {
          await deleteDoc(dupDoc.ref);
        }
      }

      if (studentId) {
        await deleteDoc(doc(db, 'users', studentId, 'joinedClasses', classId));
      }

      const refreshedRosterSnap = await getDocs(collection(db, 'classes', classId, 'students'));

      const actualRemainingCount = refreshedRosterSnap.size;

      await updateDoc(doc(db, 'classes', classId), {
        studentCount: actualRemainingCount,
      });

      setStudentToRemove(null);
      setDialogType(null);
      await fetchClassDetails();
    } catch (error) {
      console.error('Error unenrolling student:', error);
    } finally {
      setUnrolling(null);
    }
  };

  const handleConfirmDeleteQuiz = async () => {
    if (!classId || !quizToDelete) return;

    setDeletingQuiz(quizToDelete.id);

    try {
      await deleteDoc(doc(db, `classes/${classId}/quizzes`, quizToDelete.id));

      await updateDoc(doc(db, 'classes', classId), {
        quizCount: increment(-1),
      });

      setQuizToDelete(null);
      setDialogType(null);
      await fetchClassDetails();
    } catch (error) {
      console.error('Error deleting quiz:', error);
    } finally {
      setDeletingQuiz(null);
    }
  };

  const handleToggleQuizStatus = async (quiz: any) => {
    if (!classId) return;

    const newStatus = quiz.status === 'published' ? 'closed' : 'published';
    setTogglingQuiz(quiz.id);

    try {
      await updateDoc(doc(db, `classes/${classId}/quizzes`, quiz.id), {
        status: newStatus,
      });

      setQuizzes((prev) =>
        prev.map((q) => (q.id === quiz.id ? { ...q, status: newStatus } : q))
      );
    } catch (error) {
      console.error('Error updating quiz status:', error);
    } finally {
      setTogglingQuiz(null);
    }
  };

  const filteredStudents = useMemo(() => {
    const q = studentSearchQuery.toLowerCase();

    return students.filter((s) => {
      const name = String(s.studentName || '').toLowerCase();
      const email = String(s.email || s.studentEmail || '').toLowerCase();
      return name.includes(q) || email.includes(q);
    });
  }, [students, studentSearchQuery]);

  const filteredQuizzes = useMemo(() => {
    const q = quizSearchQuery.toLowerCase();

    return quizzes.filter((quiz) => {
      const title = String(quiz.title || '').toLowerCase();
      const description = String(quiz.description || '').toLowerCase();
      return title.includes(q) || description.includes(q);
    });
  }, [quizzes, quizSearchQuery]);

  const isDark = theme === 'dark';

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
      <div className="space-y-8">
        <header className="space-y-4">
          <Link
            to="/classes"
            className={cn(
              'inline-flex items-center gap-2 text-sm font-semibold transition-colors',
              isDark ? 'text-slate-400 hover:text-violet-300' : 'text-gray-500 hover:text-indigo-600'
            )}
          >
            <ArrowLeft size={16} />
            Back to Classes
          </Link>

          <div className="flex flex-col gap-4 xl:flex-row xl:items-center xl:justify-between">
            <div>
              <h1
                className={cn(
                  'text-3xl font-bold tracking-tight',
                  isDark ? 'text-white' : 'text-gray-900'
                )}
              >
                {classData?.name}
              </h1>

              <div
                className={cn(
                  'mt-2 flex flex-wrap items-center gap-4 text-sm',
                  isDark ? 'text-slate-400' : 'text-gray-500'
                )}
              >
                <div className="flex items-center gap-1.5">
                  <Code
                    size={14}
                    className={cn(isDark ? 'text-violet-300' : 'text-indigo-600')}
                  />
                  Class Code:{' '}
                  <span
                    className={cn(
                      'font-mono font-bold',
                      isDark ? 'text-violet-300' : 'text-indigo-600'
                    )}
                  >
                    {classData?.code}
                  </span>
                </div>

                <div className="flex items-center gap-1.5">
                  <Calendar size={14} />
                  Created{' '}
                  {classData?.createdAt
                    ? format(classData.createdAt.toDate(), 'MMM d, yyyy')
                    : '—'}
                </div>
              </div>
            </div>

            <div className="flex items-center gap-3">
              <Link
                to={`/quizzes/new?classId=${classId}`}
                className={cn(
                  'flex items-center justify-center gap-2 rounded-xl px-6 py-3 text-sm font-bold transition-all',
                  isDark
                    ? 'bg-violet-600 text-white shadow-lg shadow-violet-950/30 hover:bg-violet-500'
                    : 'bg-indigo-600 text-white shadow-lg shadow-indigo-200 hover:bg-indigo-700'
                )}
              >
                <BookOpen size={18} />
                Create Quiz
              </Link>
            </div>
          </div>
        </header>

        <div className="grid grid-cols-1 gap-8 xl:grid-cols-[minmax(0,1fr)_340px]">
          <div className="space-y-8">
            <section className="space-y-5">
              <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
                <h2
                  className={cn(
                    'text-xl font-bold',
                    isDark ? 'text-white' : 'text-gray-900'
                  )}
                >
                  Quizzes in This Class ({quizzes.length})
                </h2>

                <div className="relative w-full sm:w-72">
                  <div
                    className={cn(
                      'pointer-events-none absolute inset-y-0 left-0 flex items-center pl-3',
                      isDark ? 'text-slate-500' : 'text-gray-400'
                    )}
                  >
                    <Search size={16} />
                  </div>
                  <input
                    type="text"
                    placeholder="Search quizzes..."
                    value={quizSearchQuery}
                    onChange={(e) => setQuizSearchQuery(e.target.value)}
                    className={cn(
                      'w-full rounded-xl py-2 pl-10 pr-4 text-sm transition-all focus:outline-none',
                      isDark
                        ? 'border border-white/10 bg-white/5 text-white placeholder:text-slate-500 focus:border-violet-400/50 focus:bg-white/10'
                        : 'border border-gray-100 bg-white shadow-sm focus:border-indigo-600'
                    )}
                  />
                </div>
              </div>

              {filteredQuizzes.length > 0 ? (
                <div className="grid grid-cols-1 gap-5">
                  {filteredQuizzes.map((quiz, i) => (
                    <motion.div
                      key={quiz.id}
                      initial={{ opacity: 0, x: -20 }}
                      animate={{ opacity: 1, x: 0 }}
                      transition={{ delay: i * 0.04 }}
                      className={cn(
                        'group flex flex-col gap-5 rounded-3xl p-6 lg:flex-row lg:items-center lg:justify-between',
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
                            <h3
                              className={cn(
                                'text-xl font-bold',
                                isDark ? 'text-white' : 'text-gray-900'
                              )}
                            >
                              {quiz.title}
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

                          <div
                            className={cn(
                              'mt-1 flex flex-wrap items-center gap-x-4 gap-y-1 text-sm',
                              isDark ? 'text-slate-400' : 'text-gray-500'
                            )}
                          >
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
                              {quiz.createdAt
                                ? format(quiz.createdAt.toDate(), 'MMM d, yyyy')
                                : '—'}
                            </div>
                          </div>

                          {quiz.description ? (
                            <p
                              className={cn(
                                'mt-2 line-clamp-2 text-sm',
                                isDark ? 'text-slate-400' : 'text-gray-500'
                              )}
                            >
                              {quiz.description}
                            </p>
                          ) : null}
                        </div>
                      </div>

                      <div className="flex flex-wrap items-center gap-3">
                        <button
                          onClick={() => handleToggleQuizStatus(quiz)}
                          disabled={togglingQuiz === quiz.id}
                          className={cn(
                            'flex items-center gap-2 rounded-xl px-4 py-2.5 text-sm font-bold transition-all',
                            quiz.status === 'published'
                              ? isDark
                                ? 'bg-amber-500/10 text-amber-300 hover:bg-amber-500/15'
                                : 'bg-amber-50 text-amber-600 hover:bg-amber-100'
                              : isDark
                              ? 'bg-emerald-500/10 text-emerald-300 hover:bg-emerald-500/15'
                              : 'bg-emerald-50 text-emerald-600 hover:bg-emerald-100',
                            togglingQuiz === quiz.id ? 'opacity-60' : ''
                          )}
                        >
                          {togglingQuiz === quiz.id ? (
                            <Loader2 size={16} className="animate-spin" />
                          ) : null}
                          {quiz.status === 'published' ? 'Close Quiz' : 'Publish Quiz'}
                        </button>

                        <Link
                          to={`/quizzes/edit/${quiz.id}?classId=${classId}`}
                          className={cn(
                            'flex h-10 w-10 items-center justify-center rounded-xl transition-all',
                            isDark
                              ? 'bg-white/5 text-slate-300 hover:bg-violet-500/15 hover:text-violet-300'
                              : 'bg-gray-50 text-gray-600 hover:bg-indigo-50 hover:text-indigo-600'
                          )}
                          title="Edit quiz"
                        >
                          <Edit2 size={18} />
                        </Link>

                        <button
                          onClick={() => openDeleteQuizDialog(quiz)}
                          className={cn(
                            'flex h-10 w-10 items-center justify-center rounded-xl transition-all',
                            isDark
                              ? 'bg-white/5 text-slate-500 hover:bg-red-500/10 hover:text-red-300'
                              : 'bg-gray-50 text-gray-400 hover:bg-red-50 hover:text-red-600'
                          )}
                          title="Delete quiz"
                        >
                          <Trash2 size={18} />
                        </button>
                      </div>
                    </motion.div>
                  ))}
                </div>
              ) : (
                <div
                  className={cn(
                    'flex flex-col items-center justify-center rounded-3xl py-16 text-center',
                    isDark
                      ? 'border border-white/10 bg-white/5'
                      : 'border border-gray-100 bg-white'
                  )}
                >
                  <div
                    className={cn(
                      'mb-4 rounded-full p-4',
                      isDark ? 'bg-white/5 text-slate-500' : 'bg-gray-50 text-gray-400'
                    )}
                  >
                    <BookOpen size={32} />
                  </div>
                  <p
                    className={cn(
                      'text-sm font-medium',
                      isDark ? 'text-slate-300' : 'text-gray-500'
                    )}
                  >
                    {quizSearchQuery
                      ? 'No quizzes matched your search.'
                      : 'No quizzes in this class yet.'}
                  </p>
                  <p
                    className={cn(
                      'mt-1 text-xs',
                      isDark ? 'text-slate-500' : 'text-gray-400'
                    )}
                  >
                    Create a quiz to start assigning activities to this class.
                  </p>
                </div>
              )}
            </section>

            <section className="space-y-5">
              <div className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
                <h2
                  className={cn(
                    'text-xl font-bold',
                    isDark ? 'text-white' : 'text-gray-900'
                  )}
                >
                  Enrolled Students ({students.length})
                </h2>

                <div className="relative w-full sm:w-72">
                  <div
                    className={cn(
                      'pointer-events-none absolute inset-y-0 left-0 flex items-center pl-3',
                      isDark ? 'text-slate-500' : 'text-gray-400'
                    )}
                  >
                    <Search size={16} />
                  </div>
                  <input
                    type="text"
                    placeholder="Search students..."
                    value={studentSearchQuery}
                    onChange={(e) => setStudentSearchQuery(e.target.value)}
                    className={cn(
                      'w-full rounded-xl py-2 pl-10 pr-4 text-sm transition-all focus:outline-none',
                      isDark
                        ? 'border border-white/10 bg-white/5 text-white placeholder:text-slate-500 focus:border-violet-400/50 focus:bg-white/10'
                        : 'border border-gray-100 bg-white shadow-sm focus:border-indigo-600'
                    )}
                  />
                </div>
              </div>

              <div
                className={cn(
                  'overflow-hidden rounded-3xl',
                  isDark
                    ? 'border border-white/10 bg-white/5 shadow-xl shadow-black/20'
                    : 'border border-gray-100 bg-white shadow-sm'
                )}
              >
                {filteredStudents.length > 0 ? (
                  <div className="overflow-x-auto">
                    <table className="w-full min-w-[720px] text-left">
                      <thead>
                        <tr
                          className={cn(
                            isDark
                              ? 'border-b border-white/10 bg-white/[0.03]'
                              : 'border-b border-gray-50 bg-gray-50/50'
                          )}
                        >
                          <th
                            className={cn(
                              'px-6 py-4 text-xs font-bold uppercase tracking-wider',
                              isDark ? 'text-slate-400' : 'text-gray-500'
                            )}
                          >
                            Student Name
                          </th>
                          <th
                            className={cn(
                              'px-6 py-4 text-xs font-bold uppercase tracking-wider',
                              isDark ? 'text-slate-400' : 'text-gray-500'
                            )}
                          >
                            Email
                          </th>
                          <th
                            className={cn(
                              'px-6 py-4 text-xs font-bold uppercase tracking-wider',
                              isDark ? 'text-slate-400' : 'text-gray-500'
                            )}
                          >
                            Joined Date
                          </th>
                          <th
                            className={cn(
                              'px-6 py-4 text-right text-xs font-bold uppercase tracking-wider',
                              isDark ? 'text-slate-400' : 'text-gray-500'
                            )}
                          >
                            Actions
                          </th>
                        </tr>
                      </thead>

                      <tbody
                        className={cn(
                          isDark ? 'divide-y divide-white/10' : 'divide-y divide-gray-50'
                        )}
                      >
                        {filteredStudents.map((student) => {
                          const email = student.email || student.studentEmail || '';

                          return (
                            <tr
                              key={student.id}
                              className={cn(
                                'group transition-colors',
                                isDark ? 'hover:bg-white/[0.04]' : 'hover:bg-gray-50/50'
                              )}
                            >
                              <td className="px-6 py-4">
                                <div className="flex items-center gap-3">
                                  <div
                                    className={cn(
                                      'flex h-8 w-8 items-center justify-center rounded-full text-xs font-bold',
                                      isDark
                                        ? 'bg-violet-500/15 text-violet-300'
                                        : 'bg-indigo-50 text-indigo-600'
                                    )}
                                  >
                                    {String(student.studentName || 'S').charAt(0)}
                                  </div>
                                  <span
                                    className={cn(
                                      'font-medium',
                                      isDark ? 'text-white' : 'text-gray-900'
                                    )}
                                  >
                                    {student.studentName || 'Student'}
                                  </span>
                                </div>
                              </td>

                              <td
                                className={cn(
                                  'px-6 py-4 text-sm',
                                  isDark ? 'text-slate-400' : 'text-gray-500'
                                )}
                              >
                                <div className="flex items-center gap-2">
                                  <Mail
                                    size={14}
                                    className={cn(
                                      isDark ? 'text-slate-500' : 'text-gray-400'
                                    )}
                                  />
                                  {email || 'No email'}
                                </div>
                              </td>

                              <td
                                className={cn(
                                  'px-6 py-4 text-sm',
                                  isDark ? 'text-slate-400' : 'text-gray-500'
                                )}
                              >
                                {student.joinedAt
                                  ? format(student.joinedAt.toDate(), 'MMM d, yyyy')
                                  : '—'}
                              </td>

                              <td className="px-6 py-4 text-right">
                                <button
                                  onClick={() => openRemoveDialog(student)}
                                  disabled={unrolling === student.id}
                                  className={cn(
                                    'inline-flex items-center gap-2 rounded-lg px-3 py-1.5 text-xs font-bold transition-colors',
                                    isDark
                                      ? 'text-red-300 hover:bg-red-500/10'
                                      : 'text-red-600 hover:bg-red-50'
                                  )}
                                >
                                  {unrolling === student.id ? (
                                    <Loader2 size={14} className="animate-spin" />
                                  ) : (
                                    <>
                                      <UserMinus size={14} />
                                      Remove
                                    </>
                                  )}
                                </button>
                              </td>
                            </tr>
                          );
                        })}
                      </tbody>
                    </table>
                  </div>
                ) : (
                  <div className="flex flex-col items-center justify-center py-16 text-center">
                    <div
                      className={cn(
                        'mb-4 rounded-full p-4',
                        isDark ? 'bg-white/5 text-slate-500' : 'bg-gray-50 text-gray-400'
                      )}
                    >
                      <Users size={32} />
                    </div>
                    <p
                      className={cn(
                        'text-sm font-medium',
                        isDark ? 'text-slate-300' : 'text-gray-500'
                      )}
                    >
                      {studentSearchQuery
                        ? 'No students matched your search.'
                        : 'No students enrolled in this class yet.'}
                    </p>
                    <p
                      className={cn(
                        'mt-1 text-xs',
                        isDark ? 'text-slate-500' : 'text-gray-400'
                      )}
                    >
                      Share the class code{' '}
                      <span
                        className={cn(
                          'font-mono font-bold',
                          isDark ? 'text-violet-300' : 'text-indigo-600'
                        )}
                      >
                        {classData?.code}
                      </span>{' '}
                      with your students.
                    </p>
                  </div>
                )}
              </div>
            </section>
          </div>

          <aside className="space-y-6">
            <h2
              className={cn(
                'text-xl font-bold',
                isDark ? 'text-white' : 'text-gray-900'
              )}
            >
              Class Overview
            </h2>

            <div
              className={cn(
                'space-y-6 rounded-3xl p-6',
                isDark
                  ? 'border border-white/10 bg-white/5 shadow-xl shadow-black/20'
                  : 'border border-gray-100 bg-white shadow-sm'
              )}
            >
              <div className="flex items-center justify-between">
                <div className="flex items-center gap-3">
                  <div
                    className={cn(
                      'flex h-10 w-10 items-center justify-center rounded-xl',
                      isDark ? 'bg-blue-500/15 text-blue-300' : 'bg-blue-50 text-blue-600'
                    )}
                  >
                    <Users size={20} />
                  </div>
                  <div>
                    <p
                      className={cn(
                        'text-xs font-medium uppercase tracking-wider',
                        isDark ? 'text-slate-400' : 'text-gray-500'
                      )}
                    >
                      Total Students
                    </p>
                    <p
                      className={cn(
                        'text-xl font-bold',
                        isDark ? 'text-white' : 'text-gray-900'
                      )}
                    >
                      {classData?.studentCount || 0}
                    </p>
                  </div>
                </div>
              </div>

              <div className="flex items-center justify-between">
                <div className="flex items-center gap-3">
                  <div
                    className={cn(
                      'flex h-10 w-10 items-center justify-center rounded-xl',
                      isDark ? 'bg-violet-500/15 text-violet-300' : 'bg-indigo-50 text-indigo-600'
                    )}
                  >
                    <BookOpen size={20} />
                  </div>
                  <div>
                    <p
                      className={cn(
                        'text-xs font-medium uppercase tracking-wider',
                        isDark ? 'text-slate-400' : 'text-gray-500'
                      )}
                    >
                      Total Quizzes
                    </p>
                    <p
                      className={cn(
                        'text-xl font-bold',
                        isDark ? 'text-white' : 'text-gray-900'
                      )}
                    >
                      {classData?.quizCount || 0}
                    </p>
                  </div>
                </div>
              </div>

              <div
                className={cn(
                  'pt-6',
                  isDark ? 'border-t border-white/10' : 'border-t border-gray-50'
                )}
              >
                <div
                  className={cn(
                    'flex items-start gap-3 rounded-2xl p-4',
                    isDark ? 'bg-amber-500/10 text-amber-300' : 'bg-amber-50 text-amber-800'
                  )}
                >
                  <AlertCircle size={20} className="shrink-0" />
                  <div className="space-y-1 text-xs">
                    <p className="font-bold">Important Note</p>
                    <p>
                      Removing a student will permanently delete their enrollment
                      record for this class. They will no longer see quizzes for
                      this class in their mobile app.
                    </p>
                  </div>
                </div>
              </div>
            </div>
          </aside>
        </div>
      </div>

      <AnimatePresence>
        {dialogType === 'student' && studentToRemove && (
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
              onClick={closeRemoveDialog}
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
                  <h3
                    className={cn(
                      'text-xl font-bold',
                      isDark ? 'text-white' : 'text-gray-900'
                    )}
                  >
                    Remove Student?
                  </h3>

                  <p
                    className={cn(
                      'mt-3 text-sm leading-6',
                      isDark ? 'text-slate-300' : 'text-gray-600'
                    )}
                  >
                    Are you sure you want to remove
                    <span
                      className={cn(
                        'font-semibold',
                        isDark ? 'text-violet-300' : 'text-indigo-600'
                      )}
                    >
                      {' '}
                      "{studentToRemove.studentName || 'this student'}"
                    </span>{' '}
                    from this class?
                  </p>

                  <p
                    className={cn(
                      'mt-2 text-xs',
                      isDark ? 'text-slate-500' : 'text-gray-500'
                    )}
                  >
                    They will lose access to all quizzes in this class. This action
                    cannot be undone.
                  </p>
                </div>
              </div>

              <div className="mt-6 flex justify-end gap-3">
                <button
                  type="button"
                  onClick={closeRemoveDialog}
                  disabled={!!unrolling}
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
                  onClick={handleConfirmUnenroll}
                  disabled={!!unrolling}
                  className="rounded-xl bg-red-600 px-4 py-2 text-sm font-semibold text-white transition hover:bg-red-700 disabled:opacity-60"
                >
                  {unrolling ? 'Removing...' : 'Yes, Remove'}
                </button>
              </div>
            </motion.div>
          </motion.div>
        )}

        {dialogType === 'quiz' && quizToDelete && (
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
              onClick={closeDeleteQuizDialog}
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
                  <h3
                    className={cn(
                      'text-xl font-bold',
                      isDark ? 'text-white' : 'text-gray-900'
                    )}
                  >
                    Delete Quiz?
                  </h3>

                  <p
                    className={cn(
                      'mt-3 text-sm leading-6',
                      isDark ? 'text-slate-300' : 'text-gray-600'
                    )}
                  >
                    Are you sure you want to delete
                    <span
                      className={cn(
                        'font-semibold',
                        isDark ? 'text-violet-300' : 'text-indigo-600'
                      )}
                    >
                      {' '}
                      "{quizToDelete.title || 'Untitled Quiz'}"
                    </span>
                    ?
                  </p>

                  <p
                    className={cn(
                      'mt-2 text-xs',
                      isDark ? 'text-slate-500' : 'text-gray-500'
                    )}
                  >
                    This quiz will be removed from this class. This action cannot be undone.
                  </p>
                </div>
              </div>

              <div className="mt-6 flex justify-end gap-3">
                <button
                  type="button"
                  onClick={closeDeleteQuizDialog}
                  disabled={!!deletingQuiz}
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
                  disabled={!!deletingQuiz}
                  className="rounded-xl bg-red-600 px-4 py-2 text-sm font-semibold text-white transition hover:bg-red-700 disabled:opacity-60"
                >
                  {deletingQuiz ? 'Deleting...' : 'Yes, Delete'}
                </button>
              </div>
            </motion.div>
          </motion.div>
        )}
      </AnimatePresence>
    </>
  );
}