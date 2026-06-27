import { useEffect, useState, type FormEvent } from 'react';
import {
  collection,
  query,
  where,
  getDocs,
  addDoc,
  deleteDoc,
  doc,
  updateDoc,
  serverTimestamp,
} from 'firebase/firestore';
import { onAuthStateChanged, type User } from 'firebase/auth';
import { db, auth } from '../firebase';
import {
  GraduationCap,
  Plus,
  Search,
  Trash2,
  ChevronRight,
  Code,
  Users,
  BookOpen,
  X,
  Loader2,
  AlertTriangle,
} from 'lucide-react';
import { motion, AnimatePresence } from 'motion/react';
import { Link } from 'react-router-dom';
import { cn } from '../lib/utils';

type ThemeMode = 'light' | 'dark';

export default function Classes() {
  const [classes, setClasses] = useState<any[]>([]);
  const [loading, setLoading] = useState(true);
  const [isModalOpen, setIsModalOpen] = useState(false);
  const [newClassName, setNewClassName] = useState('');
  const [creating, setCreating] = useState(false);
  const [searchQuery, setSearchQuery] = useState('');
  const [theme, setTheme] = useState<ThemeMode>('dark');

  const [classToDelete, setClassToDelete] = useState<any | null>(null);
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

  const fetchClasses = async (user: User) => {
    setLoading(true);

    try {
      const q = query(
        collection(db, 'classes'),
        where('instructorId', '==', user.uid)
      );

      const snapshot = await getDocs(q);

      const classesList: any[] = await Promise.all(
        snapshot.docs.map(async (classDoc) => {
          const classData = classDoc.data() as Record<string, any>;
          const classId = classDoc.id;

          const studentsSnapshot = await getDocs(
            collection(db, 'classes', classId, 'students')
          );

          const quizzesSnapshot = await getDocs(
            collection(db, 'classes', classId, 'quizzes')
          );

          const actualStudentCount = studentsSnapshot.size;
          const actualQuizCount = quizzesSnapshot.size;

          if (
            (classData.studentCount ?? 0) !== actualStudentCount ||
            (classData.quizCount ?? 0) !== actualQuizCount
          ) {
            await updateDoc(doc(db, 'classes', classId), {
              studentCount: actualStudentCount,
              quizCount: actualQuizCount,
            });
          }

          return {
            id: classId,
            ...classData,
            studentCount: actualStudentCount,
            quizCount: actualQuizCount,
          };
        })
      );

      setClasses(
        classesList.sort((a: any, b: any) => {
          const aTime = a.createdAt?.toMillis?.() || 0;
          const bTime = b.createdAt?.toMillis?.() || 0;
          return bTime - aTime;
        })
      );
    } catch (error) {
      console.error('Error fetching classes:', error);
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    const unsubscribe = onAuthStateChanged(auth, async (user) => {
      if (!user) {
        setClasses([]);
        setLoading(false);
        return;
      }

      await fetchClasses(user);
    });

    return () => unsubscribe();
  }, []);

  const generateClassCode = () => {
    const chars = 'ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789';
    let code = '';
    for (let i = 0; i < 6; i++) {
      code += chars.charAt(Math.floor(Math.random() * chars.length));
    }
    return code;
  };

  const handleCreateClass = async (e: FormEvent) => {
    e.preventDefault();
    if (!newClassName.trim() || !auth.currentUser) return;

    setCreating(true);

    try {
      const classCode = generateClassCode();

      const newClass = {
        name: newClassName.trim(),
        code: classCode,
        instructorId: auth.currentUser.uid,
        createdAt: serverTimestamp(),
        studentCount: 0,
        quizCount: 0,
      };

      await addDoc(collection(db, 'classes'), newClass);

      setNewClassName('');
      setIsModalOpen(false);

      if (auth.currentUser) {
        await fetchClasses(auth.currentUser);
      }
    } catch (error) {
      console.error('Error creating class:', error);
    } finally {
      setCreating(false);
    }
  };

  const openDeleteDialog = (classItem: any) => {
    setClassToDelete(classItem);
  };

  const closeDeleteDialog = () => {
    if (deleting) return;
    setClassToDelete(null);
  };

  const handleConfirmDelete = async () => {
    if (!classToDelete) return;

    try {
      setDeleting(true);
      await deleteDoc(doc(db, 'classes', classToDelete.id));
      setClassToDelete(null);

      if (auth.currentUser) {
        await fetchClasses(auth.currentUser);
      }
    } catch (error) {
      console.error('Error deleting class:', error);
    } finally {
      setDeleting(false);
    }
  };

  const filteredClasses = classes.filter(
    (c) =>
      String(c.name || '').toLowerCase().includes(searchQuery.toLowerCase()) ||
      String(c.code || '').toLowerCase().includes(searchQuery.toLowerCase())
  );

  const isDark = theme === 'dark';

  return (
    <>
      <div className="space-y-8">
        <header className="flex flex-col gap-4 sm:flex-row sm:items-center sm:justify-between">
          <div>
            <h1 className={cn('text-3xl font-bold tracking-tight', isDark ? 'text-white' : 'text-gray-900')}>
              My Classes
            </h1>
            <p className={cn('mt-1', isDark ? 'text-slate-400' : 'text-gray-500')}>
              Manage your courses and student enrollments.
            </p>
          </div>

          <button
            onClick={() => setIsModalOpen(true)}
            className={cn(
              'flex items-center justify-center gap-2 rounded-xl px-6 py-3 text-sm font-bold transition-all',
              isDark
                ? 'bg-violet-600 text-white shadow-lg shadow-violet-950/30 hover:bg-violet-500'
                : 'bg-indigo-600 text-white shadow-lg shadow-indigo-200 hover:bg-indigo-700'
            )}
          >
            <Plus size={20} />
            Create Class
          </button>
        </header>

        <div className="relative">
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
            placeholder="Search by class name or code..."
            value={searchQuery}
            onChange={(e) => setSearchQuery(e.target.value)}
            className={cn(
              'w-full rounded-2xl py-4 pl-12 pr-4 text-sm transition-all focus:outline-none',
              isDark
                ? 'border border-white/10 bg-white/5 text-white placeholder:text-slate-500 focus:border-violet-400/50 focus:bg-white/10'
                : 'border border-gray-100 bg-white text-gray-900 shadow-sm focus:border-indigo-600 focus:ring-4 focus:ring-indigo-50'
            )}
          />
        </div>

        {loading ? (
          <div className="flex h-64 items-center justify-center">
            <Loader2
              className={cn('animate-spin', isDark ? 'text-violet-300' : 'text-indigo-600')}
              size={32}
            />
          </div>
        ) : filteredClasses.length > 0 ? (
          <div className="grid grid-cols-1 gap-6 md:grid-cols-2 lg:grid-cols-3">
            {filteredClasses.map((c, i) => (
              <motion.div
                key={c.id}
                initial={{ opacity: 0, y: 20 }}
                animate={{ opacity: 1, y: 0 }}
                transition={{ delay: i * 0.05 }}
                className={cn(
                  'group relative flex flex-col rounded-3xl p-6 transition-all',
                  isDark
                    ? 'border border-white/10 bg-white/5 shadow-xl shadow-black/20 hover:bg-white/[0.07]'
                    : 'border border-gray-100 bg-white shadow-sm hover:shadow-md'
                )}
              >
                <div className="mb-4 flex items-start justify-between">
                  <div
                    className={cn(
                      'flex h-12 w-12 items-center justify-center rounded-2xl',
                      isDark ? 'bg-violet-500/15 text-violet-300' : 'bg-indigo-50 text-indigo-600'
                    )}
                  >
                    <GraduationCap size={24} />
                  </div>

                  <div className="flex items-center gap-2">
                    <button
                      onClick={() => openDeleteDialog(c)}
                      className={cn(
                        'p-2 transition-colors',
                        isDark
                          ? 'text-slate-500 hover:text-red-300'
                          : 'text-gray-400 hover:text-red-600'
                      )}
                    >
                      <Trash2 size={18} />
                    </button>
                  </div>
                </div>

                <div className="flex-1">
                  <h3
                    className={cn(
                      'text-xl font-bold transition-colors',
                      isDark
                        ? 'text-white group-hover:text-violet-300'
                        : 'text-gray-900 group-hover:text-indigo-600'
                    )}
                  >
                    {c.name}
                  </h3>
                  <div className={cn('mt-2 flex items-center gap-2 text-sm', isDark ? 'text-slate-400' : 'text-gray-500')}>
                    <Code size={14} />
                    <span
                      className={cn(
                        'font-mono font-bold',
                        isDark ? 'text-violet-300' : 'text-indigo-600'
                      )}
                    >
                      {c.code}
                    </span>
                  </div>
                </div>

                <div
                  className={cn(
                    'mt-6 grid grid-cols-2 gap-4 pt-6',
                    isDark ? 'border-t border-white/10' : 'border-t border-gray-50'
                  )}
                >
                  <div className={cn('flex items-center gap-2 text-sm', isDark ? 'text-slate-400' : 'text-gray-500')}>
                    <Users size={16} className={cn(isDark ? 'text-slate-500' : 'text-gray-400')} />
                    <span className={cn('font-semibold', isDark ? 'text-white' : 'text-gray-900')}>
                      {c.studentCount || 0}
                    </span>{' '}
                    Students
                  </div>

                  <div className={cn('flex items-center gap-2 text-sm', isDark ? 'text-slate-400' : 'text-gray-500')}>
                    <BookOpen size={16} className={cn(isDark ? 'text-slate-500' : 'text-gray-400')} />
                    <span className={cn('font-semibold', isDark ? 'text-white' : 'text-gray-900')}>
                      {c.quizCount || 0}
                    </span>{' '}
                    Quizzes
                  </div>
                </div>

                <Link
                  to={`/classes/${c.id}`}
                  className={cn(
                    'mt-6 flex items-center justify-center gap-2 rounded-xl py-3 text-sm font-bold transition-all',
                    isDark
                      ? 'bg-white/5 text-white hover:bg-violet-600 hover:text-white'
                      : 'bg-gray-50 text-gray-900 hover:bg-indigo-600 hover:text-white'
                  )}
                >
                  View Details
                  <ChevronRight size={16} />
                </Link>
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
              <GraduationCap size={48} />
            </div>
            <h3 className={cn('text-xl font-bold', isDark ? 'text-white' : 'text-gray-900')}>
              No classes found
            </h3>
            <p className={cn('mt-2', isDark ? 'text-slate-400' : 'text-gray-500')}>
              Start by creating your first class to manage students and quizzes.
            </p>
            <button
              onClick={() => setIsModalOpen(true)}
              className={cn(
                'mt-8 rounded-xl px-8 py-3 text-sm font-bold transition-all',
                isDark
                  ? 'bg-violet-600 text-white shadow-lg shadow-violet-950/30 hover:bg-violet-500'
                  : 'bg-indigo-600 text-white shadow-lg shadow-indigo-200 hover:bg-indigo-700'
              )}
            >
              Create Class
            </button>
          </div>
        )}

        <AnimatePresence>
          {isModalOpen && (
            <div className="fixed inset-0 z-[60] flex items-center justify-center p-4">
              <motion.div
                initial={{ opacity: 0 }}
                animate={{ opacity: 1 }}
                exit={{ opacity: 0 }}
                onClick={() => setIsModalOpen(false)}
                className={cn(
                  'absolute inset-0 backdrop-blur-sm',
                  isDark ? 'bg-black/60' : 'bg-gray-900/40'
                )}
              />
              <motion.div
                initial={{ opacity: 0, scale: 0.95, y: 20 }}
                animate={{ opacity: 1, scale: 1, y: 0 }}
                exit={{ opacity: 0, scale: 0.95, y: 20 }}
                className={cn(
                  'relative w-full max-w-md rounded-3xl p-8 shadow-2xl',
                  isDark
                    ? 'border border-white/10 bg-slate-900'
                    : 'bg-white'
                )}
              >
                <div className="mb-6 flex items-center justify-between">
                  <h2 className={cn('text-2xl font-bold', isDark ? 'text-white' : 'text-gray-900')}>
                    Create New Class
                  </h2>
                  <button
                    onClick={() => setIsModalOpen(false)}
                    className={cn(
                      'rounded-full p-2 transition',
                      isDark
                        ? 'text-slate-400 hover:bg-white/10 hover:text-white'
                        : 'text-gray-400 hover:bg-gray-100'
                    )}
                  >
                    <X size={20} />
                  </button>
                </div>

                <form onSubmit={handleCreateClass} className="space-y-6">
                  <div>
                    <label
                      className={cn(
                        'mb-1.5 block text-sm font-semibold',
                        isDark ? 'text-slate-300' : 'text-gray-700'
                      )}
                    >
                      Class Name
                    </label>
                    <input
                      type="text"
                      required
                      autoFocus
                      value={newClassName}
                      onChange={(e) => setNewClassName(e.target.value)}
                      className={cn(
                        'w-full rounded-xl py-3 px-4 text-sm transition-all focus:outline-none',
                        isDark
                          ? 'border border-white/10 bg-white/5 text-white placeholder:text-slate-500 focus:border-violet-400/50 focus:bg-white/10'
                          : 'border border-gray-200 bg-gray-50 focus:border-indigo-600 focus:bg-white focus:ring-4 focus:ring-indigo-50'
                      )}
                      placeholder="e.g. Anatomy 101 - Section A"
                    />
                  </div>

                  <div
                    className={cn(
                      'rounded-2xl p-4',
                      isDark ? 'bg-violet-500/10' : 'bg-indigo-50'
                    )}
                  >
                    <div
                      className={cn(
                        'flex items-center gap-3',
                        isDark ? 'text-violet-300' : 'text-indigo-700'
                      )}
                    >
                      <Code size={20} />
                      <p className="text-sm font-medium">
                        A unique class code will be generated automatically for your
                        students to join.
                      </p>
                    </div>
                  </div>

                  <button
                    type="submit"
                    disabled={creating}
                    className={cn(
                      'flex w-full items-center justify-center gap-2 rounded-xl py-3.5 text-sm font-bold transition-all disabled:opacity-70',
                      isDark
                        ? 'bg-violet-600 text-white hover:bg-violet-500'
                        : 'bg-indigo-600 text-white shadow-lg shadow-indigo-200 hover:bg-indigo-700'
                    )}
                  >
                    {creating ? (
                      <Loader2 className="animate-spin" size={20} />
                    ) : (
                      'Create Class'
                    )}
                  </button>
                </form>
              </motion.div>
            </div>
          )}
        </AnimatePresence>
      </div>

      <AnimatePresence>
        {classToDelete && (
          <motion.div
            initial={{ opacity: 0 }}
            animate={{ opacity: 1 }}
            exit={{ opacity: 0 }}
            className="fixed inset-0 z-[70] flex items-center justify-center px-4 backdrop-blur-sm"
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
                    Delete Class?
                  </h3>

                  <p className={cn('mt-3 text-sm leading-6', isDark ? 'text-slate-300' : 'text-gray-600')}>
                    Are you sure you want to delete
                    <span className={cn('font-semibold', isDark ? 'text-violet-300' : 'text-indigo-600')}>
                      {' '}"{classToDelete.name}"
                    </span>
                    ? All associated data will be lost.
                  </p>

                  <p className={cn('mt-2 text-xs', isDark ? 'text-slate-500' : 'text-gray-500')}>
                    This action cannot be undone.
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
                  onClick={handleConfirmDelete}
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