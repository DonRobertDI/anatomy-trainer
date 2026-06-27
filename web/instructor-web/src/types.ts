export interface User {
  uid: string;
  firstName: string;
  lastName: string;
  email: string;
  role: 'instructor' | 'student';
  createdAt: string;
}

export interface Class {
  id: string;
  name: string;
  code: string;
  instructorId: string;
  createdAt: any;
  studentCount: number;
  quizCount: number;
}

export interface Quiz {
  id: string;
  classId: string;
  title: string;
  description: string;
  isTimed: boolean;
  duration: number;
  status: 'draft' | 'published' | 'closed';
  createdAt: any;
  questionCount: number;
  totalPoints?: number;
  deadlineAt?: any;
}

export type QuestionType = 'mcq' | 'tf' | 'identification' | 'case_study';

export type TopicTag =
  | 'Anatomy'
  | 'Physiology'
  | 'Function'
  | 'Location'
  | 'BloodSupply'
  | 'Hormones'
  | 'Disorders'
  | 'SignsAndSymptoms'
  | 'Diagnosis'
  | 'Treatment'
  | 'ClinicalSignificance'
  | 'Other';

export interface Question {
  id?: string;
  type: QuestionType;
  text?: string;
  options?: string[];
  correctAnswer?: string;
  acceptedAnswers?: string[];
  caseTitle?: string;
  scenario?: string;
  manuallyGraded?: boolean;
  points?: number;
  order: number;

  // topic-only metadata for progress / weak-topic detection
  topicTag?: TopicTag;
  customTopic?: string;
}

export interface Submission {
  id: string;
  quizId: string;
  quizTitle?: string;
  studentId: string;
  studentName: string;
  status: 'pending' | 'graded' | 'reviewed';
  score: number;
  totalPossible: number;
  submittedAt: any;
  answers: any[];
}

export interface Enrollment {
  id: string;
  classId: string;
  studentId: string;
  studentName: string;
  studentEmail: string;
  joinedAt: any;
}