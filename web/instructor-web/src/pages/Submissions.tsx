import { useEffect, useMemo, useState } from 'react';
import { collection, query, where, getDocs, orderBy } from 'firebase/firestore';
import { onAuthStateChanged, type User } from 'firebase/auth';
import { db, auth } from '../firebase';
import {
  FileText,
  Search,
  ChevronRight,
  BookOpen,
  Loader2,
  AlertCircle,
  Users,
  Download,
} from 'lucide-react';
import { cn } from '../lib/utils';
import { Link } from 'react-router-dom';
import { format } from 'date-fns';
import CustomSelect from '../components/CustomSelect';
import jsPDF from 'jspdf';

type StudentCountMap = Record<string, number>;
type ThemeMode = 'light' | 'dark';

export default function Submissions() {
  const [submissions, setSubmissions] = useState<any[]>([]);
  const [loading, setLoading] = useState(true);

  const [searchQuery, setSearchQuery] = useState('');
  const [statusFilter, setStatusFilter] = useState('all');
  const [classFilter, setClassFilter] = useState('all');
  const [quizFilter, setQuizFilter] = useState('all');

  const [studentCounts, setStudentCounts] = useState<StudentCountMap>({});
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
    setQuizFilter('all');
  }, [classFilter]);

  const normalizeSubmission = (raw: any) => {
    const autoScore = Number(raw.autoScore ?? 0);
    const caseStudyScore = Number(raw.caseStudyScore ?? 0);
    const score = Number(raw.score ?? autoScore + caseStudyScore);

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
      totalPossible = autoScore + Number(raw.caseStudyMaxPoints ?? 0);
    }

    const normalizedStatus = String(raw.status || '').trim().toLowerCase();
    const hasCaseStudy =
      Boolean(raw.hasCaseStudy) || Number(raw.caseStudyMaxPoints ?? 0) > 0;

    let finalStatus = 'pending';

    if (normalizedStatus === 'graded') {
      finalStatus = 'graded';
    } else if (normalizedStatus === 'reviewed') {
      finalStatus = 'reviewed';
    } else if (normalizedStatus === 'pending') {
      finalStatus = 'pending';
    } else if (!hasCaseStudy) {
      finalStatus = 'graded';
    } else {
      finalStatus = 'pending';
    }

    return {
      ...raw,
      autoScore,
      caseStudyScore,
      score,
      totalPossible,
      status: finalStatus,
      hasCaseStudy,
    };
  };

  useEffect(() => {
    const fetchSubmissions = async (user: User) => {
      setLoading(true);

      try {
        const classesQuery = query(
          collection(db, 'classes'),
          where('instructorId', '==', user.uid)
        );

        const classesSnapshot = await getDocs(classesQuery);
        const allSubmissions: any[] = [];
        const countsMap: StudentCountMap = {};

        for (const classDoc of classesSnapshot.docs) {
          const classId = classDoc.id;
          const classData = classDoc.data() as Record<string, any>;
          const className = classData.name || 'Unnamed Class';

          try {
            const studentsSnapshot = await getDocs(
              collection(db, 'classes', classId, 'students')
            );
            countsMap[classId] = studentsSnapshot.size;
          } catch (error) {
            console.error(`Error fetching students for class ${classId}:`, error);
            countsMap[classId] = 0;
          }

          try {
            const quizzesSnapshot = await getDocs(
              collection(db, 'classes', classId, 'quizzes')
            );

            for (const quizDoc of quizzesSnapshot.docs) {
              const quizId = quizDoc.id;
              const quizData = quizDoc.data() as Record<string, any>;
              const quizTitle = quizData.title || 'Untitled Quiz';

              const submissionsRef = collection(
                db,
                'classes',
                classId,
                'quizzes',
                quizId,
                'submissions'
              );

              try {
                let submissionsSnapshot;
                try {
                  submissionsSnapshot = await getDocs(
                    query(submissionsRef, orderBy('submittedAt', 'desc'))
                  );
                } catch {
                  submissionsSnapshot = await getDocs(submissionsRef);
                }

                submissionsSnapshot.docs.forEach((subDoc) => {
                  const subData = subDoc.data() as Record<string, any>;

                  allSubmissions.push(
                    normalizeSubmission({
                      id: `${classId}_${quizId}_${subDoc.id}`,
                      submissionId: subDoc.id,
                      classId,
                      className,
                      quizId,
                      quizTitle: subData.quizTitle || quizTitle,
                      ...subData,
                    })
                  );
                });
              } catch (error) {
                console.error(`Error fetching submissions for class ${classId}, quiz ${quizId}:`, error);
              }
            }
          } catch (error) {
            console.error(`Error fetching quizzes for class ${classId}:`, error);
          }
        }

        setStudentCounts(countsMap);
        setSubmissions(allSubmissions);
      } catch (error) {
        console.error('Error fetching submissions:', error);
      } finally {
        setLoading(false);
      }
    };

    const unsubscribe = onAuthStateChanged(auth, async (user) => {
      if (!user) {
        setSubmissions([]);
        setStudentCounts({});
        setLoading(false);
        return;
      }

      await fetchSubmissions(user);
    });

    return () => unsubscribe();
  }, []);

  const classOptions = useMemo(() => {
    const map = new Map<string, string>();

    submissions.forEach((s) => {
      if (s.classId && s.className) {
        map.set(s.classId, s.className);
      }
    });

    return [
      { value: 'all', label: 'All Classes' },
      ...Array.from(map.entries())
        .map(([id, name]) => ({ value: id, label: name }))
        .sort((a, b) => a.label.localeCompare(b.label)),
    ];
  }, [submissions]);

  const quizOptions = useMemo(() => {
    const seen = new Set<string>();

    return [
      {
        value: 'all',
        label: classFilter === 'all' ? 'Select class first' : 'All Quiz Titles',
        disabled: classFilter === 'all',
      },
      ...submissions
        .filter((s) => classFilter === 'all' || s.classId === classFilter)
        .filter((s) => {
          const key = `${s.classId}__${s.quizTitle}`;
          if (seen.has(key)) return false;
          seen.add(key);
          return true;
        })
        .map((s) => ({
          value: s.quizTitle,
          label: s.quizTitle || 'Untitled Quiz',
        }))
        .sort((a, b) => a.label.localeCompare(b.label)),
    ];
  }, [submissions, classFilter]);

  const statusOptions = useMemo(
    () => [
      { value: 'all', label: 'All Status' },
      { value: 'pending', label: 'Pending Grading' },
      { value: 'graded', label: 'Graded' },
    ],
    []
  );

  const filteredSubmissions = useMemo(() => {
    const q = searchQuery.toLowerCase();

    return submissions
      .filter((s) => {
        const studentName = String(s.studentName || '').toLowerCase();
        const quizTitle = String(s.quizTitle || '').toLowerCase();
        const className = String(s.className || '').toLowerCase();

        const matchesSearch =
          studentName.includes(q) || quizTitle.includes(q) || className.includes(q);

        const matchesClass = classFilter === 'all' || s.classId === classFilter;
        const matchesQuiz = quizFilter === 'all' || s.quizTitle === quizFilter;
        const matchesStatus = statusFilter === 'all' || s.status === statusFilter;

        return matchesSearch && matchesClass && matchesQuiz && matchesStatus;
      })
      .sort((a, b) => {
        const aTime = a.submittedAt?.toMillis?.() || 0;
        const bTime = b.submittedAt?.toMillis?.() || 0;
        return bTime - aTime;
      });
  }, [submissions, searchQuery, classFilter, quizFilter, statusFilter]);

  const selectedClassStudentCount =
    classFilter !== 'all' ? Number(studentCounts[classFilter] ?? 0) : 0;

  const takenCount =
    classFilter !== 'all' && quizFilter !== 'all'
      ? submissions.filter(
          (s) => s.classId === classFilter && s.quizTitle === quizFilter
        ).length
      : 0;

  const takenDisplay =
    classFilter !== 'all' && quizFilter !== 'all'
      ? `${takenCount}/${selectedClassStudentCount}`
      : '—';

  const pendingCount = submissions.filter((s) => s.status === 'pending').length;

  const canExportPdf = classFilter !== 'all' && quizFilter !== 'all';

  const exportFilteredPdf = () => {
  if (!canExportPdf) {
    alert('Please select a class and a quiz first.');
    return;
  }

  const formatNameSurnameFirst = (fullName: string) => {
    const cleaned = String(fullName || '').trim().replace(/\s+/g, ' ');
    if (!cleaned) return 'Unnamed Student';

    const parts = cleaned.split(' ');
    if (parts.length === 1) return parts[0];

    const surname = parts[parts.length - 1];
    const firstAndMiddle = parts.slice(0, -1).join(' ');
    return `${surname}, ${firstAndMiddle}`;
  };

  const exportRows = submissions
    .filter((s) => s.classId === classFilter && s.quizTitle === quizFilter)
    .map((s) => ({
      ...s,
      formattedName: formatNameSurnameFirst(s.studentName || ''),
    }))
    .sort((a, b) =>
      a.formattedName.localeCompare(b.formattedName, undefined, {
        sensitivity: 'base',
      })
    );

  if (exportRows.length === 0) {
    alert('No submissions found for the selected class and quiz.');
    return;
  }

  const selectedClassName =
    classOptions.find((c) => c.value === classFilter)?.label || 'Selected Class';

  const pdf = new jsPDF();
  const pageWidth = pdf.internal.pageSize.getWidth();
  const pageHeight = pdf.internal.pageSize.getHeight();

  const marginLeft = 14;
  const marginRight = 14;

  const nameX = 14;
  const scoreX = 120;
  const submittedX = pageWidth - marginRight;

  const nameWidth = 95;
  const scoreWidth = 22;
  const submittedWidth = 48;

  let y = 20;

  const drawTableHeader = () => {
    pdf.setFont('helvetica', 'bold');
    pdf.setFontSize(11);

    pdf.text('Student Name', nameX, y);
    pdf.text('Score', scoreX, y);
    pdf.text('Submitted', submittedX, y, { align: 'right' });

    y += 4;
    pdf.line(marginLeft, y, pageWidth - marginRight, y);
    y += 8;
  };

  pdf.setFont('helvetica', 'bold');
  pdf.setFontSize(16);
  pdf.text('Quiz Submission Scores', marginLeft, y);

  y += 8;
  pdf.setFont('helvetica', 'normal');
  pdf.setFontSize(11);
  pdf.text(`Class: ${selectedClassName}`, marginLeft, y);

  y += 7;
  pdf.text(`Quiz: ${quizFilter}`, marginLeft, y);

  y += 7;
  pdf.text(`Generated: ${format(new Date(), 'MMM d, yyyy h:mm a')}`, marginLeft, y);

  y += 12;
  drawTableHeader();

  pdf.setFont('helvetica', 'normal');
  pdf.setFontSize(10);

  for (const row of exportRows) {
    const studentName = row.formattedName;
    const scoreText = `${Number(row.score ?? 0)} / ${Number(row.totalPossible ?? 0)}`;
    const submittedText = row.submittedAt?.toDate
      ? format(row.submittedAt.toDate(), 'MMM d, yyyy h:mm a')
      : '—';

    const nameLines = pdf.splitTextToSize(studentName, nameWidth);
    const scoreLines = pdf.splitTextToSize(scoreText, scoreWidth);
    const submittedLines = pdf.splitTextToSize(submittedText, submittedWidth);

    const lineCount = Math.max(
      nameLines.length,
      scoreLines.length,
      submittedLines.length
    );

    const rowHeight = lineCount * 6 + 2;

    if (y + rowHeight > pageHeight - 15) {
      pdf.addPage();
      y = 20;
      drawTableHeader();
      pdf.setFont('helvetica', 'normal');
      pdf.setFontSize(10);
    }

    pdf.text(nameLines, nameX, y);
    pdf.text(scoreLines, scoreX, y);
    pdf.text(submittedLines, submittedX, y, { align: 'right' });

    y += rowHeight;
  }

  const safeClass = selectedClassName.replace(/[^\w\s-]/g, '').trim() || 'Class';
  const safeQuiz = String(quizFilter).replace(/[^\w\s-]/g, '').trim() || 'Quiz';

  pdf.save(`${safeClass} - ${safeQuiz} Scores.pdf`);
};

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
    <div className="space-y-8">
      <header className="flex flex-col gap-4 sm:flex-row sm:items-start sm:justify-between">
        <div>
          <h1 className={cn('text-3xl font-bold tracking-tight', isDark ? 'text-white' : 'text-gray-900')}>
            Student Submissions
          </h1>
          <p className={cn('mt-1', isDark ? 'text-slate-400' : 'text-gray-500')}>
            Review and grade student quiz attempts.
          </p>
        </div>

        <button
          type="button"
          onClick={exportFilteredPdf}
          disabled={!canExportPdf}
          className={cn(
            'flex items-center justify-center gap-2 rounded-xl px-5 py-3 text-sm font-bold transition-all disabled:cursor-not-allowed disabled:opacity-50',
            isDark
              ? 'bg-violet-600 text-white hover:bg-violet-500'
              : 'bg-indigo-600 text-white hover:bg-indigo-700'
          )}
        >
          <Download size={18} />
          Download PDF
        </button>
      </header>

      <div className="grid grid-cols-1 gap-4 md:grid-cols-2 xl:grid-cols-4">
        <div
          className={cn(
            'rounded-3xl p-5',
            isDark
              ? 'border border-rose-500/20 bg-rose-500/10'
              : 'border border-rose-100 bg-rose-50'
          )}
        >
          <div className="flex items-start justify-between">
            <div>
              <p className={cn('text-sm font-medium', isDark ? 'text-rose-300' : 'text-rose-700')}>
                Pending to Grade
              </p>
              <p className={cn('mt-3 text-4xl font-bold', isDark ? 'text-white' : 'text-gray-900')}>
                {pendingCount}
              </p>
              <p className={cn('mt-2 text-sm', isDark ? 'text-rose-200/80' : 'text-rose-700/80')}>
                {pendingCount > 0 ? 'Needs instructor review' : 'No pending submissions'}
              </p>
            </div>

            <div
              className={cn(
                'rounded-2xl p-3',
                isDark ? 'bg-rose-500/20 text-rose-300' : 'bg-rose-100 text-rose-700'
              )}
            >
              <AlertCircle size={20} />
            </div>
          </div>
        </div>

        <div
          className={cn(
            'rounded-3xl p-5',
            isDark
              ? 'border border-white/10 bg-white/5'
              : 'border border-gray-100 bg-white'
          )}
        >
          <div className="flex items-start justify-between">
            <div>
              <p className={cn('text-sm font-medium', isDark ? 'text-slate-400' : 'text-gray-500')}>
                Total Submissions
              </p>
              <p className={cn('mt-3 text-4xl font-bold', isDark ? 'text-white' : 'text-gray-900')}>
                {submissions.length}
              </p>
            </div>

            <div
              className={cn(
                'rounded-2xl p-3',
                isDark ? 'bg-white/10 text-slate-300' : 'bg-gray-100 text-gray-700'
              )}
            >
              <FileText size={20} />
            </div>
          </div>
        </div>

        <div
          className={cn(
            'rounded-3xl p-5',
            isDark
              ? 'border border-white/10 bg-white/5'
              : 'border border-gray-100 bg-white'
          )}
        >
          <div className="flex items-start justify-between">
            <div>
              <p className={cn('text-sm font-medium', isDark ? 'text-slate-400' : 'text-gray-500')}>
                Selected Class
              </p>
              <p className={cn('mt-3 text-2xl font-bold', isDark ? 'text-white' : 'text-gray-900')}>
                {classFilter === 'all'
                  ? 'All Classes'
                  : classOptions.find((c) => c.value === classFilter)?.label || 'Selected Class'}
              </p>
              {classFilter !== 'all' && (
                <p className={cn('mt-2 text-sm', isDark ? 'text-slate-400' : 'text-gray-500')}>
                  {selectedClassStudentCount} Students
                </p>
              )}
            </div>

            <div
              className={cn(
                'rounded-2xl p-3',
                isDark ? 'bg-white/10 text-slate-300' : 'bg-gray-100 text-gray-700'
              )}
            >
              <Users size={20} />
            </div>
          </div>
        </div>

        <div
          className={cn(
            'rounded-3xl p-5',
            isDark
              ? 'border border-white/10 bg-white/5'
              : 'border border-gray-100 bg-white'
          )}
        >
          <div className="flex items-start justify-between">
            <div>
              <p className={cn('text-sm font-medium', isDark ? 'text-slate-400' : 'text-gray-500')}>
                Taken
              </p>
              <p className={cn('mt-3 text-4xl font-bold', isDark ? 'text-white' : 'text-gray-900')}>
                {takenDisplay}
              </p>
              <p className={cn('mt-2 text-sm', isDark ? 'text-slate-400' : 'text-gray-500')}>
                {classFilter !== 'all' && quizFilter !== 'all'
                  ? 'Students who took this quiz / total enrolled'
                  : 'Select a class and quiz title'}
              </p>
            </div>

            <div
              className={cn(
                'rounded-2xl p-3',
                isDark ? 'bg-white/10 text-slate-300' : 'bg-gray-100 text-gray-700'
              )}
            >
              <BookOpen size={20} />
            </div>
          </div>
        </div>
      </div>

      <div className="grid grid-cols-1 gap-4 xl:grid-cols-4">
        <div className="xl:col-span-1">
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
              placeholder="Search by student, quiz, or class..."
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
        </div>

        <div className="xl:col-span-1">
          <CustomSelect
            value={classFilter}
            onChange={(value) => setClassFilter(String(value))}
            options={classOptions}
            placeholder="All Classes"
          />
        </div>

        <div className="xl:col-span-1">
          <CustomSelect
            value={quizFilter}
            onChange={(value) => setQuizFilter(String(value))}
            options={quizOptions}
            placeholder="Select class first"
          />
        </div>

        <div className="xl:col-span-1">
          <CustomSelect
            value={statusFilter}
            onChange={(value) => setStatusFilter(String(value))}
            options={statusOptions}
            placeholder="All Status"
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
        {filteredSubmissions.length > 0 ? (
          <div className={cn(isDark ? 'divide-y divide-white/10' : 'divide-y divide-gray-100')}>
            {filteredSubmissions.map((submission) => {
              const submittedAt = submission.submittedAt?.toDate?.()
                ? submission.submittedAt.toDate()
                : null;

              return (
                <Link
                  key={submission.id}
                  to={`/submissions/${submission.classId}/${submission.quizId}/${submission.submissionId}`}
                  className={cn(
                    'flex items-center justify-between gap-4 p-5 transition-colors',
                    isDark ? 'hover:bg-white/[0.04]' : 'hover:bg-gray-50'
                  )}
                >
                  <div className="min-w-0 flex-1">
                    <div className="flex flex-wrap items-center gap-2">
                      <p className={cn('truncate font-semibold', isDark ? 'text-white' : 'text-gray-900')}>
                        {submission.studentName || 'Unnamed Student'}
                      </p>

                      <span
                        className={cn(
                          'rounded-full px-2.5 py-0.5 text-[10px] font-bold uppercase tracking-wider',
                          submission.status === 'pending'
                            ? isDark
                              ? 'bg-amber-500/15 text-amber-300'
                              : 'bg-amber-100 text-amber-700'
                            : isDark
                              ? 'bg-emerald-500/15 text-emerald-300'
                              : 'bg-emerald-100 text-emerald-700'
                        )}
                      >
                        {submission.status}
                      </span>
                    </div>

                    <p className={cn('mt-1 text-sm', isDark ? 'text-slate-300' : 'text-gray-600')}>
                      {submission.quizTitle || 'Untitled Quiz'} • {submission.className || 'Unnamed Class'}
                    </p>

                    <div className={cn('mt-2 flex flex-wrap items-center gap-3 text-xs', isDark ? 'text-slate-400' : 'text-gray-500')}>
                      <span>
                        Score: {Number(submission.score ?? 0)} / {Number(submission.totalPossible ?? 0)}
                      </span>
                      {submittedAt && (
                        <span>
                          Submitted: {format(submittedAt, 'MMM d, yyyy h:mm a')}
                        </span>
                      )}
                    </div>
                  </div>

                  <ChevronRight size={18} className={cn(isDark ? 'text-slate-500' : 'text-gray-400')} />
                </Link>
              );
            })}
          </div>
        ) : (
          <div className="flex flex-col items-center justify-center py-16 text-center">
            <div
              className={cn(
                'mb-4 rounded-full p-4',
                isDark ? 'bg-white/5 text-slate-500' : 'bg-gray-50 text-gray-400'
              )}
            >
              <FileText size={32} />
            </div>
            <p className={cn('text-base font-medium', isDark ? 'text-slate-300' : 'text-gray-600')}>
              No submissions found.
            </p>
            <p className={cn('mt-1 text-sm', isDark ? 'text-slate-500' : 'text-gray-400')}>
              Try changing your search or filters.
            </p>
          </div>
        )}
      </div>
    </div>
  );
}