import { BrowserRouter as Router, Routes, Route, Navigate } from 'react-router-dom';
import Login from './pages/Login';
import InstructorSignup from './pages/InstructorSignup';
import Dashboard from './pages/Dashboard';
import Classes from './pages/Classes';
import ClassDetails from './pages/ClassDetails';
import Quizzes from './pages/Quizzes';
import QuizBuilder from './pages/QuizBuilder';
import Submissions from './pages/Submissions';
import Grading from './pages/Grading';
import Unauthorized from './pages/Unauthorized';
import ProtectedRoute from './components/ProtectedRoute';
import Layout from './components/Layout';

export default function App() {
  return (
    <Router>
      <Routes>
        <Route path="/login" element={<Login />} />
        <Route path="/instructor-signup" element={<InstructorSignup />} />
        <Route path="/unauthorized" element={<Unauthorized />} />

        <Route element={<ProtectedRoute />}>
          <Route element={<Layout />}>
            <Route path="/" element={<Navigate to="/dashboard" replace />} />
            <Route path="/dashboard" element={<Dashboard />} />
            <Route path="/classes" element={<Classes />} />
            <Route path="/classes/:classId" element={<ClassDetails />} />
            <Route path="/quizzes" element={<Quizzes />} />
            <Route path="/quizzes/new" element={<QuizBuilder />} />
            <Route path="/quizzes/edit/:quizId" element={<QuizBuilder />} />
            <Route path="/submissions" element={<Submissions />} />
            <Route
              path="/submissions/:classId/:quizId/:submissionId"
              element={<Grading />}
            />
          </Route>
        </Route>

        <Route path="*" element={<Navigate to="/dashboard" replace />} />
      </Routes>
    </Router>
  );
}