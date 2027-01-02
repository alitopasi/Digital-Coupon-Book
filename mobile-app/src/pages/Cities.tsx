// Cities page.
import { Fragment, useState } from 'react';
import { Heading, Icon, Metric, MiniOrders, Panel, QuotaLine, Status, Table } from '../components/ui';
import type { Activity, Book, Category, City, Customer, Merchant, Order, Promo, Voucher } from '../data/demo';

export function Cities({cities,onAdd,onEdit,onDelete}:{cities:City[];onAdd:()=>void;onEdit:(id:number,name:string)=>void;onDelete:(id:number)=>void}){return <><Heading eyebrow="إعدادات الموقع الجغرافي" title="المدن" description="إدارة المدن المتاحة على المنصة." action={onAdd} actionLabel="إضافة مدينة"/><Panel><Table headers={['المدينة','الحالة','الكتب المرتبطة','الإجراءات']}>{cities.map(c=><tr key={c.id}><td><b>{c.name}</b></td><td><Status value={c.status}/></td><td>{c.name==='إربد'?3:0}</td><td><button className="small-action" onClick={()=>onEdit(c.id,c.name)}>تعديل</button><button className="small-action danger" onClick={()=>onDelete(c.id)}>حذف</button></td></tr>)}</Table></Panel><p className="hint-line">يمكن إضافة مدينة دون تغيير الكود في النظام الكامل. يمكن إضافة المدن وتحديثها من هذه الصفحة.</p></>}
