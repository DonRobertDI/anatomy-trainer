import { Link } from 'react-router-dom';
import { ShieldAlert, ArrowLeft } from 'lucide-react';
import { motion } from 'motion/react';

export default function Unauthorized() {
  return (
    <div className="flex min-h-screen items-center justify-center bg-gray-50 px-4">
      <motion.div 
        initial={{ opacity: 0, y: 20 }}
        animate={{ opacity: 1, y: 0 }}
        className="max-w-md w-full text-center"
      >
        <div className="mx-auto flex h-20 w-20 items-center justify-center rounded-full bg-red-100 text-red-600 mb-6">
          <ShieldAlert size={40} />
        </div>
        <h1 className="text-3xl font-bold text-gray-900 mb-2">Access Denied</h1>
        <p className="text-gray-600 mb-8">
          This dashboard is reserved for instructors only. Student accounts are not permitted to access this area.
        </p>
        <div className="flex flex-col gap-3">
          <Link
            to="/login"
            className="flex items-center justify-center gap-2 rounded-xl bg-indigo-600 px-6 py-3 text-sm font-semibold text-white shadow-lg shadow-indigo-200 transition-all hover:bg-indigo-700"
          >
            <ArrowLeft size={18} />
            Back to Login
          </Link>
          <p className="text-xs text-gray-400">
            If you believe this is an error, please contact your administrator.
          </p>
        </div>
      </motion.div>
    </div>
  );
}
