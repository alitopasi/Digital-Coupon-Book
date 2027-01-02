import { useState, type FormEvent } from 'react';
import { digitsOnly, isJordanianMobile } from '../lib/inputValidation';

type AdminProfile = { name: string; email: string; phone: string; role: string };

export default function AccountModal({ profile, onClose, onSave }: {
  profile: AdminProfile;
  onClose: () => void;
  onSave: (profile: AdminProfile) => void;
}) {
  const [draft, setDraft] = useState({ ...profile, phone: digitsOnly(profile.phone).slice(0, 10) });
  const [error, setError] = useState('');
  const update = (key: 'name' | 'email' | 'phone', value: string) => setDraft(current => ({ ...current, [key]: value }));
  const submit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    const phone = digitsOnly(draft.phone);
    if (phone && !isJordanianMobile(phone)) {
      setError('رقم الهاتف يجب أن يكون أردنيًا من 10 أرقام ويبدأ بـ 077 أو 078 أو 079.');
      return;
    }
    onSave({ ...draft, name: draft.name.trim(), email: draft.email.trim(), phone });
  };

  return <div className="modal-backdrop account-backdrop" onMouseDown={event => { if (event.target === event.currentTarget) onClose(); }}>
    <form className="modal-card account-card" noValidate onSubmit={submit} onChange={() => setError('')}>
      <div className="modal-head">
        <div><small>إدارة الحساب</small><h2>الملف الشخصي</h2></div>
        <button type="button" className="icon-btn" aria-label="إغلاق" onClick={onClose}>×</button>
      </div>
      <div className="modal-body account-body">
        {error && <div className="inline-form-error" role="alert">{error}<small>يرجى تعديل رقم الهاتف ثم محاولة الحفظ مرة أخرى.</small></div>}
        <div className="account-summary">
          <div className="avatar admin-avatar account-avatar">{draft.name.trim().slice(0, 1) || 'م'}</div>
          <div><b>{draft.name || 'مدير النظام'}</b><span>{draft.role}</span></div>
          <span className="status-pill success"><i />نشط</span>
        </div>
        <div className="account-section-title"><h3>معلومات الحساب</h3><p>حدّث بيانات الملف الشخصي لمدير المنصة.</p></div>
        <div className="form-grid account-fields">
          <label className="field">الاسم الكامل<input required value={draft.name} onChange={event => update('name', event.target.value)} /></label>
          <label className="field">البريد الإلكتروني<input required type="email" value={draft.email} onChange={event => update('email', event.target.value)} /></label>
          <label className="field">رقم الهاتف الأردني<input type="tel" inputMode="numeric" pattern="07[789][0-9]{7}" maxLength={10} value={draft.phone} onChange={event => update('phone', digitsOnly(event.target.value).slice(0, 10))} placeholder="0791234567" /></label>
          <label className="field">الدور<span className="readonly-field" aria-readonly="true">{draft.role}</span></label>
        </div>
        <div className="account-security-row"><span className="account-security-icon">✓</span><div><b>حساب مدير المنصة</b><small>صلاحيات إدارة النظام</small></div></div>
      </div>
      <div className="modal-footer account-footer"><span>تُحفظ التغييرات عند التأكيد.</span><div><button type="button" className="cancel-btn" onClick={onClose}>إلغاء</button><button type="submit" className="primary-btn">حفظ التغييرات</button></div></div>
    </form>
  </div>;
}
