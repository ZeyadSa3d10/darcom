import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import FormField, { mapFieldErrors } from '../../components/FormField/FormField.jsx';
import { useToast } from '../../components/Toast/Toast.jsx';
import { useAuth } from '../../context/AuthContext.jsx';
import { useSettings } from '../../context/SettingsContext.jsx';
import { useSeo } from '../../hooks/useSeo.js';
import { normalizeDigits } from '../../utils/phoneUtils.js';
import './AdminLogin.css';

export default function AdminLogin() {
  const { isRtl, lang, toggleLang } = useSettings();
  const { adminLogin } = useAuth();
  const toast = useToast();
  const navigate = useNavigate();

  useSeo({
    title: `${isRtl ? 'بوابة إدارة داركم' : 'Darcom Control Portal'}`,
  });

  const [form, setForm] = useState({ email: '', password: '' });
  const [showPassword, setShowPassword] = useState(false);
  const [errors, setErrors] = useState({});
  const [general, setGeneral] = useState('');
  const [busy, setBusy] = useState(false);

  const handleSubmit = async (e) => {
    e.preventDefault();
    if (busy) return;

    const cleanIdentifier = normalizeDigits(form.email).trim();
    const nextErrors = {};
    if (!cleanIdentifier) {
      nextErrors.email = isRtl ? 'يرجى إدخال البريد الإلكتروني.' : 'Email is required.';
    }
    if (!form.password) {
      nextErrors.password = isRtl ? 'يرجى إدخال كلمة المرور.' : 'Password is required.';
    }
    if (Object.keys(nextErrors).length > 0) {
      setErrors(nextErrors);
      return;
    }

    setBusy(true);
    setErrors({});
    setGeneral('');
    try {
      await adminLogin({ email: cleanIdentifier, password: form.password });
      toast.success(isRtl ? 'تم التحقق من صلاحية الإدارة بنجاح.' : 'Authenticated successfully.');
      navigate('/admin', { replace: true });
    } catch (err) {
      const fields = mapFieldErrors(err);
      setErrors(fields);
      if (!Object.keys(fields).length) {
        if (err?.networkError || !err?.status) {
          setGeneral(
            isRtl
              ? 'تعذر الاتصال بالخادم. يرجى التأكد من تشغيل الخادم والمحاولة مرة أخرى.'
              : err?.message || 'Cannot reach the server. Check your connection and try again.'
          );
        } else if (err.status === 429) {
          setGeneral(
            err.message ||
              (isRtl
                ? 'تم تجاوز عدد محاولات الدخول المسموح بها. يرجى الانتظار قليلاً.'
                : 'Too many login attempts. Please wait a moment and try again.')
          );
        } else if (err.status >= 500) {
          setGeneral(
            isRtl
              ? 'حدث خطأ مؤقت بالخادم. يرجى المحاولة مرة أخرى.'
              : 'Temporary server error. Please try again.'
          );
        } else {
          setGeneral(
            isRtl
              ? 'بيانات الدخول غير صحيحة أو ليس لديك صلاحية الوصول.'
              : 'Invalid credentials or insufficient permissions.'
          );
        }
      }
    } finally {
      setBusy(false);
    }
  };

  return (
    <main id="main-content" className="admin-login-shell" dir={isRtl ? 'rtl' : 'ltr'}>
      <div className="admin-login-topbar">
        <button type="button" className="admin-login-lang-btn" onClick={toggleLang}>
          <i className="bi bi-globe2 me-1" />
          <span>{lang === 'ar' ? 'EN' : 'عربي'}</span>
        </button>
      </div>

      <section className="admin-login-card" aria-labelledby="admin-login-heading">
        <div className="admin-login-brand">
          <img src="/logo-white.png" alt="Darcom" className="admin-login-logo" />
          <span className="admin-login-badge">
            <i className="bi bi-shield-lock-fill me-1" />
            {isRtl ? 'وصول إداري مقيد' : 'Restricted Operations Access'}
          </span>
        </div>

        <h1 id="admin-login-heading" className="admin-login-title">
          {isRtl ? 'بوابة إدارة العمليات' : 'Operations Console Sign In'}
        </h1>
        <p className="admin-login-subtitle">
          {isRtl
            ? 'مخصص لمديري النظام المعتمدين فقط. تتم مراقبة وتسجيل محاولات الدخول.'
            : 'Authorized administrators only. All authentication attempts are audited.'}
        </p>

        {general && (
          <div className="alert alert-danger admin-login-alert" role="alert">
            <i className="bi bi-exclamation-octagon-fill me-2" />
            <span>{general}</span>
          </div>
        )}

        <form onSubmit={handleSubmit} noValidate className="admin-login-form">
          <FormField
            id="admin-login-email"
            label={isRtl ? 'البريد الإلكتروني' : 'Email Address'}
            required
            error={errors.email}
          >
            <input
              id="admin-login-email"
              type="email"
              autoComplete="username"
              dir="ltr"
              placeholder="name@company.com"
              className={`form-control ${errors.email ? 'is-invalid' : ''}`}
              value={form.email}
              onChange={(e) => {
                setForm((prev) => ({ ...prev, email: normalizeDigits(e.target.value) }));
                setErrors((prev) => ({ ...prev, email: '' }));
                setGeneral('');
              }}
              disabled={busy}
            />
          </FormField>

          <FormField
            id="admin-login-password"
            label={isRtl ? 'كلمة المرور' : 'Password'}
            required
            error={errors.password}
          >
            <div className="admin-pw-wrap">
              <input
                id="admin-login-password"
                type={showPassword ? 'text' : 'password'}
                autoComplete="current-password"
                dir="ltr"
                placeholder="••••••••"
                className={`form-control ${errors.password ? 'is-invalid' : ''}`}
                value={form.password}
                onChange={(e) => {
                  setForm((prev) => ({ ...prev, password: e.target.value }));
                  setErrors((prev) => ({ ...prev, password: '' }));
                  setGeneral('');
                }}
                disabled={busy}
              />
              <button
                type="button"
                className="admin-pw-toggle"
                onClick={() => setShowPassword((prev) => !prev)}
                aria-label={showPassword ? 'Hide password' : 'Show password'}
                tabIndex={-1}
              >
                <i className={`bi ${showPassword ? 'bi-eye-slash' : 'bi-eye'}`} />
              </button>
            </div>
          </FormField>

          <button type="submit" className="btn btn-brand w-100 admin-login-submit" disabled={busy}>
            {busy ? (
              <span>
                <span className="spinner-border spinner-border-sm me-2" role="status" aria-hidden="true" />
                {isRtl ? 'جارٍ التحقق من الصلاحيات…' : 'Authenticating…'}
              </span>
            ) : (
              <span>
                <i className="bi bi-shield-check me-2" />
                {isRtl ? 'دخول لوحة الإدارة' : 'Sign In to Console'}
              </span>
            )}
          </button>
        </form>
      </section>
    </main>
  );
}

