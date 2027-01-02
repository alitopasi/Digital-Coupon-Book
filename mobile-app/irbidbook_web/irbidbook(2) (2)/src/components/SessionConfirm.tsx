import { Icon } from './ui';
import './SessionConfirm.css';

export function SessionConfirm({ onCancel, onConfirm }: {
  onCancel: () => void;
  onConfirm: () => void;
}) {
  return <div
    className="modal-backdrop session-confirm-backdrop"
    onMouseDown={event => { if (event.target === event.currentTarget) onCancel(); }}
  >
    <section className="modal-card session-confirm-card" role="dialog" aria-modal="true" aria-labelledby="session-confirm-title">
      <div className="session-confirm-heading">
        <span className="session-confirm-icon"><Icon name="shield" size={20} /></span>
        <div>
          <small>الحساب والأمان</small>
          <h2 id="session-confirm-title">تأكيد إنهاء الجلسة</h2>
        </div>
        <button type="button" className="icon-btn session-confirm-close" aria-label="إغلاق" onClick={onCancel}>
          <Icon name="close" size={17} />
        </button>
      </div>
      <p className="session-confirm-message">هل أنت متأكد من إنهاء الجلسة؟ ستحتاج إلى تسجيل الدخول مجددًا للعودة إلى لوحة الإدارة.</p>
      <div className="session-confirm-actions">
        <button type="button" className="cancel-btn" onClick={onCancel}>إبقاء الجلسة</button>
        <button type="button" className="session-confirm-logout" onClick={onConfirm}>إنهاء الجلسة</button>
      </div>
    </section>
  </div>;
}
