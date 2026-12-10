import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import Modal from '../../../components/Modal/Modal.jsx';
import LoadingSkeleton from '../../../components/LoadingSkeleton/LoadingSkeleton.jsx';
import { adminService } from '../../../services/adminService.js';
import { useSettings } from '../../../context/SettingsContext.jsx';
import './AdminPropertyDetailsModal.css';

function toWhatsAppUrl(phone) {
  if (!phone) return null;
  const digits = phone.replace(/\D/g, '');
  if (digits.length < 8) return null;
  const normalized = digits.startsWith('01') ? `2${digits}` : digits;
  return `https://wa.me/${normalized}`;
}

export default function AdminPropertyDetailsModal({ propertyId, onClose }) {
  const { isRtl } = useSettings();
  const [prop, setProp] = useState(null);
  const [state, setState] = useState('loading');
  const [errMsg, setErrMsg] = useState('');

  useEffect(() => {
    if (!propertyId) return undefined;
    let active = true;
    setState('loading');
    setErrMsg('');
    setProp(null);

    adminService
      .propertyById(propertyId)
      .then((res) => {
        if (!active) return;
        setProp(res.data || null);
        setState(res.data ? 'done' : 'error');
      })
      .catch((err) => {
        if (!active) return;
        setErrMsg(
          err?.message ||
            (isRtl
              ? 'هذا العقار غير متاح حالياً أو تم حذفه من السجل.'
              : 'This property is currently unavailable or has been removed.')
        );
        setState('error');
      });

    return () => {
      active = false;
    };
  }, [propertyId, isRtl]);

  if (!propertyId) return null;

  const ownerTypeLabel = (type) => {
    if (type === 'RegisteredUser') return isRtl ? 'حساب مالك مسجل في داركم' : 'Registered Darcom Account';
    if (type === 'Independent') return isRtl ? 'مالك مستقل (غير مسجل بحساب)' : 'Independent Owner';
    if (type === 'Broker') return isRtl ? 'مُدرج عبر وسيط عقاري' : 'Broker Account';
    return isRtl ? 'إدارة داركم المباشرة' : 'Company Managed';
  };

  const purposeLabel = (purpose) => {
    if (purpose === 'Rent') return isRtl ? 'للإيجار' : 'For Rent';
    if (purpose === 'Sale') return isRtl ? 'للبيع' : 'For Sale';
    return purpose || '—';
  };

  const waTarget = toWhatsAppUrl(prop?.ownerWhatsAppNumber || prop?.ownerPhone);

  return (
    <Modal
      size="xl"
      title={
        prop
          ? `${prop.title} (#${prop.id})`
          : isRtl
            ? `تفاصيل العقار #${propertyId}`
            : `Property Details #${propertyId}`
      }
      onClose={onClose}
    >
      {state === 'loading' && <LoadingSkeleton count={5} />}

      {state === 'error' && (
        <div className="apdm-error" role="alert">
          <i className="bi bi-exclamation-triangle-fill" />
          <div>
            <strong>{isRtl ? 'تعذر تحميل تفاصيل العقار' : 'Property Unavailable'}</strong>
            <p className="mb-0 mt-1">{errMsg}</p>
          </div>
        </div>
      )}

      {state === 'done' && prop && (
        <div className="apdm-wrap">
          {/* Header Meta Strip */}
          <div className="apdm-hero-bar">
            <div className="apdm-badges">
              <span className="apdm-pill apdm-pill-id">#{prop.id}</span>
              {prop.referenceNumber && (
                <span className="apdm-pill apdm-pill-ref" dir="ltr">{prop.referenceNumber}</span>
              )}
              <span className={`apdm-pill ${prop.purpose === 'Rent' ? 'apdm-pill-rent' : 'apdm-pill-sale'}`}>
                {purposeLabel(prop.purpose)}
              </span>
              <span className="badge-status">{prop.status}</span>
              {prop.isFeatured && (
                <span className="badge-featured">★ {isRtl ? 'مميز' : 'Featured'}</span>
              )}
            </div>
            <div className="apdm-price" dir="ltr">
              {Number(prop.price).toLocaleString('en-US')} {prop.currency || 'EGP'}
            </div>
          </div>

          {/* Images Strip */}
          {Array.isArray(prop.images) && prop.images.length > 0 ? (
            <div className="apdm-gallery">
              {prop.images.map((img, i) => (
                <a
                  key={`${img.url}-${i}`}
                  href={img.url}
                  target="_blank"
                  rel="noreferrer"
                  className="apdm-thumb"
                >
                  <img
                    src={img.url}
                    alt={img.altText || prop.title}
                    onError={(e) => {
                      e.currentTarget.src = '/images/property-fallback.svg';
                    }}
                  />
                  {img.isPrimary && (
                    <span className="apdm-cover-tag">{isRtl ? 'رئيسية' : 'Cover'}</span>
                  )}
                </a>
              ))}
            </div>
          ) : (
            <div className="apdm-no-images">
              <i className="bi bi-images me-2" />
              <span>{isRtl ? 'لا توجد صور مرفقة لهذا العقار.' : 'No images attached to this property.'}</span>
            </div>
          )}

          {/* 2-Column Info Grid */}
          <div className="apdm-grid">
            {/* Property Location & Specs */}
            <section className="apdm-card">
              <h4 className="apdm-card-title">
                <i className="bi bi-buildings me-2" />
                {isRtl ? 'بيانات ومواصفات العقار' : 'Property Overview & Specifications'}
              </h4>

              <dl className="apdm-dl">
                <div>
                  <dt>{isRtl ? 'نوع العقار' : 'Property Type'}</dt>
                  <dd>{prop.propertyType || '—'}</dd>
                </div>
                <div>
                  <dt>{isRtl ? 'القرية / المشروع' : 'Village'}</dt>
                  <dd>{prop.villageName || prop.location || '—'}</dd>
                </div>
                {prop.zoneName && (
                  <div>
                    <dt>{isRtl ? 'المنطقة' : 'Zone'}</dt>
                    <dd>{prop.zoneName}</dd>
                  </div>
                )}
                {prop.buildingNumber && (
                  <div>
                    <dt>{isRtl ? 'رقم المبنى' : 'Building #'}</dt>
                    <dd>{prop.buildingNumber}</dd>
                  </div>
                )}
                {prop.area != null && (
                  <div>
                    <dt>{isRtl ? 'المساحة' : 'Area'}</dt>
                    <dd>{prop.area} {isRtl ? 'م²' : 'sqm'}</dd>
                  </div>
                )}
                {prop.bedrooms != null && (
                  <div>
                    <dt>{isRtl ? 'غرف النوم' : 'Bedrooms'}</dt>
                    <dd>{prop.bedrooms}</dd>
                  </div>
                )}
                {prop.bathrooms != null && (
                  <div>
                    <dt>{isRtl ? 'الحمامات' : 'Bathrooms'}</dt>
                    <dd>{prop.bathrooms}</dd>
                  </div>
                )}
                {prop.floor != null && (
                  <div>
                    <dt>{isRtl ? 'الطابق' : 'Floor'}</dt>
                    <dd>
                      {prop.floor}
                      {prop.totalFloors ? ` / ${prop.totalFloors}` : ''}
                    </dd>
                  </div>
                )}
                {prop.furnishedStatus && (
                  <div>
                    <dt>{isRtl ? 'التأثيث' : 'Furnishing'}</dt>
                    <dd>{prop.furnishedStatus}</dd>
                  </div>
                )}
                {prop.finishingStatus && (
                  <div>
                    <dt>{isRtl ? 'التشطيب' : 'Finishing'}</dt>
                    <dd>{prop.finishingStatus}</dd>
                  </div>
                )}
                {prop.developer && (
                  <div>
                    <dt>{isRtl ? 'المطور العقاري' : 'Developer'}</dt>
                    <dd>{prop.developer}</dd>
                  </div>
                )}
              </dl>

              <div className="apdm-features">
                {prop.seaView && <span className="apdm-feat"><i className="bi bi-water me-1" />{isRtl ? 'إطلالة بحر' : 'Sea View'}</span>}
                {prop.pool && <span className="apdm-feat"><i className="bi bi-tsunami me-1" />{isRtl ? 'حمام سباحة' : 'Pool'}</span>}
                {prop.beachAccess && <span className="apdm-feat"><i className="bi bi-umbrella me-1" />{isRtl ? 'شاطئ خاص' : 'Beach Access'}</span>}
                {prop.garden && <span className="apdm-feat"><i className="bi bi-tree me-1" />{isRtl ? 'حديقة' : 'Garden'}</span>}
                {prop.parking && <span className="apdm-feat"><i className="bi bi-car-front me-1" />{isRtl ? 'جراج' : 'Parking'}</span>}
              </div>
            </section>

            {/* Authoritative Owner Details (Admin-Only) */}
            <section className="apdm-card apdm-owner-card">
              <div className="apdm-owner-head">
                <h4 className="apdm-card-title mb-0">
                  <i className="bi bi-person-badge-fill me-2" />
                  {isRtl ? 'بيانات المالك (خاص بالإدارة)' : 'Owner Details (Admin Only)'}
                </h4>
                <span className={`apdm-owner-badge type-${(prop.ownerType || 'company').toLowerCase()}`}>
                  {ownerTypeLabel(prop.ownerType)}
                </span>
              </div>

              <dl className="apdm-dl mt-3">
                <div>
                  <dt>{isRtl ? 'الاسم الكامل' : 'Owner Name'}</dt>
                  <dd className="fw-bold">{prop.ownerName || (isRtl ? 'غير محدد' : 'Not specified')}</dd>
                </div>
                {prop.ownerId && (
                  <div>
                    <dt>{isRtl ? 'رقم حساب المالك' : 'Account ID'}</dt>
                    <dd dir="ltr">User #{prop.ownerId}</dd>
                  </div>
                )}
                <div>
                  <dt>{isRtl ? 'رقم الهاتف' : 'Phone Number'}</dt>
                  <dd dir="ltr">{prop.ownerPhone || (isRtl ? 'غير مسجل' : 'Not provided')}</dd>
                </div>
                {prop.ownerWhatsAppNumber && (
                  <div>
                    <dt>{isRtl ? 'رقم الواتساب' : 'WhatsApp Number'}</dt>
                    <dd dir="ltr">{prop.ownerWhatsAppNumber}</dd>
                  </div>
                )}
                {prop.ownerEmail && (
                  <div>
                    <dt>{isRtl ? 'البريد الإلكتروني' : 'Email Address'}</dt>
                    <dd className="apdm-wrap-anywhere" dir="ltr">{prop.ownerEmail}</dd>
                  </div>
                )}
              </dl>

              {(prop.ownerPhone || prop.ownerWhatsAppNumber || prop.ownerEmail) && (
                <div className="apdm-contact-actions">
                  {prop.ownerPhone && (
                    <a href={`tel:${prop.ownerPhone}`} className="btn btn-outline-primary btn-sm">
                      <i className="bi bi-telephone-fill me-1" />
                      {isRtl ? 'اتصال مباشر' : 'Call Owner'}
                    </a>
                  )}
                  {waTarget && (
                    <a href={waTarget} target="_blank" rel="noreferrer" className="btn btn-outline-success btn-sm">
                      <i className="bi bi-whatsapp me-1" />
                      WhatsApp
                    </a>
                  )}
                  {prop.ownerEmail && (
                    <a href={`mailto:${prop.ownerEmail}`} className="btn btn-outline-secondary btn-sm">
                      <i className="bi bi-envelope me-1" />
                      {isRtl ? 'مراسلة' : 'Email'}
                    </a>
                  )}
                </div>
              )}
            </section>
          </div>

          {prop.description && (
            <section className="apdm-card mt-3">
              <h4 className="apdm-card-title">
                <i className="bi bi-text-paragraph me-2" />
                {isRtl ? 'الوصف' : 'Description'}
              </h4>
              <p className="apdm-desc">{prop.description}</p>
            </section>
          )}

          <div className="d-flex justify-content-end gap-2 mt-4 flex-wrap">
            {prop.slug && (
              <Link
                to={`/properties/${prop.slug}`}
                target="_blank"
                rel="noreferrer"
                className="btn btn-outline-secondary"
              >
                <i className="bi bi-box-arrow-up-right me-1" />
                {isRtl ? 'فتح صفحة العقار الكاملة' : 'Open Full Property Page'}
              </Link>
            )}
            <button type="button" className="btn btn-brand" onClick={onClose}>
              {isRtl ? 'إغلاق' : 'Close'}
            </button>
          </div>
        </div>
      )}
    </Modal>
  );
}

