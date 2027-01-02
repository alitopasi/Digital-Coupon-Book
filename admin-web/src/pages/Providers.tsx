// Providers page.
import { Heading, Panel, Status, Table } from '../components/ui';
import type { Category, Merchant } from '../data/demo';

export function Providers({ merchants, onAdd, onToggle, onEdit, onDelete }: {
  merchants: Merchant[];
  categories: Category[];
  onAdd: () => void;
  onToggle: (id: number) => void;
  onEdit: (merchant: Merchant) => void;
  onDelete: (merchant: Merchant) => void;
}) {
  return <>
    <Heading
      eyebrow="إدارة الشركاء"
      title="التجار"
      description="اسم المتجر وشعاره وتصنيفه، واسم التاجر المسؤول عنه وبيانات التواصل والعنوان."
      action={onAdd}
      actionLabel="إضافة تاجر"
    />
    <Panel className="list-panel">
      <Table headers={['اسم المتجر', 'التصنيف', 'اسم التاجر المسؤول', 'الهاتف', 'العنوان', 'الحصة / المباع', 'ساعات العمل', 'الحالة', 'إجراءات']}>
        {merchants.map(merchant => <tr key={merchant.id}>
          <td>
            <div className="table-merchant">
              <div className="merchant-mark">
                {merchant.logo ? <img src={merchant.logo} alt="شعار المتجر" /> : merchant.name.slice(0, 1)}
              </div>
              <b>{merchant.name}</b>
            </div>
          </td>
          <td>{merchant.category}</td>
          <td>{merchant.contact}</td>
          <td><span className="phone-cell" dir="ltr">{merchant.phone}</span></td>
          <td>{merchant.address || '—'}<small className="table-sub">{merchant.mapLink || ''}</small></td>
          <td>{merchant.quota} / {merchant.sold}</td>
          <td>{merchant.hours}</td>
          <td><Status value={merchant.status} /></td>
          <td><div className="table-actions"><button className="small-action" onClick={() => onEdit(merchant)}>تعديل</button><button className="small-action" onClick={() => onToggle(merchant.id)}>{merchant.status === 'نشط' ? 'إيقاف' : 'تفعيل'}</button><button className="small-action danger" onClick={() => onDelete(merchant)}>حذف</button></div></td>
        </tr>)}
      </Table>
    </Panel>
  </>;
}
