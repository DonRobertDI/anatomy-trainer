import { useEffect, useState } from 'react';
import { Navigate, Outlet, useLocation } from 'react-router-dom';
import { onAuthStateChanged } from 'firebase/auth';
import { doc, getDoc } from 'firebase/firestore';
import { auth, db } from '../firebase';
import { User } from '../types';

export default function ProtectedRoute() {
  const [loading, setLoading] = useState(true);
  const [resolvedUser, setResolvedUser] = useState<User | null>(null);
  const [isAuthenticated, setIsAuthenticated] = useState(false);
  const [unauthorized, setUnauthorized] = useState(false);

  const location = useLocation();

  useEffect(() => {
    const unsubscribe = onAuthStateChanged(auth, async (firebaseUser) => {
      setLoading(true);

      if (!firebaseUser) {
        setResolvedUser(null);
        setIsAuthenticated(false);
        setUnauthorized(false);
        setLoading(false);
        return;
      }

      try {
        const userRef = doc(db, 'users', firebaseUser.uid);
        const userSnap = await getDoc(userRef);

        if (!userSnap.exists()) {
          setResolvedUser(null);
          setIsAuthenticated(false);
          setUnauthorized(true);
          setLoading(false);
          return;
        }

        const userData = userSnap.data() as User;

        if (userData.role !== 'instructor') {
          setResolvedUser(null);
          setIsAuthenticated(true);
          setUnauthorized(true);
          setLoading(false);
          return;
        }

        setResolvedUser({
          ...userData,
          uid: firebaseUser.uid,
        });
        setIsAuthenticated(true);
        setUnauthorized(false);
      } catch (error) {
        console.error('Error fetching user role:', error);
        setResolvedUser(null);
        setIsAuthenticated(false);
        setUnauthorized(true);
      } finally {
        setLoading(false);
      }
    });

    return () => unsubscribe();
  }, []);

  if (loading) {
    return (
      <div className="flex h-screen items-center justify-center bg-gray-50">
        <div className="flex flex-col items-center gap-4">
          <div className="h-12 w-12 animate-spin rounded-full border-4 border-primary border-t-transparent"></div>
          <p className="text-sm font-medium text-gray-500">Verifying credentials...</p>
        </div>
      </div>
    );
  }

  if (!isAuthenticated) {
    return <Navigate to="/login" state={{ from: location }} replace />;
  }

  if (unauthorized) {
    return <Navigate to="/unauthorized" replace />;
  }

  return <Outlet context={{ user: resolvedUser }} />;
}