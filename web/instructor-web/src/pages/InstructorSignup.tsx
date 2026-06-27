import { FormEvent, useEffect, useState } from "react";
import {
  createUserWithEmailAndPassword,
  sendEmailVerification,
  signInWithEmailAndPassword,
  signOut,
} from "firebase/auth";
import { doc, serverTimestamp, setDoc, getDoc } from "firebase/firestore";
import { Link, useNavigate } from "react-router-dom";
import {
  Mail,
  Lock,
  User,
  Loader2,
  CheckCircle2,
  AlertCircle,
  ChevronRight,
  ShieldCheck,
  Eye,
  EyeOff,
} from "lucide-react";
import { motion } from "motion/react";
import { auth, db } from "../firebase";

export default function InstructorSignup() {
  const navigate = useNavigate();

  const [firstName, setFirstName] = useState("");
  const [lastName, setLastName] = useState("");
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [confirmPassword, setConfirmPassword] = useState("");

  const [showPassword, setShowPassword] = useState(false);
  const [showConfirmPassword, setShowConfirmPassword] = useState(false);

  const [loading, setLoading] = useState(false);
  const [resending, setResending] = useState(false);
  const [error, setError] = useState("");

  const [showSuccessDialog, setShowSuccessDialog] = useState(false);
  const [verifiedEmail, setVerifiedEmail] = useState("");
  const [dialogTitle, setDialogTitle] = useState("Verify your email");
  const [dialogMessage, setDialogMessage] = useState(
    "We sent a verification link to your email."
  );
  const [dialogNotice, setDialogNotice] = useState("");

  const [pendingEmail, setPendingEmail] = useState("");
  const [pendingPassword, setPendingPassword] = useState("");

  const [resendCountdown, setResendCountdown] = useState(60);

  const [showBuEmailError, setShowBuEmailError] = useState(false);
  const [showBlockedDialog, setShowBlockedDialog] = useState(false);
  const [blockedDialogMessage, setBlockedDialogMessage] = useState(
    "Please use your Bicol University email."
  );

  const allowedDomain = "@bicol-u.edu.ph";

  const isBicolUniversityEmail = (value: string) => {
    return value.trim().toLowerCase().endsWith(allowedDomain);
  };

  function handleEmailChange(value: string) {
    setEmail(value);

    const clean = value.trim().toLowerCase();

    if (!clean) {
      setShowBuEmailError(false);
      return;
    }

    setShowBuEmailError(!isBicolUniversityEmail(clean));
  }

  useEffect(() => {
    if (!showSuccessDialog) return;
    if (resendCountdown <= 0) return;

    const timer = setInterval(() => {
      setResendCountdown((prev) => {
        if (prev <= 1) {
          clearInterval(timer);
          return 0;
        }
        return prev - 1;
      });
    }, 1000);

    return () => clearInterval(timer);
  }, [showSuccessDialog, resendCountdown]);

  async function createInstructorProfileIfMissing(
    uid: string,
    cleanEmail: string,
    cleanFirstName: string,
    cleanLastName: string
  ) {
    const userRef = doc(db, "users", uid);
    const existing = await getDoc(userRef);

    if (!existing.exists()) {
      await setDoc(userRef, {
        uid,
        firstName: cleanFirstName,
        lastName: cleanLastName,
        email: cleanEmail,
        role: "instructor",
        emailVerified: false,
        createdAt: serverTimestamp(),
      });
    }
  }

  async function sendVerificationAndOpenDialog(
    user: any,
    cleanEmail: string,
    rawPassword: string,
    title: string,
    message: string
  ) {
    await sendEmailVerification(user, {
      url: `${window.location.origin}/login`,
      handleCodeInApp: false,
    });

    await signOut(auth);

    setPendingEmail(cleanEmail);
    setPendingPassword(rawPassword);
    setVerifiedEmail(cleanEmail);
    setDialogTitle(title);
    setDialogMessage(message);
    setDialogNotice("");
    setResendCountdown(60);
    setShowSuccessDialog(true);
  }

  async function handleSubmit(e: FormEvent) {
    e.preventDefault();
    setError("");

    const cleanFirstName = firstName.trim();
    const cleanLastName = lastName.trim();
    const cleanEmail = email.trim().toLowerCase();
    const rawPassword = password;

    if (
      !cleanFirstName ||
      !cleanLastName ||
      !cleanEmail ||
      !password.trim() ||
      !confirmPassword.trim()
    ) {
      setError("Please fill in all fields.");
      return;
    }

    if (!isBicolUniversityEmail(cleanEmail)) {
      setShowBuEmailError(true);
      setBlockedDialogMessage("Please use your Bicol University email.");
      setShowBlockedDialog(true);
      return;
    }

    if (password.length < 6) {
      setError("Password must be at least 6 characters.");
      return;
    }

    if (password !== confirmPassword) {
      setError("Passwords do not match.");
      return;
    }

    try {
      setLoading(true);

      try {
        const cred = await createUserWithEmailAndPassword(auth, cleanEmail, rawPassword);
        const user = cred.user;

        await createInstructorProfileIfMissing(
          user.uid,
          cleanEmail,
          cleanFirstName,
          cleanLastName
        );

        await sendVerificationAndOpenDialog(
          user,
          cleanEmail,
          rawPassword,
          "Verify your email",
          "Your instructor account was created successfully. We sent a verification link to your email."
        );
      } catch (err: any) {
        if (err?.code !== "auth/email-already-in-use") {
          throw err;
        }

        const existingCred = await signInWithEmailAndPassword(auth, cleanEmail, rawPassword);
        const existingUser = existingCred.user;

        await existingUser.reload();

        if (existingUser.emailVerified) {
          await signOut(auth);
          setError("This email is already registered and already verified. Please log in instead.");
          return;
        }

        await createInstructorProfileIfMissing(
          existingUser.uid,
          cleanEmail,
          cleanFirstName,
          cleanLastName
        );

        await sendVerificationAndOpenDialog(
          existingUser,
          cleanEmail,
          rawPassword,
          "Verification link resent",
          "This email already has an unverified account. We sent a new verification link to your email."
        );
      }

      setFirstName("");
      setLastName("");
      setEmail("");
      setPassword("");
      setConfirmPassword("");
      setShowPassword(false);
      setShowConfirmPassword(false);
      setShowBuEmailError(false);
    } catch (err: any) {
      console.error(err);

      if (err?.code === "auth/invalid-email") {
        setError("Please enter a valid email address.");
      } else if (err?.code === "auth/weak-password") {
        setError("Password is too weak.");
      } else if (
        err?.code === "auth/wrong-password" ||
        err?.code === "auth/invalid-credential"
      ) {
        setError(
          "This email is already registered, but the password you entered does not match that account."
        );
      } else if (err?.code === "auth/too-many-requests") {
        setError("Too many attempts. Please wait a bit and try again.");
      } else {
        setError(err?.message || "Failed to create instructor account.");
      }
    } finally {
      setLoading(false);
    }
  }

  async function handleResendVerification() {
    if (resending || resendCountdown > 0) return;

    if (!pendingEmail || !pendingPassword) {
      setDialogNotice("Unable to resend right now. Please try signing up again.");
      return;
    }

    try {
      setResending(true);
      setDialogNotice("");

      const cred = await signInWithEmailAndPassword(auth, pendingEmail, pendingPassword);
      const user = cred.user;

      await user.reload();

      if (user.emailVerified) {
        await signOut(auth);
        setDialogTitle("Email already verified");
        setDialogMessage("Your email is already verified. You can continue to login now.");
        setDialogNotice("");
        return;
      }

      await sendEmailVerification(user, {
        url: `${window.location.origin}/login`,
        handleCodeInApp: false,
      });

      await signOut(auth);

      setDialogNotice("A new verification link has been sent. Please check your inbox and Spam/Junk folder.");
      setResendCountdown(60);
    } catch (err: any) {
      console.error(err);
      setDialogNotice("Failed to resend verification email. Please wait a moment and try again.");
    } finally {
      setResending(false);
    }
  }

  function handleContinueToLogin() {
    setShowSuccessDialog(false);
    navigate("/login");
  }

  return (
    <>
      <div className="relative min-h-screen overflow-hidden bg-gradient-to-br from-slate-950 via-slate-950 to-slate-900 px-4 py-8">
        <div className="pointer-events-none absolute inset-0 overflow-hidden">
          <motion.div
            animate={{ x: [0, 30, 0], y: [0, -20, 0] }}
            transition={{ duration: 14, repeat: Infinity, ease: "easeInOut" }}
            className="absolute -left-16 top-20 h-72 w-72 rounded-full bg-violet-600/10 blur-3xl"
          />

          <motion.div
            animate={{ x: [0, -25, 0], y: [0, 25, 0] }}
            transition={{ duration: 18, repeat: Infinity, ease: "easeInOut" }}
            className="absolute right-[-60px] top-16 h-80 w-80 rounded-full bg-fuchsia-500/10 blur-3xl"
          />

          <motion.div
            animate={{ x: [0, 20, 0], y: [0, -15, 0] }}
            transition={{ duration: 16, repeat: Infinity, ease: "easeInOut" }}
            className="absolute bottom-[-80px] left-1/3 h-96 w-96 rounded-full bg-indigo-500/10 blur-3xl"
          />

          <div className="absolute inset-0 bg-[radial-gradient(circle_at_center,rgba(255,255,255,0.03),transparent_55%)]" />
          <div className="absolute inset-0 opacity-[0.06] [background-image:linear-gradient(rgba(255,255,255,0.08)_1px,transparent_1px),linear-gradient(90deg,rgba(255,255,255,0.08)_1px,transparent_1px)] [background-size:48px_48px]" />
        </div>

        <div className="relative mx-auto flex min-h-[calc(100vh-4rem)] max-w-md items-center justify-center">
          <div className="w-full rounded-3xl border border-white/10 bg-white/5 p-6 shadow-2xl shadow-black/30 backdrop-blur-xl">
            <div className="mb-6">
              <div className="mb-4 flex h-12 w-12 items-center justify-center rounded-2xl bg-violet-600/20 ring-1 ring-violet-400/30">
                <ShieldCheck className="h-6 w-6 text-violet-300" />
              </div>

              <h1 className="text-3xl font-semibold tracking-tight text-white">
                Instructor Sign Up
              </h1>
              <p className="mt-2 text-sm leading-6 text-slate-400">
                Create a verified instructor account for the dashboard.
              </p>
            </div>

            {error && (
              <div className="mb-5 flex items-start gap-3 rounded-2xl border border-red-500/20 bg-red-500/10 px-4 py-3 text-sm text-red-300">
                <AlertCircle className="mt-0.5 h-4 w-4 shrink-0" />
                <span>{error}</span>
              </div>
            )}

            <form onSubmit={handleSubmit} className="space-y-4">
              <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
                <div>
                  <label className="mb-1.5 block text-sm font-medium text-slate-300">
                    First Name
                  </label>
                  <div className="relative">
                    <User className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-500" />
                    <input
                      type="text"
                      value={firstName}
                      onChange={(e) => setFirstName(e.target.value)}
                      className="w-full rounded-2xl border border-white/10 bg-white/5 py-3 pl-10 pr-4 text-sm text-white placeholder:text-slate-500 outline-none transition focus:border-violet-400/50 focus:bg-white/10"
                      placeholder="First name"
                    />
                  </div>
                </div>

                <div>
                  <label className="mb-1.5 block text-sm font-medium text-slate-300">
                    Last Name
                  </label>
                  <div className="relative">
                    <User className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-500" />
                    <input
                      type="text"
                      value={lastName}
                      onChange={(e) => setLastName(e.target.value)}
                      className="w-full rounded-2xl border border-white/10 bg-white/5 py-3 pl-10 pr-4 text-sm text-white placeholder:text-slate-500 outline-none transition focus:border-violet-400/50 focus:bg-white/10"
                      placeholder="Last name"
                    />
                  </div>
                </div>
              </div>

              <div>
                <label className="mb-1.5 block text-sm font-medium text-slate-300">
                  Email
                </label>
                <div className="relative">
                  <Mail className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-500" />
                  <input
                    type="email"
                    value={email}
                    onChange={(e) => handleEmailChange(e.target.value)}
                    className={`w-full rounded-2xl border bg-white/5 py-3 pl-10 pr-4 text-sm text-white placeholder:text-slate-500 outline-none transition focus:bg-white/10 ${
                      showBuEmailError
                        ? "border-red-500/50 focus:border-red-400/60"
                        : "border-white/10 focus:border-violet-400/50"
                    }`}
                    placeholder="Enter your email"
                  />
                </div>

                {showBuEmailError && (
                  <p className="mt-2 text-sm text-red-400">
                    Please use your Bicol University email.
                  </p>
                )}
              </div>

              <div>
                <label className="mb-1.5 block text-sm font-medium text-slate-300">
                  Password
                </label>
                <div className="relative">
                  <Lock className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-500" />
                  <input
                    type={showPassword ? "text" : "password"}
                    value={password}
                    onChange={(e) => setPassword(e.target.value)}
                    className="w-full rounded-2xl border border-white/10 bg-white/5 py-3 pl-10 pr-12 text-sm text-white placeholder:text-slate-500 outline-none transition focus:border-violet-400/50 focus:bg-white/10"
                    placeholder="Create password"
                  />
                  <button
                    type="button"
                    onClick={() => setShowPassword((prev) => !prev)}
                    className="absolute right-3 top-1/2 -translate-y-1/2 text-slate-400 transition hover:text-violet-300"
                  >
                    {showPassword ? <EyeOff className="h-4 w-4" /> : <Eye className="h-4 w-4" />}
                  </button>
                </div>
              </div>

              <div>
                <label className="mb-1.5 block text-sm font-medium text-slate-300">
                  Confirm Password
                </label>
                <div className="relative">
                  <Lock className="pointer-events-none absolute left-3 top-1/2 h-4 w-4 -translate-y-1/2 text-slate-500" />
                  <input
                    type={showConfirmPassword ? "text" : "password"}
                    value={confirmPassword}
                    onChange={(e) => setConfirmPassword(e.target.value)}
                    className="w-full rounded-2xl border border-white/10 bg-white/5 py-3 pl-10 pr-12 text-sm text-white placeholder:text-slate-500 outline-none transition focus:border-violet-400/50 focus:bg-white/10"
                    placeholder="Confirm password"
                  />
                  <button
                    type="button"
                    onClick={() => setShowConfirmPassword((prev) => !prev)}
                    className="absolute right-3 top-1/2 -translate-y-1/2 text-slate-400 transition hover:text-violet-300"
                  >
                    {showConfirmPassword ? <EyeOff className="h-4 w-4" /> : <Eye className="h-4 w-4" />}
                  </button>
                </div>
              </div>

              <button
                type="submit"
                disabled={loading}
                className="mt-2 flex w-full items-center justify-center gap-2 rounded-2xl bg-violet-600 px-4 py-3 text-sm font-semibold text-white transition hover:bg-violet-500 disabled:cursor-not-allowed disabled:opacity-70"
              >
                {loading ? (
                  <>
                    <Loader2 className="h-4 w-4 animate-spin" />
                    Processing...
                  </>
                ) : (
                  <>
                    Create Instructor Account
                    <ChevronRight className="h-4 w-4" />
                  </>
                )}
              </button>
            </form>

            <p className="mt-5 text-center text-sm text-slate-400">
              Already have an account?{" "}
              <Link to="/login" className="font-medium text-violet-300 hover:text-violet-200">
                Login
              </Link>
            </p>
          </div>
        </div>
      </div>

      {showSuccessDialog && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/60 px-4 backdrop-blur-sm">
          <div className="w-full max-w-md rounded-3xl border border-white/10 bg-slate-900 p-6 shadow-2xl">
            <div className="mb-4 flex h-14 w-14 items-center justify-center rounded-2xl bg-emerald-500/15 ring-1 ring-emerald-400/20">
              <CheckCircle2 className="h-7 w-7 text-emerald-400" />
            </div>

            <h2 className="text-2xl font-semibold text-white">{dialogTitle}</h2>

            <p className="mt-3 text-sm leading-6 text-slate-300">{dialogMessage}</p>
            <p className="mt-1 break-all text-sm font-medium text-violet-300">
              {verifiedEmail}
            </p>

            <div className="mt-4 rounded-2xl border border-violet-500/20 bg-violet-500/10 px-4 py-3">
              <p className="text-sm leading-6 text-slate-200">
                Please open your email and click the verification link before logging in.
                If you do not see it, check your <span className="font-semibold text-white">Spam</span> or{" "}
                <span className="font-semibold text-white">Junk</span> folder.
              </p>
            </div>

            {dialogNotice && (
              <div className="mt-4 rounded-2xl border border-emerald-500/20 bg-emerald-500/10 px-4 py-3 text-sm text-emerald-300">
                {dialogNotice}
              </div>
            )}

            <div className="mt-5 flex items-center justify-between gap-4">
              <button
                type="button"
                onClick={handleResendVerification}
                disabled={resending || resendCountdown > 0}
                className="text-sm font-medium text-violet-300 transition hover:text-violet-200 disabled:cursor-not-allowed disabled:text-slate-500"
              >
                {resending
                  ? "Resending..."
                  : resendCountdown > 0
                  ? `Resend link in ${resendCountdown}s`
                  : "Resend verification link"}
              </button>

              <button
                onClick={handleContinueToLogin}
                className="flex items-center justify-center gap-2 rounded-2xl bg-violet-600 px-4 py-3 text-sm font-semibold text-white transition hover:bg-violet-500"
              >
                Continue to Login
                <ChevronRight className="h-4 w-4" />
              </button>
            </div>
          </div>
        </div>
      )}

      {showBlockedDialog && (
        <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/60 px-4 backdrop-blur-sm">
          <div className="w-full max-w-md rounded-3xl border border-white/10 bg-slate-900 p-6 shadow-2xl">
            <div className="mb-4 flex h-14 w-14 items-center justify-center rounded-2xl bg-red-500/15 ring-1 ring-red-400/20">
              <AlertCircle className="h-7 w-7 text-red-400" />
            </div>

            <h2 className="text-2xl font-semibold text-white">Invalid Email</h2>
            <p className="mt-3 text-sm leading-6 text-slate-300">
              {blockedDialogMessage}
            </p>

            <div className="mt-5 flex justify-end">
              <button
                onClick={() => setShowBlockedDialog(false)}
                className="rounded-2xl bg-violet-600 px-4 py-3 text-sm font-semibold text-white transition hover:bg-violet-500"
              >
                OK
              </button>
            </div>
          </div>
        </div>
      )}
    </>
  );
}