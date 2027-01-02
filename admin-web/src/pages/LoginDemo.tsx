// Admin login and first-time account setup.
// First time: create email/password. Later: email/password against all registered admin accounts.
import { useEffect, useState } from 'react';
import { Heading, Icon, Status } from '../components/ui';
import { digitsOnly } from '../lib/inputValidation';
import { API_BASE_URL, isBackendConnected, requestPasswordResetApi } from '../lib/adminApi';
import type { AdminAccount } from '../lib/types';
import type { Language } from '../i18n';

type Step = 'setup' | 'login' | 'reset';

async function post(path: string, body: unknown) {
  try {
    const res = await fetch(`${API_BASE_URL}${path}`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(body),
    });
    const data = await res.json().catch(() => ({}));
    return { ok: res.ok, status: res.status, data };
  } catch {
    return { ok: false, status: 0, data: {} as any };
  }
}

const errorText = (status: number, fallback: string) =>
  status === 0 ? 'تعذر الاتصال بالخادم (تأكد أنه يعمل، أو يوجد خطأ CORS).'
  : status === 404 ? 'الرابط غير متاح. شغّل الباك من VS Code بزر F5.'
  : status === 429 ? 'محاولات كثيرة، انتظر قليلًا.'
  : `${fallback} (${status})`;

export function LoginDemo({ onLogin, onExpire, session, accounts, onSetup, language, onToggleLanguage }: {
  onLogin: (account: AdminAccount) => void;
  onExpire: () => void;
  session: boolean;
  accounts: AdminAccount[];
  onSetup: (account: { email: string; password: string; phone: string }) => AdminAccount;
  language: Language;
  onToggleLanguage: () => void;
}) {
  // First-time setup is opened only from /login?setup=1
  const [step, setStep] = useState<Step>(() =>
    new URLSearchParams(window.location.search).has('setup') ? 'setup' : 'login');
  const [setupKey, setSetupKey] = useState('');
  const [fullName, setFullName] = useState('');
  useEffect(() => { localStorage.removeItem('ib-authToken'); }, []);
  const [message, setMessage] = useState('');
  const [error, setError] = useState('');
  const [email, setEmail] = useState('');
  const [phone, setPhone] = useState('');
  const [password, setPassword] = useState('');
  const [confirmPassword, setConfirmPassword] = useState('');
  const [showPassword, setShowPassword] = useState(false);
  const [showConfirmPassword, setShowConfirmPassword] = useState(false);
  const [resetSubmitting, setResetSubmitting] = useState(false);

  const fail = (msg: string) => { setError(msg); setMessage(''); };
  const ok = (msg: string) => { setMessage(msg); setError(''); };
  const enter = (data: any) => {
    localStorage.setItem('ib-authToken', data.accessToken);
    onLogin({
      id: data.user?.id ?? 0,
      email: data.user?.email ?? email.trim().toLowerCase(),
      phone: data.user?.mobile ?? phone,
      password: '',
      role: 'مدير المنصة',
      status: 'نشط',
      createdAt: '',
      isPrimary: true,
    });
  };

  const submitSetup = async (e: React.FormEvent) => {
    e.preventDefault();
    if (password.length < 8 || !/\d/.test(password) || !/[a-z]/.test(password)) { fail('كلمة المرور: 8 خانات على الأقل، فيها رقم وحرف إنجليزي صغير.'); return; }
    if (password !== confirmPassword) { fail('تأكيد كلمة المرور غير مطابق.'); return; }
    const r = await post('/api/auth/admin/setup', {
      setupKey, fullName, mobile: phone, email: email.trim().toLowerCase(), password,
    });
    if (!r.ok) {
      fail(r.status === 401 ? 'الكود السري غير صحيح.'
        : r.data?.code === 'setup_closed' ? 'تم إنشاء حساب المدير مسبقًا. سجّل الدخول.'
        : errorText(r.status, 'تعذر إنشاء الحساب.'));
      return;
    }
    enter(r.data);
  };

  const submitLogin = async (e: React.FormEvent) => {
    e.preventDefault();
    const r = await post('/api/auth/admin/login', { email: email.trim().toLowerCase(), password });
    if (!r.ok || !r.data.accessToken) { fail(errorText(r.status, 'البريد الإلكتروني أو كلمة المرور غير صحيحة.')); return; }
    enter(r.data);
  };

  const submitReset = async (e: React.FormEvent) => {
    e.preventDefault();
    const normalizedEmail = email.trim().toLowerCase();
    if (!normalizedEmail || !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(normalizedEmail)) {
      fail('يرجى إدخال بريد إلكتروني صحيح.');
      return;
    }
    setResetSubmitting(true);
    setError('');
    const result = await requestPasswordResetApi(normalizedEmail);
    setResetSubmitting(false);
    if (!result.ok) {
      fail(result.error || 'تعذر إرسال رابط استعادة كلمة المرور.');
      return;
    }
    if (result.mode === 'demo') {
      const exists = accounts.some(item => item.email.trim().toLowerCase() === normalizedEmail);
      if (!exists) {
        fail('لا يوجد حساب أدمن مسجل بهذا البريد الإلكتروني.');
        return;
      }
      ok(`تم إرسال رابط استعادة تجريبي إلى ${normalizedEmail}.`);
    } else {
      ok(`تم إرسال رابط استعادة كلمة المرور إلى ${normalizedEmail}. يرجى تفقد بريدك الإلكتروني.`);
    }
    setStep('login');
  };

  const titles: Record<Step, string> = {
    setup: 'إنشاء حساب المدير',
    login: 'تسجيل دخول الإدارة',
    reset: 'استعادة كلمة المرور',
  };

  const onSubmit = step === 'setup' ? submitSetup
    : step === 'login' ? submitLogin
    : submitReset;

  return <>
    <div className="auth-language"><button className="language-toggle" type="button" onClick={onToggleLanguage} aria-label={language === 'ar' ? 'Switch to English' : 'التبديل إلى العربية'}>{language === 'ar' ? 'EN' : 'عربي'}</button></div>
    <Heading eyebrow="بوابة الإدارة" title={titles[step]} description="" />
    <div className="login-demo panel">
      <form className="login-card" onSubmit={onSubmit}>
        <div className="brand-icon"><Icon name="shield" /></div>
        <h2>{titles[step]}</h2>
        {step === 'setup' && <p>أدخل الكود السري ثم بيانات حسابك.</p>}
        {(step === 'login' || step === 'reset') && <p>أدخل بيانات حساب الإدارة للمتابعة.</p>}
        {message && <div className="security-message">{message}</div>}
        {error && <div className="security-message" role="alert">{error}</div>}

        {step === 'setup' && <>
          <label className="field">الكود السري
            <input required type="password" autoComplete="one-time-code" value={setupKey} onChange={e => setSetupKey(e.target.value)} />
          </label>
          <label className="field">الاسم الكامل
            <input required value={fullName} onChange={e => setFullName(e.target.value)} />
          </label>
          <label className="field">رقم الهاتف
            <input required type="tel" pattern="07[789][0-9]{7}" maxLength={10} value={phone} onChange={e => setPhone(digitsOnly(e.target.value).slice(0, 10))} placeholder="07xxxxxxxx" />
          </label>
          <label className="field">البريد الإلكتروني
            <input required type="email" name="email" autoComplete="username" value={email} onChange={e => setEmail(e.target.value)} placeholder="admin@example.com" />
          </label>
          <label className="field">كلمة المرور
            <span className="password-control"><input required type={showPassword ? 'text' : 'password'} autoComplete="new-password" minLength={8} value={password} onChange={e => setPassword(e.target.value)} placeholder="••••••••" /><button type="button" className="password-toggle" aria-label={showPassword ? 'إخفاء كلمة المرور' : 'إظهار كلمة المرور'} onClick={() => setShowPassword(value => !value)}>{showPassword ? 'إخفاء' : 'إظهار'}</button></span>
          </label>
          <label className="field">تأكيد كلمة المرور
            <span className="password-control"><input required type={showConfirmPassword ? 'text' : 'password'} autoComplete="new-password" minLength={8} value={confirmPassword} onChange={e => setConfirmPassword(e.target.value)} placeholder="••••••••" /><button type="button" className="password-toggle" aria-label={showConfirmPassword ? 'إخفاء كلمة المرور' : 'إظهار كلمة المرور'} onClick={() => setShowConfirmPassword(value => !value)}>{showConfirmPassword ? 'إخفاء' : 'إظهار'}</button></span>
          </label>
          <button className="primary-btn" type="submit">إنشاء الحساب</button>
        </>}

        {step === 'login' && <>
          <label className="field">البريد الإلكتروني
            <input required type="email" name="email" autoComplete="username" value={email} onChange={e => setEmail(e.target.value)} placeholder="admin@example.com" />
          </label>
          <label className="field">كلمة المرور
            <span className="password-control"><input required type={showPassword ? 'text' : 'password'} autoComplete="current-password" minLength={8} value={password} onChange={e => setPassword(e.target.value)} placeholder="••••••••" /><button type="button" className="password-toggle" aria-label={showPassword ? 'إخفاء كلمة المرور' : 'إظهار كلمة المرور'} onClick={() => setShowPassword(value => !value)}>{showPassword ? 'إخفاء' : 'إظهار'}</button></span>
          </label>
          <button className="primary-btn" type="submit">تسجيل الدخول</button>
          <button type="button" className="text-link" onClick={() => { setStep('reset'); setMessage(''); setError(''); }}>نسيت كلمة المرور؟</button>
        </>}

        {step === 'reset' && <>
          <label className="field">البريد الإلكتروني
            <input required type="email" name="email" autoComplete="username" value={email} onChange={e => setEmail(e.target.value)} placeholder="admin@example.com" />
          </label>
          <button className="primary-btn" type="submit" disabled={resetSubmitting}>
            {resetSubmitting ? 'جاري الإرسال...' : 'إرسال رابط الاستعادة'}
          </button>
          <button type="button" className="text-link" onClick={() => { setStep('login'); setError(''); }} disabled={resetSubmitting}>العودة لتسجيل الدخول</button>
          {!isBackendConnected && <small className="field-error" style={{ color: '#8b7600', textAlign: 'center' }}>وضع تجريبي: عند ربط الـ Backend سيتم الإرسال عبر POST /api/auth/forgot-password</small>}
        </>}

        {session && <>
          <Status value="الجلسة نشطة" />
          <button type="button" className="secondary-btn" onClick={onExpire}>إنهاء الجلسة</button>
        </>}
      </form>
      <div className="security-note">
        <h3>حماية الحساب</h3>
        <p>تنتهي الجلسة تلقائيًا بعد 15 دقيقة من عدم النشاط. حرّك المؤشر أو استخدم لوحة المفاتيح للحفاظ على الجلسة.</p>
      </div>
    </div>
  </>;
}
