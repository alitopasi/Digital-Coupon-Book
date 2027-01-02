// Admins management page: list admins and add a new admin account ready for backend integration.
import { useState, type FormEvent } from 'react';
import { Heading, Panel, Status, Table } from '../components/ui';
import { isBackendConnected } from '../lib/adminApi';
import { digitsOnly, isJordanianMobile } from '../lib/inputValidation';
import type { AdminAccount } from '../lib/types';

type NewAdminInput = {
  fullName: string;
  email: string;
  phone: string;
  password: string;
};

export function Admins({
  admins,
  currentAdminEmail,
  onAdd,
  onToggleStatus,
  onDelete,
}: {
  admins: AdminAccount[];
  currentAdminEmail: string;
  onAdd: (payload: NewAdminInput) => Promise<{ ok: boolean; error?: string }>;
  onToggleStatus: (admin: AdminAccount) => void;
  onDelete: (admin: AdminAccount) => void;
}) {
  const [modalOpen, setModalOpen] = useState(false);
  const [fullName, setFullName] = useState('');
  const [email, setEmail] = useState('');
  const [phone, setPhone] = useState('');
  const [password, setPassword] = useState('');
  const [confirmPassword, setConfirmPassword] = useState('');
  const [showPassword, setShowPassword] = useState(false);
  const [showConfirmPassword, setShowConfirmPassword] = useState(false);
  const [error, setError] = useState('');
  const [submitting, setSubmitting] = useState(false);

  const resetForm = () => {
    setFullName('');
    setEmail('');
    setPhone('');
    setPassword('');
    setConfirmPassword('');
    setShowPassword(false);
    setShowConfirmPassword(false);
    setError('');
  };

  const openModal = () => {
    resetForm();
    setModalOpen(true);
  };

  const closeModal = () => {
    if (submitting) return;
    setModalOpen(false);
    resetForm();
  };

  const submit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    const normalizedEmail = email.trim().toLowerCase();
    const normalizedPhone = digitsOnly(phone);

    if (!fullName.trim()) {
      setError('يرجى إدخال اسم الأدمن.');
      return;
    }
    if (!normalizedEmail || !/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(normalizedEmail)) {
      setError('يرجى إدخال بريد إلكتروني صحيح.');
      return;
    }
    if (admins.some(admin => admin.email.trim().toLowerCase() === normalizedEmail)) {
      setError('البريد الإلكتروني مستخدم لحساب أدمن آخر.');
      return;
    }
    if (!isJordanianMobile(normalizedPhone)) {
      setError('رقم الهاتف يجب أن يكون أردنيًا من 10 أرقام ويبدأ بـ 077 أو 078 أو 079.');
      return;
    }
    if (password.length < 8 || !/\d/.test(password) || !/[a-z]/.test(password)) {
      setError('كلمة المرور: 8 خانات على الأقل، فيها رقم وحرف إنجليزي صغير.');
      return;
    }
    if (password !== confirmPassword) {
      setError('تأكيد كلمة المرور غير مطابق.');
      return;
    }

    setSubmitting(true);
    setError('');
    const result = await onAdd({
      fullName: fullName.trim(),
      email: normalizedEmail,
      phone: normalizedPhone,
      password,
    });
    setSubmitting(false);

    if (!result.ok) {
      setError(result.error || 'تعذر إضافة الأدمن. يرجى المحاولة مرة أخرى.');
      return;
    }

    setModalOpen(false);
    resetForm();
  };

  const activeCount = admins.filter(a => a.status === 'نشط').length;

  return (
    <>
      <Heading
        eyebrow="إعدادات النظام"
        title="إضافة أدمن"
        description="إضافة حسابات أدمن جديدة وتحديد البريد الإلكتروني ورقم الهاتف وكلمة المرور للدخول إلى البوابة."
        action={openModal}
        actionLabel="إضافة أدمن"
      />

      <div className="summary-strip">
        <div>
          <strong>{admins.length}</strong>
          <span>إجمالي حسابات الأدمن</span>
        </div>
        <div>
          <strong>{activeCount}</strong>
          <span>الحسابات النشطة</span>
        </div>
        <div className="strip-note">
          <span className={`status-dot ${isBackendConnected ? 'green-dot' : ''}`} />
          <span>
            {isBackendConnected
              ? 'متصل بالخادم (POST /api/admin/admins)'
              : 'وضع تجريبي محلي — جاهز للربط بالخادم عبر VITE_API_BASE_URL'}
          </span>
        </div>
      </div>

      <Panel>
        <Table headers={['البريد الإلكتروني', 'رقم الهاتف', 'الدور', 'الحالة', 'تاريخ الإضافة', 'إجراءات']}>
          {admins.map(admin => {
            const isCurrent = admin.email.trim().toLowerCase() === currentAdminEmail.trim().toLowerCase();
            const isProtected = Boolean(admin.isPrimary) || isCurrent;
            return (
              <tr key={admin.id}>
                <td>
                  <b>{admin.email}</b>
                  {isCurrent && <small className="table-sub">الحساب الحالي</small>}
                </td>
                <td>
                  <span className="phone-cell">{admin.phone || '—'}</span>
                </td>
                <td>{admin.role}</td>
                <td>
                  <Status value={admin.status} />
                </td>
                <td>{admin.createdAt || '—'}</td>
                <td>
                  <div className="table-actions">
                    <button
                      type="button"
                      className="small-action"
                      disabled={isProtected}
                      onClick={() => onToggleStatus(admin)}
                    >
                      {admin.status === 'نشط' ? 'إيقاف' : 'تفعيل'}
                    </button>
                    <button
                      type="button"
                      className="small-action danger"
                      disabled={isProtected}
                      onClick={() => onDelete(admin)}
                    >
                      حذف
                    </button>
                  </div>
                </td>
              </tr>
            );
          })}
        </Table>
        {!admins.length && <div className="empty-state">لا توجد حسابات أدمن مسجلة بعد.</div>}
      </Panel>

      <p className="hint-line">
        يمكن للأدمن الجديد تسجيل الدخول مباشرة باستخدام البريد الإلكتروني وكلمة المرور المحددة له عند الإنشاء.
      </p>

      {modalOpen && (
        <div
          className="modal-backdrop account-backdrop"
          onMouseDown={event => {
            if (event.target === event.currentTarget) closeModal();
          }}
        >
          <form className="modal-card account-card" noValidate onSubmit={submit} onChange={() => setError('')}>
            <div className="modal-head">
              <div>
                <small>إعدادات النظام</small>
                <h2>إضافة أدمن جديد</h2>
              </div>
              <button type="button" className="icon-btn" aria-label="إغلاق" onClick={closeModal} disabled={submitting}>
                ×
              </button>
            </div>
            <div className="modal-body account-body">
              {error && (
                <div className="inline-form-error" role="alert">
                  {error}
                </div>
              )}
              <div className="account-section-title">
                <h3>بيانات الدخول</h3>
                <p>أدخل رقم الهاتف والبريد الإلكتروني وكلمة المرور لمنح الأدمن الجديد صلاحية الدخول.</p>
              </div>
              <div className="form-grid account-fields">
                <label className="field">
                  الاسم الكامل
                  <input required value={fullName} onChange={event => setFullName(event.target.value)} />
                </label>
                <label className="field">
                  البريد الإلكتروني
                  <input
                    required
                    type="email"
                    value={email}
                    onChange={event => setEmail(event.target.value)}
                    placeholder="new.admin@example.com"
                  />
                </label>
                <label className="field">
                  رقم الهاتف الأردني
                  <input
                    required
                    type="tel"
                    inputMode="numeric"
                    pattern="07[789][0-9]{7}"
                    maxLength={10}
                    value={phone}
                    onChange={event => setPhone(digitsOnly(event.target.value).slice(0, 10))}
                    placeholder="0791234567"
                  />
                </label>
                <label className="field">
                  كلمة المرور
                  <span className="password-control">
                    <input
                      required
                      type={showPassword ? 'text' : 'password'}
                      minLength={8}
                      value={password}
                      onChange={event => setPassword(event.target.value)}
                      placeholder="••••••••"
                    />
                    <button
                      type="button"
                      className="password-toggle"
                      aria-label={showPassword ? 'إخفاء كلمة المرور' : 'إظهار كلمة المرور'}
                      onClick={() => setShowPassword(value => !value)}
                    >
                      {showPassword ? 'إخفاء' : 'إظهار'}
                    </button>
                  </span>
                </label>
                <label className="field">
                  تأكيد كلمة المرور
                  <span className="password-control">
                    <input
                      required
                      type={showConfirmPassword ? 'text' : 'password'}
                      minLength={8}
                      value={confirmPassword}
                      onChange={event => setConfirmPassword(event.target.value)}
                      placeholder="••••••••"
                    />
                    <button
                      type="button"
                      className="password-toggle"
                      aria-label={showConfirmPassword ? 'إخفاء كلمة المرور' : 'إظهار كلمة المرور'}
                      onClick={() => setShowConfirmPassword(value => !value)}
                    >
                      {showConfirmPassword ? 'إخفاء' : 'إظهار'}
                    </button>
                  </span>
                </label>
              </div>
              <div className="account-security-row">
                <span className="account-security-icon">✓</span>
                <div>
                  <b>الدخول بالبريد الإلكتروني وكلمة المرور</b>
                  <small>يتم إرسال الطلب إلى نقطة النهاية POST /api/admin/admins عند تفعيل الربط مع الخادم.</small>
                </div>
              </div>
            </div>
            <div className="modal-footer account-footer">
              <span>تأكد من صحة البريد الإلكتروني ورقم الهاتف قبل الحفظ.</span>
              <div>
                <button type="button" className="cancel-btn" onClick={closeModal} disabled={submitting}>
                  إلغاء
                </button>
                <button type="submit" className="primary-btn" disabled={submitting}>
                  {submitting ? 'جاري الإضافة...' : 'إضافة أدمن'}
                </button>
              </div>
            </div>
          </form>
        </div>
      )}
    </>
  );
}
