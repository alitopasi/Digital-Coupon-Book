// Admin login and first-time account setup.
// First time: create email/password. Later: email/password against all registered admin accounts.
import { useState } from 'react';
import { Heading, Icon, Status } from '../components/ui';
import { digitsOnly } from '../lib/inputValidation';
import { isBackendConnected, requestPasswordResetApi } from '../lib/adminApi';
import type { AdminAccount } from '../lib/types';
import type { Language } from '../i18n';

type Step = 'setup-phone' | 'setup-account' | 'login' | 'reset';

export function LoginDemo({ onLogin, onExpire, session, accounts, onSetup, language, onToggleLanguage }: {
  onLogin: (account: AdminAccount) => void;
  onExpire: () => void;
  session: boolean;
  accounts: AdminAccount[];
  onSetup: (account: { email: string; password: string; phone: string }) => AdminAccount;
  language: Language;
  onToggleLanguage: () => void;
}) {
  const hasAccount = accounts.length > 0;
  const [step, setStep] = useState<Step>(hasAccount ? 'login' : 'setup-phone');
  const [message, setMessage] = useState('');
  const [error, setError] = useState('');
  const [email, setEmail] = useState(accounts[0]?.email ?? 'admin@example.com');
  const [phone, setPhone] = useState('');
  const [password, setPassword] = useState('');
  const [confirmPassword, setConfirmPassword] = useState('');
  const [showPassword, setShowPassword] = useState(false);
  const [showConfirmPassword, setShowConfirmPassword] = useState(false);
  const [resetSubmitting, setResetSubmitting] = useState(false);

  const fail = (msg: string) => { setError(msg); setMessage(''); };
  const ok = (msg: string) => { setMessage(msg); setError(''); };
  const submitSetupPhone = (e: React.FormEvent) => {
    e.preventDefault();
    const digits = phone.replace(/\D/g, '');
    if (!/^07[789]\d{7}$/.test(digits)) { fail('رقم الهاتف يجب أن يكون رقمًا أردنيًا صحيحًا من 10 أرقام ويبدأ بـ 077 أو 078 أو 079.'); return; }
    setStep('setup-account');
    setMessage('');
    setError('');
  };

  const submitSetupAccount = (e: React.FormEvent) => {
    e.preventDefault();
    const normalizedEmail = email.trim().toLowerCase();
    if (!normalizedEmail) { fail('يرجى إدخال بريد إلكتروني صحيح.'); return; }
    if (password.length < 6) { fail('كلمة المرور يجب أن تكون 6 أحرف على الأقل.'); return; }
    if (password !== confirmPassword) { fail('تأكيد كلمة المرور غير مطابق.'); return; }
    const created = onSetup({ email: normalizedEmail, password, phone: phone.replace(/\D/g, '') });
    setEmail(normalizedEmail);
    setPassword('');
    setConfirmPassword('');
    setMessage('');
    setError('');
    onLogin(created);
  };

  const submitLogin = (e: React.FormEvent) => {
    e.preventDefault();
    const normalizedEmail = email.trim().toLowerCase();
    const matched = accounts.find(
      item => item.email.trim().toLowerCase() === normalizedEmail && item.password === password
    );
    if (!matched) {
      fail('البريد الإلكتروني أو كلمة المرور غير صحيحة.');
      return;
    }
    if (matched.status === 'موقوف') {
      fail('هذا الحساب موقوف حاليًا. يرجى التواصل مع مدير النظام.');
      return;
    }
    onLogin(matched);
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
    'setup-phone': 'إدخال رقم هاتف المدير',
    'setup-account': 'إنشاء حساب المدير',
    login: 'تسجيل دخول الإدارة',
    reset: 'استعادة كلمة المرور',
  };

  const onSubmit = step === 'setup-phone' ? submitSetupPhone
    : step === 'setup-account' ? submitSetupAccount
    : step === 'login' ? submitLogin
    : submitReset;

  return <>
    <div className="auth-language"><button className="language-toggle" type="button" onClick={onToggleLanguage} aria-label={language === 'ar' ? 'Switch to English' : 'التبديل إلى العربية'}>{language === 'ar' ? 'EN' : 'عربي'}</button></div>
    <Heading eyebrow="بوابة الإدارة" title={step === 'setup-account' ? 'إنشاء حساب المدير' : titles[step]} description="" />
    <div className="login-demo panel">
      <form className="login-card" onSubmit={onSubmit}>
        <div className="brand-icon"><Icon name="shield" /></div>
        <h2>{step === 'setup-account' ? 'إنشاء حساب المدير' : titles[step]}</h2>
        {step === 'setup-phone' && <p>أدخل رقم هاتف المدير لإعداد حساب الإدارة.</p>}
        {step === 'setup-account' && <p>أنشئ بيانات دخولك باستخدام بريدك الإلكتروني وكلمة المرور.</p>}
        {(step === 'login' || step === 'reset') && <p>أدخل بيانات حساب الإدارة للمتابعة.</p>}
        {message && <div className="security-message">{message}</div>}
        {error && <div className="security-message" role="alert">{error}</div>}

        {step === 'setup-phone' && <>
          <label className="field">رقم هاتف المدير
            <input required type="tel" inputMode="numeric" pattern="07[789][0-9]{7}" maxLength={10} value={phone} onChange={e => setPhone(digitsOnly(e.target.value).slice(0, 10))} placeholder="07xxxxxxxx" />
          </label>
          <button className="primary-btn" type="submit">متابعة إعداد الحساب</button>
        </>}

        {step === 'setup-account' && <>
          <label className="field">البريد الإلكتروني
            <input required type="email" value={email} onChange={e => setEmail(e.target.value)} placeholder="admin@example.com" />
          </label>
          <label className="field">كلمة المرور
            <span className="password-control"><input required type={showPassword ? 'text' : 'password'} minLength={6} value={password} onChange={e => setPassword(e.target.value)} placeholder="••••••••" /><button type="button" className="password-toggle" aria-label={showPassword ? 'إخفاء كلمة المرور' : 'إظهار كلمة المرور'} onClick={() => setShowPassword(value => !value)}>{showPassword ? 'إخفاء' : 'إظهار'}</button></span>
          </label>
          <label className="field">تأكيد كلمة المرور
            <span className="password-control"><input required type={showConfirmPassword ? 'text' : 'password'} minLength={6} value={confirmPassword} onChange={e => setConfirmPassword(e.target.value)} placeholder="••••••••" /><button type="button" className="password-toggle" aria-label={showConfirmPassword ? 'إخفاء كلمة المرور' : 'إظهار كلمة المرور'} onClick={() => setShowConfirmPassword(value => !value)}>{showConfirmPassword ? 'إخفاء' : 'إظهار'}</button></span>
          </label>
          <button className="primary-btn" type="submit">إنشاء الحساب</button>
        </>}

        {step === 'login' && <>
          <label className="field">البريد الإلكتروني
            <input required type="email" value={email} onChange={e => setEmail(e.target.value)} placeholder="admin@example.com" />
          </label>
          <label className="field">كلمة المرور
            <span className="password-control"><input required type={showPassword ? 'text' : 'password'} minLength={6} value={password} onChange={e => setPassword(e.target.value)} placeholder="••••••••" /><button type="button" className="password-toggle" aria-label={showPassword ? 'إخفاء كلمة المرور' : 'إظهار كلمة المرور'} onClick={() => setShowPassword(value => !value)}>{showPassword ? 'إخفاء' : 'إظهار'}</button></span>
          </label>
          <button className="primary-btn" type="submit">تسجيل الدخول</button>
          <button type="button" className="text-link" onClick={() => { setStep('reset'); setMessage(''); setError(''); }}>نسيت كلمة المرور؟</button>
        </>}

        {step === 'reset' && <>
          <label className="field">البريد الإلكتروني
            <input required type="email" value={email} onChange={e => setEmail(e.target.value)} placeholder="admin@example.com" />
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
