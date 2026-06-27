import { Link, useLocation, useNavigate, Outlet } from 'react-router-dom';
import { signOut } from 'firebase/auth';
import { auth, db } from '../firebase';
import { doc, getDoc } from 'firebase/firestore';
import {
  LayoutDashboard,
  BookOpen,
  FileText,
  GraduationCap,
  LogOut,
  User as UserIcon,
  AlertTriangle,
  PanelLeftClose,
  PanelLeftOpen,
  Sun,
  Moon,
} from 'lucide-react';
import { useEffect, useState } from 'react';
import { cn } from '../lib/utils';
import { motion, AnimatePresence } from 'motion/react';

const navItems = [
  { name: 'Dashboard', icon: LayoutDashboard, path: '/dashboard' },
  { name: 'Classes', icon: GraduationCap, path: '/classes' },
  { name: 'Quizzes', icon: BookOpen, path: '/quizzes' },
  { name: 'Submissions', icon: FileText, path: '/submissions' },
];

type ThemeMode = 'light' | 'dark';

type UserProfile = {
  firstName?: string;
  lastName?: string;
};

export default function Layout() {
  const [isSidebarOpen, setIsSidebarOpen] = useState(true);
  const [showLogoutConfirm, setShowLogoutConfirm] = useState(false);
  const [loggingOut, setLoggingOut] = useState(false);
  const [theme, setTheme] = useState<ThemeMode>('dark');
  const [userProfile, setUserProfile] = useState<UserProfile | null>(null);

  const location = useLocation();
  const navigate = useNavigate();

  useEffect(() => {
    const savedTheme = localStorage.getItem('anatomy-trainer-theme') as ThemeMode | null;
    if (savedTheme === 'light' || savedTheme === 'dark') {
      setTheme(savedTheme);
    } else {
      localStorage.setItem('anatomy-trainer-theme', 'dark');
    }
  }, []);

  useEffect(() => {
    localStorage.setItem('anatomy-trainer-theme', theme);
    document.documentElement.setAttribute('data-theme', theme);
  }, [theme]);

  useEffect(() => {
    const fetchUserProfile = async () => {
      try {
        const currentUser = auth.currentUser;
        if (!currentUser) return;

        const userRef = doc(db, 'users', currentUser.uid);
        const userSnap = await getDoc(userRef);

        if (userSnap.exists()) {
          setUserProfile(userSnap.data() as UserProfile);
        }
      } catch (error) {
        console.error('Error fetching user profile:', error);
      }
    };

    fetchUserProfile();
  }, []);

  const isDark = theme === 'dark';

  const handleLogoutClick = () => {
    setShowLogoutConfirm(true);
  };

  const handleCancelLogout = () => {
    if (loggingOut) return;
    setShowLogoutConfirm(false);
  };

  const handleConfirmLogout = async () => {
    try {
      setLoggingOut(true);
      await signOut(auth);
      setShowLogoutConfirm(false);
      navigate('/login', { replace: true });
    } catch (error) {
      console.error('Logout error:', error);
    } finally {
      setLoggingOut(false);
    }
  };

  const toggleTheme = () => {
    setTheme((prev) => (prev === 'dark' ? 'light' : 'dark'));
  };

  const capitalizeFirstLetter = (value?: string) => {
    if (!value) return '';
    const trimmed = value.trim();
    if (!trimmed) return '';
    return trimmed.charAt(0).toUpperCase() + trimmed.slice(1);
  };

  const displayName =
    `${capitalizeFirstLetter(userProfile?.firstName)} ${capitalizeFirstLetter(userProfile?.lastName)}`.trim() ||
    'Instructor Account';

  return (
    <div
      className={cn(
        'flex h-screen font-sans transition-colors duration-300',
        isDark ? 'bg-slate-950 text-slate-100' : 'bg-gray-50 text-gray-900'
      )}
    >
      <aside
        className={cn(
          'fixed inset-y-0 left-0 z-50 flex flex-col border-r shadow-sm transition-all duration-300 ease-in-out',
          isSidebarOpen ? 'w-64' : 'w-20',
          isDark
            ? 'border-white/10 bg-slate-950/95 backdrop-blur-xl'
            : 'border-gray-100 bg-white'
        )}
      >
        <div className="flex h-full flex-col overflow-hidden">
          <div
            className={cn(
              'flex items-center px-4 py-6',
              isSidebarOpen ? 'justify-start' : 'justify-center',
              isDark ? 'border-b border-white/10' : 'border-b border-gray-100'
            )}
          >
            <div className="flex items-center gap-3 overflow-hidden">
              <div className="flex h-10 w-10 shrink-0 items-center justify-center rounded-xl bg-violet-600 overflow-hidden shadow-lg shadow-violet-900/20">
                <img
                  src="/logo.png"
                  alt="Anatomy Trainer Logo"
                  className="h-11 w-11 object-contain"
                />
              </div>

              <AnimatePresence initial={false}>
                {isSidebarOpen && (
                  <motion.span
                    initial={{ opacity: 0, x: -8 }}
                    animate={{ opacity: 1, x: 0 }}
                    exit={{ opacity: 0, x: -8 }}
                    className={cn(
                      'whitespace-nowrap text-lg font-bold tracking-tight',
                      isDark ? 'text-white' : 'text-gray-900'
                    )}
                  >
                    Anatomy Trainer
                  </motion.span>
                )}
              </AnimatePresence>
            </div>
          </div>

          <nav className="flex-1 space-y-2 px-3 py-4">
            {navItems.map((item) => {
              const isActive = location.pathname.startsWith(item.path);

              return (
                <Link
                  key={item.name}
                  to={item.path}
                  title={!isSidebarOpen ? item.name : undefined}
                  className={cn(
                    'group relative flex items-center rounded-xl py-3 text-sm font-medium transition-all duration-200',
                    isSidebarOpen ? 'justify-start gap-3 px-4' : 'justify-center px-0',
                    isActive
                      ? isDark
                        ? 'bg-violet-500/15 text-violet-300'
                        : 'bg-indigo-50 text-indigo-600'
                      : isDark
                      ? 'text-slate-400 hover:bg-white/5 hover:text-white'
                      : 'text-gray-500 hover:bg-gray-50 hover:text-gray-900'
                  )}
                >
                  {isActive && !isSidebarOpen && (
                    <span
                      className={cn(
                        'absolute left-0 top-1/2 h-8 w-1 -translate-y-1/2 rounded-r-full',
                        isDark ? 'bg-violet-400' : 'bg-indigo-600'
                      )}
                    />
                  )}

                  <item.icon
                    size={20}
                    className={cn(
                      'shrink-0',
                      isActive
                        ? isDark
                          ? 'text-violet-300'
                          : 'text-indigo-600'
                        : isDark
                        ? 'text-slate-500 group-hover:text-white'
                        : 'text-gray-400 group-hover:text-gray-900'
                    )}
                  />

                  <AnimatePresence initial={false}>
                    {isSidebarOpen && (
                      <motion.span
                        initial={{ opacity: 0, x: -8 }}
                        animate={{ opacity: 1, x: 0 }}
                        exit={{ opacity: 0, x: -8 }}
                        className="whitespace-nowrap"
                      >
                        {item.name}
                      </motion.span>
                    )}
                  </AnimatePresence>

                  {isActive && isSidebarOpen && (
                    <motion.div
                      layoutId="active-pill"
                      className={cn(
                        'ml-auto h-1.5 w-1.5 rounded-full',
                        isDark ? 'bg-violet-300' : 'bg-indigo-600'
                      )}
                    />
                  )}
                </Link>
              );
            })}
          </nav>

          <div className={cn('p-3', isDark ? 'border-t border-white/10' : 'border-t border-gray-100')}>
            <button
              onClick={handleLogoutClick}
              title={!isSidebarOpen ? 'Logout' : undefined}
              className={cn(
                'flex w-full items-center rounded-xl py-3 text-sm font-medium transition-all',
                isSidebarOpen ? 'justify-start gap-3 px-4' : 'justify-center px-0',
                isDark
                  ? 'text-slate-400 hover:bg-red-500/10 hover:text-red-300'
                  : 'text-gray-500 hover:bg-red-50 hover:text-red-600'
              )}
            >
              <LogOut size={20} className="shrink-0" />

              <AnimatePresence initial={false}>
                {isSidebarOpen && (
                  <motion.span
                    initial={{ opacity: 0, x: -8 }}
                    animate={{ opacity: 1, x: 0 }}
                    exit={{ opacity: 0, x: -8 }}
                    className="whitespace-nowrap"
                  >
                    Logout
                  </motion.span>
                )}
              </AnimatePresence>
            </button>
          </div>
        </div>
      </aside>

      <div
        className={cn(
          'flex flex-1 flex-col overflow-hidden transition-all duration-300',
          isSidebarOpen ? 'ml-64' : 'ml-20'
        )}
      >
        <header
          className={cn(
            'flex h-16 items-center justify-between border-b px-6 lg:px-8 transition-colors duration-300',
            isDark
              ? 'border-white/10 bg-slate-950/80 backdrop-blur-xl'
              : 'border-gray-100 bg-white'
          )}
        >
          <button
            onClick={() => setIsSidebarOpen((prev) => !prev)}
            className={cn(
              'rounded-lg p-2 transition',
              isDark
                ? 'text-slate-400 hover:bg-white/5 hover:text-white'
                : 'text-gray-500 hover:bg-gray-100 hover:text-gray-900'
            )}
            title={isSidebarOpen ? 'Collapse sidebar' : 'Expand sidebar'}
          >
            {isSidebarOpen ? <PanelLeftClose size={20} /> : <PanelLeftOpen size={20} />}
          </button>

          <div className="ml-auto flex items-center gap-3">
            <button
              onClick={toggleTheme}
              className={cn(
                'flex items-center gap-2 rounded-xl border px-3 py-2 text-sm font-medium transition',
                isDark
                  ? 'border-white/10 bg-white/5 text-slate-200 hover:bg-white/10'
                  : 'border-gray-200 bg-white text-gray-700 hover:bg-gray-50'
              )}
              title={`Switch to ${isDark ? 'light' : 'dark'} mode`}
            >
              {isDark ? <Sun size={16} /> : <Moon size={16} />}
              <span className="hidden sm:inline">{isDark ? 'Light Mode' : 'Dark Mode'}</span>
            </button>

            <div className="flex items-center gap-3">
              <div className="hidden text-right sm:block">
                <p className={cn('text-sm font-semibold', isDark ? 'text-white' : 'text-gray-900')}>
                  {displayName}
                </p>
                <p className={cn('text-xs', isDark ? 'text-slate-400' : 'text-gray-500')}>
                  {auth.currentUser?.email}
                </p>
              </div>
              <div
                className={cn(
                  'flex h-10 w-10 items-center justify-center rounded-full border',
                  isDark
                    ? 'border-white/10 bg-white/5 text-slate-300'
                    : 'border-gray-200 bg-gray-100 text-gray-600'
                )}
              >
                <UserIcon size={20} />
              </div>
            </div>
          </div>
        </header>

        <main className="flex-1 overflow-y-auto p-6 lg:p-8">
          <div className="mx-auto max-w-7xl">
            <Outlet />
          </div>
        </main>
      </div>

      <AnimatePresence>
        {showLogoutConfirm && (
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
                'w-full max-w-md rounded-2xl p-6 shadow-2xl',
                isDark ? 'border border-white/10 bg-slate-900' : 'bg-white'
              )}
            >
              <div className="flex items-start gap-4">
                <div className="flex h-12 w-12 items-center justify-center rounded-full bg-red-100 text-red-600">
                  <AlertTriangle size={22} />
                </div>

                <div className="flex-1">
                  <h2 className={cn('text-lg font-bold', isDark ? 'text-white' : 'text-gray-900')}>
                    Confirm Logout
                  </h2>
                  <p className={cn('mt-1 text-sm', isDark ? 'text-slate-400' : 'text-gray-600')}>
                    Are you sure you want to log out of the instructor dashboard?
                  </p>
                </div>
              </div>

              <div className="mt-6 flex justify-end gap-3">
                <button
                  onClick={handleCancelLogout}
                  disabled={loggingOut}
                  className={cn(
                    'rounded-xl px-4 py-2 text-sm font-semibold transition disabled:cursor-not-allowed disabled:opacity-60',
                    isDark
                      ? 'border border-white/10 text-slate-200 hover:bg-white/5'
                      : 'border border-gray-300 text-gray-700 hover:bg-gray-50'
                  )}
                >
                  Cancel
                </button>

                <button
                  onClick={handleConfirmLogout}
                  disabled={loggingOut}
                  className="rounded-xl bg-red-600 px-4 py-2 text-sm font-semibold text-white transition hover:bg-red-700 disabled:cursor-not-allowed disabled:opacity-60"
                >
                  {loggingOut ? 'Logging out...' : 'Yes, Logout'}
                </button>
              </div>
            </motion.div>
          </motion.div>
        )}
      </AnimatePresence>
    </div>
  );
}