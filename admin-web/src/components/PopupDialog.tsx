import { useState } from 'react';

export type PopupRequest = {
  title: string;
  message: string;
  mode: 'confirm' | 'prompt';
  initialValue?: string;
  onConfirm: (value?: string) => void;
};

export function PopupDialog({ request, onCancel }: { request: PopupRequest; onCancel: () => void }) {
  const [value, setValue] = useState(request.initialValue ?? '');
  return <div className="modal-backdrop popup-backdrop" onMouseDown={event => { if (event.target === event.currentTarget) onCancel(); }}>
    <section className="modal-card popup-card" role="dialog" aria-modal="true" aria-labelledby="popup-title">
      <div className="popup-heading"><span className="popup-mark">!</span><div><small>إربد بوك</small><h2 id="popup-title">{request.title}</h2></div></div>
      <p className="popup-message">{request.message}</p>
      {request.mode === 'prompt' && <input autoFocus className="popup-input" value={value} onChange={event => setValue(event.target.value)} />}
      <div className="popup-actions">
        <button type="button" className="cancel-btn" onClick={onCancel}>إلغاء</button>
        <button type="button" className="popup-confirm-btn" onClick={() => request.onConfirm(value)}>{request.mode === 'prompt' ? 'تأكيد' : 'متابعة'}</button>
      </div>
    </section>
  </div>;
}
