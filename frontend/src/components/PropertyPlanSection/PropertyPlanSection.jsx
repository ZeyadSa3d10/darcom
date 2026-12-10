import { useEffect, useState } from 'react';
import { useSettings } from '../../context/SettingsContext.jsx';
import './PropertyPlanSection.css';

const measure = (value) => value == null || value === '' ? '—' : `${Number(value).toLocaleString(undefined, { maximumFractionDigits: 2 })} m`;

export default function PropertyPlanSection({ property }) {
  const { isRtl } = useSettings();
  const [tab, setTab] = useState('plan');
  const [enlarged, setEnlarged] = useState(false);
  const rows = property?.areaItems ?? [];
  const hasPlan = Boolean(property?.floorPlanImageUrl);
  const hasAreas = rows.length > 0;

  useEffect(() => {
    if (!enlarged) return undefined;
    const onKey = (event) => { if (event.key === 'Escape') setEnlarged(false); };
    document.addEventListener('keydown', onKey);
    document.body.style.overflow = 'hidden';
    return () => {
      document.removeEventListener('keydown', onKey);
      document.body.style.overflow = '';
    };
  }, [enlarged]);

  if (!property) return null;
  const activeTab = tab === 'plan' && !hasPlan && hasAreas ? 'areas' : tab;

  return (
    <section className="property-plan-section" id="floor-plan" aria-label={isRtl ? 'المخطط وجدول المساحات' : 'Floor plan and area table'}>
      <div className="property-plan-heading">
        <span className="property-plan-kicker"><i className="bi bi-bounding-box-circles" /> {isRtl ? 'معلومات الوحدة' : 'UNIT DETAILS'}</span>
        <h2>{isRtl ? 'المخطط الرأسي والتوزيع الداخلي' : 'Architectural Floor Plan'}</h2>
        <p>{isRtl ? 'المخطط وجدول المساحات المعتمدان لهذا العقار.' : 'Floor plan and room measurements provided for this property.'}</p>
      </div>

      {(hasPlan || hasAreas) && (
        <div className="property-plan-tabs" role="tablist">
          {hasPlan && <button type="button" role="tab" aria-selected={activeTab === 'plan'} className={activeTab === 'plan' ? 'active' : ''} onClick={() => setTab('plan')}>
            <i className="bi bi-image" /> {isRtl ? 'المسقط الرئيسي' : 'Main Floor Plan'}
          </button>}
          {hasAreas && <button type="button" role="tab" aria-selected={activeTab === 'areas'} className={activeTab === 'areas' ? 'active' : ''} onClick={() => setTab('areas')}>
            <i className="bi bi-rulers" /> {isRtl ? 'جدول المساحات التفصيلي' : 'Detailed Area Table'}
          </button>}
        </div>
      )}

      {activeTab === 'plan' && (hasPlan ? (
        <div className="property-plan-image-card">
          <button type="button" className="property-plan-image-button" onClick={() => setEnlarged(true)} aria-label={isRtl ? 'تكبير المخطط' : 'Enlarge floor plan'}>
            <img src={property.floorPlanImageUrl} alt={isRtl ? `المسقط الرأسي لـ ${property.title}` : `Floor plan for ${property.title}`} />
            <span><i className="bi bi-arrows-fullscreen" /> {isRtl ? 'عرض بالحجم الكامل' : 'View full size'}</span>
          </button>
        </div>
      ) : <div className="property-plan-empty"><i className="bi bi-image" /><p>{isRtl ? 'لم يتم رفع مسقط رأسي لهذا العقار بعد.' : 'No floor plan has been added for this property yet.'}</p></div>)}

      {activeTab === 'areas' && (hasAreas ? (
        <div className="property-area-table-wrap"><table className="property-area-table">
          <thead><tr>
            <th>{isRtl ? 'اسم المساحة' : 'Room / Area'}</th>
            <th>{isRtl ? 'العرض' : 'Width'}</th>
            <th>{isRtl ? 'الطول' : 'Length'}</th>
            <th>{isRtl ? 'المساحة' : 'Area'}</th>
          </tr></thead>
          <tbody>{[...rows].sort((a, b) => a.sortOrder - b.sortOrder).map((row) => <tr key={row.id || `${row.roomName}-${row.sortOrder}`}>
            <td>{row.roomName}</td><td>{measure(row.width)}</td><td>{measure(row.length)}</td>
            <td><strong>{Number(row.area).toLocaleString(undefined, { maximumFractionDigits: 2 })} m²</strong></td>
          </tr>)}</tbody>
        </table></div>
      ) : <div className="property-plan-empty"><i className="bi bi-rulers" /><p>{isRtl ? 'لا يوجد جدول مساحات لهذا العقار.' : 'No area table is available for this property.'}</p></div>)}

      {enlarged && <div className="property-plan-lightbox" role="dialog" aria-modal="true" aria-label={isRtl ? 'المسقط الرأسي' : 'Floor plan'} onClick={() => setEnlarged(false)}>
        <button type="button" onClick={() => setEnlarged(false)} aria-label={isRtl ? 'إغلاق' : 'Close'}><i className="bi bi-x-lg" /></button>
        <img src={property.floorPlanImageUrl} alt={isRtl ? `المسقط الرأسي لـ ${property.title}` : `Floor plan for ${property.title}`} onClick={(event) => event.stopPropagation()} />
      </div>}
    </section>
  );
}
